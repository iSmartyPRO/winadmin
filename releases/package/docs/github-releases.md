# Installing and Updating from GitHub Releases

The built package is published here: **https://github.com/iSmartyPRO/winadmin/releases**

The target computer **does not need** git, the .NET SDK, or Node.js; only PowerShell and administrator rights are required.

---

## Scripts (in the installation folder or `releases/` in the repository)

| Script | Purpose |
|---|---|
| `download-release.ps1` | Download and extract the ZIP |
| `install-from-github.ps1` | Download and install the service |
| `update-release.ps1` | Update an existing installation |
| `install-service.ps1` | Only register the service, if the ZIP is already extracted |

---

## Option A - One Command (initial installation)

Run PowerShell **as Administrator** on the target server.

Download scripts from GitHub and install the latest release to `C:\apps\WinAdmin` on port `8080`:

```powershell
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$dir = "$env:TEMP\winadmin-scripts"
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$base = 'https://raw.githubusercontent.com/iSmartyPRO/winadmin/main/releases'
Invoke-WebRequest "$base/download-release.ps1" -OutFile "$dir\download-release.ps1" -UseBasicParsing
Invoke-WebRequest "$base/install-from-github.ps1" -OutFile "$dir\install-from-github.ps1" -UseBasicParsing
& "$dir\install-from-github.ps1" -Port 8080
```

Specific version and another port:

```powershell
& "$dir\install-from-github.ps1" -Version 1.0.0 -InstallPath C:\apps\WinAdmin -Port 9090
```

Create a user:

```powershell
cd C:\apps\WinAdmin
.\WinAdmin.exe user add --login admin --password "YourPassword" --scopes admin
```

---

## Option B - Only Download and Extract

```powershell
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$dir = "$env:TEMP\winadmin-scripts"
New-Item -ItemType Directory -Force -Path $dir | Out-Null
Invoke-WebRequest 'https://raw.githubusercontent.com/iSmartyPRO/winadmin/main/releases/download-release.ps1' `
  -OutFile "$dir\download-release.ps1" -UseBasicParsing

# latest release
& "$dir\download-release.ps1" -InstallPath C:\apps\WinAdmin

# or a specific version
& "$dir\download-release.ps1" -Version 1.0.0 -InstallPath C:\apps\WinAdmin
```

Then run manually:

```powershell
cd C:\apps\WinAdmin
.\install-service.ps1 -Port 8080
```

---

## Option C - If the Scripts Are Already in the Installation Folder

After the first installation, `download-release.ps1` and `update-release.ps1` are in `C:\apps\WinAdmin\`.

**Update to the latest version:**

```powershell
cd C:\apps\WinAdmin
.\update-release.ps1 -Port 8080
```

**Update to a specific version:**

```powershell
.\update-release.ps1 -Version 1.0.1 -Port 9090
```

The database (`C:\ProgramData\WinAdmin\WinAdmin.db`) is **not deleted** during updates.

---

## Option D - Manually through a Browser

1. Open https://github.com/iSmartyPRO/winadmin/releases  
2. Download `WinAdmin-x.y.z-win-x64.zip`  
3. Extract it to `C:\apps\WinAdmin\`  
4. Run `install-service.ps1` (see README.md in the package root)

---

## Option E - Copy and Paste without Scripts

Latest release:

```powershell
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$installDir = 'C:\apps\WinAdmin'
$repo = 'iSmartyPRO/winadmin'

$release = Invoke-RestMethod "https://api.github.com/repos/$repo/releases/latest" -Headers @{ 'User-Agent' = 'WinAdmin' }
$asset = $release.assets | Where-Object { $_.name -like 'WinAdmin-*-win-x64.zip' } | Select-Object -First 1
$zip = Join-Path $env:TEMP $asset.name

Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -UseBasicParsing
if (Test-Path $installDir) { Remove-Item $installDir -Recurse -Force }
New-Item -ItemType Directory -Path $installDir | Out-Null
Expand-Archive -Path $zip -DestinationPath $installDir -Force

cd $installDir
.\install-service.ps1 -Port 8080
```

Specific version `1.0.0`:

```powershell
$version = '1.0.0'
$release = Invoke-RestMethod "https://api.github.com/repos/iSmartyPRO/winadmin/releases/tags/v$version" -Headers @{ 'User-Agent' = 'WinAdmin' }
$asset = $release.assets | Where-Object { $_.name -eq "WinAdmin-$version-win-x64.zip" }
# ... continue as above
```

---

## Script Parameters

### download-release.ps1

| Parameter | Default | Description |
|---|---|---|
| `-Repo` | `iSmartyPRO/winadmin` | GitHub repository |
| `-Version` | (empty) | Version without `v`; empty = latest |
| `-InstallPath` | `C:\apps\WinAdmin` | Where to extract |
| `-Token` | (empty) | PAT for a private repo |

### install-from-github.ps1

All `download-release.ps1` parameters plus:

| Parameter | Default | Description |
|---|---|---|
| `-Port` | `8080` | HTTP port |
| `-ServiceName` | `WinAdmin` | Windows service name |

### update-release.ps1

Same parameters as `install-from-github.ps1`. Stops the service before replacing files.

---

## Private Repository

```powershell
$token = 'ghp_xxxxxxxx'
& .\download-release.ps1 -Token $token -InstallPath C:\apps\WinAdmin
```

---

## Requirements

- Windows Server 2019+ / Windows 10/11 **x64**
- PowerShell 5.1+ (built into Windows)
- **Local administrator** rights
- Outbound HTTPS to `github.com`, or a ZIP from a USB drive/network share
