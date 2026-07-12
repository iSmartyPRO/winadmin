# Building and Installing Releases

## On the Target Computer (Server 2019+)

Release ZIP: **https://github.com/iSmartyPRO/winadmin/releases**

Detailed instructions with scripts and copy-paste blocks:  
**[package/docs/github-releases.md](package/docs/github-releases.md)**

### Quick Install (PowerShell as Administrator)

```powershell
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$dir = "$env:TEMP\winadmin-scripts"
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$base = 'https://raw.githubusercontent.com/iSmartyPRO/winadmin/main/releases'
Invoke-WebRequest "$base/download-release.ps1" -OutFile "$dir\download-release.ps1" -UseBasicParsing
Invoke-WebRequest "$base/install-from-github.ps1" -OutFile "$dir\install-from-github.ps1" -UseBasicParsing
& "$dir\install-from-github.ps1" -Port 8080
```

### Update (if the scripts are already in `C:\apps\WinAdmin\`)

```powershell
cd C:\apps\WinAdmin
.\update-release.ps1 -Port 8080
```

---

## Scripts

| Script | Location | Purpose |
|---|---|---|
| `download-release.ps1` | `releases/` + in the ZIP | Download and extract from GitHub |
| `install-from-github.ps1` | `releases/` + in the ZIP | Download and install the service |
| `update-release.ps1` | `releases/` + in the ZIP | Update an existing installation |
| `install-service.ps1` | `releases/` + in the ZIP | Windows service only |
| `build.ps1` | `releases/` | Build the package (developer) |
| `install.ps1` | `releases/` | Install under IIS |

---

## Publishing a New Release (developer)

The built package is **not stored in git** (~150-180 MB). It is published through GitHub Actions:

```powershell
git tag v1.0.1
git push origin v1.0.1
```

After a few minutes, the ZIP will appear at https://github.com/iSmartyPRO/winadmin/releases

### Build Locally

```powershell
.\releases\build.ps1
.\releases\build.ps1 -OutputPath ".\releases\v1.0.0"
```

`build.ps1`:

1. Builds the frontend (`npm run build` -> `wwwroot`)
2. Publishes the backend as self-contained (`win-x64`)
3. Copies documentation and scripts from `releases/package/` and `releases/*.ps1`

## Build Requirements

- .NET 10 SDK
- Node.js

The target machine **does not need anything installed** because the package is self-contained.
