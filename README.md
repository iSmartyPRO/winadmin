# WinAdmin

Standalone web app for **monitoring and managing a Windows machine** (workstation
or server). One instance per machine; manages the local system and exposes a REST
API for integration with external systems.

Repository: https://github.com/iSmartyPRO/winadmin

- Technical information: OS, CPU, RAM, BIOS, network
- Disks and partitions with usage details
- Live CPU, memory, and network metrics
- Management: services, processes, printers, power
- Software: installed applications and Windows updates, uninstall with progress
- REST API with keys, granular scopes, and action auditing
- Swagger plus integration guides

## Stack

ASP.NET Core 10 (C#) · WMI/CIM · EF Core + SQLite · React 19 + Ant Design + AG Grid + Recharts

## Layout

```
WinAdmin/
├── src/
│   ├── backend/        # ASP.NET Core API (C#)
│   │   ├── WinAdmin.Api
│   │   ├── WinAdmin.Core
│   │   └── WinAdmin.Infrastructure
│   ├── frontend/       # React SPA (TypeScript + Vite)
│   └── tests/          # xUnit tests
├── releases/           # Build scripts, install scripts, release packages
└── docs/               # Documentation
```

## Development

```powershell
# Backend (Kestrel on 5099)
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project src/backend/WinAdmin.Api --urls http://localhost:5099

# Frontend (Vite dev, proxies /api to the backend)
npm --prefix src/frontend install
npm --prefix src/frontend run dev        # http://localhost:5188
```

The initial admin key is created on first startup and saved in `bootstrap-key.txt`
next to the application.

## Download a Release Build

Ready-to-use ZIP (~150 MB, self-contained, Windows x64):  
**https://github.com/iSmartyPRO/winadmin/releases**

Full instructions for target machines (scripts plus copy/paste commands):  
**[releases/package/docs/github-releases.md](releases/package/docs/github-releases.md)**

### Quick Server Install

Run PowerShell **as Administrator**:

```powershell
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$dir = "$env:TEMP\winadmin-scripts"
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$base = 'https://raw.githubusercontent.com/iSmartyPRO/winadmin/main/releases'
Invoke-WebRequest "$base/download-release.ps1" -OutFile "$dir\download-release.ps1" -UseBasicParsing
Invoke-WebRequest "$base/install-from-github.ps1" -OutFile "$dir\install-from-github.ps1" -UseBasicParsing
& "$dir\install-from-github.ps1" -Port 8080
```

Create a user:

```powershell
cd C:\apps\WinAdmin
.\WinAdmin.exe user add --login admin --password "YourPassword" --scopes admin
```

### Update

```powershell
cd C:\apps\WinAdmin
.\update-release.ps1 -Port 8080
```

### WinAdmin.Ctl (GUI Utility)

Standalone `WinAdmin.Ctl.exe` (native, ~2 MB, no dependencies) handles installation,
updates, service management, and user management from a window. Build and usage
instructions: [releases/ctl/README.md](releases/ctl/README.md).

### Publish a New Release (Developer)

```powershell
git tag v1.0.1
git push origin v1.0.1
```

See also [releases/README.md](releases/README.md).

## Build a Portable Package (No Dependencies on the Target Machine)

```powershell
.\releases\build.ps1                             # -> releases/dist/
.\releases\build.ps1 -OutputPath releases\v1.0.0 # versioned folder
.\releases\build.ps1 -OutputPath C:\MyBuild      # custom folder
```

The ready package (~150 MB) is **not committed to git**; it is produced by the build
script. See [releases/README.md](releases/README.md).

Copy the folder to any Windows machine and run:

```powershell
# Direct launch with zero dependencies
.\WinAdmin.exe --urls http://localhost:8080

# As a Windows Service
sc.exe create WinAdmin binPath="C:\apps\WinAdmin\WinAdmin.exe --urls http://localhost:8080"
sc.exe start WinAdmin
```

## Tests

```powershell
dotnet test
```

## Windows Logs: Security Log Size

The **Authorization** preset reads the `Security` log. By default, Windows stores it
in **Circular** mode with a **20 MB** limit. When the log fills up, older entries are
overwritten. On an active machine this often means the log covers **minutes or hours**,
not days: a "30 days" filter in WinAdmin cannot return events that have already been
removed from disk.

Reading `Security` requires running WinAdmin **as Administrator**; otherwise the API
returns `403`.

### Check Current Settings

```powershell
# wevtutil (built-in utility)
wevtutil gl Security

# or PowerShell
Get-WinEvent -ListLog Security | Select-Object LogName, LogMode, RecordCount,
  @{n='MaxSizeMB';e={[math]::Round($_.MaximumSizeInBytes/1MB,1)}},
  @{n='FileSizeMB';e={[math]::Round($_.FileSize/1MB,1)}}

# Oldest and newest entries (actual log coverage)
(Get-WinEvent -LogName Security -Oldest -MaxEvents 1).TimeCreated
(Get-WinEvent -LogName Security -MaxEvents 1).TimeCreated
```

### Increase the Size (Administrator Rights Required)

The size is set in bytes (`/ms:`). Ready-to-use examples:

```powershell
# 128 MB - much better than the default and usually enough for a workstation
wevtutil sl Security /ms:134217728

# 512 MB - recommended minimum when you need several days of history
wevtutil sl Security /ms:536870912

# 1 GB - for servers or heavy auditing
wevtutil sl Security /ms:1073741824
```

The same change through PowerShell:

```powershell
Limit-EventLog -LogName Security -MaximumSize 512MB
```

Verify after changing the setting:

```powershell
wevtutil gl Security | findstr /i "maxSize"
Get-WinEvent -ListLog Security | Select-Object MaximumSizeInBytes, FileSize
```

**Important:** increasing the limit does not restore events that were already
overwritten. History starts accumulating from the moment the setting is applied.

### Optional

Enable the log if it is disabled:

```powershell
wevtutil sl Security /e:true
```

Set the retention policy when the log fills up (default is overwrite, `Circular`):

```powershell
# Overwrite old entries (typical for Security)
wevtutil sl Security /rt:true

# Do not overwrite; new events are not written while the log is full (rarely needed)
wevtutil sl Security /rt:false
```

For multiple machines, the same limit can be set through Group Policy:
**Computer Configuration → Policies → Administrative Templates →
Windows Components → Event Log Service → Security**.

## Deploy Under IIS

See [docs/01-deploy-iis.md](docs/01-deploy-iis.md) and `releases/install.ps1`.

## Documentation

- [docs/00-overview.md](docs/00-overview.md) — overview and architecture
- [docs/01-deploy-iis.md](docs/01-deploy-iis.md) — deploy under IIS
- [docs/02-security.md](docs/02-security.md) — keys, scopes, and audit
- [docs/03-api-reference.md](docs/03-api-reference.md) — API reference
- [docs/04-integration-guides.md](docs/04-integration-guides.md) — integration examples
- [docs/05-troubleshooting.md](docs/05-troubleshooting.md) — troubleshooting
