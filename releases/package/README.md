# WinAdmin v1.0.5 - Quick Start

Self-contained package for **Windows Server 2019** (and later), **x64**.  
You **do not need to install** .NET on the server because the runtime is already inside the folder.

## Contents

| File / folder | Purpose |
|---|---|
| `WinAdmin.exe` | Main application (API + web interface) |
| `wwwroot/` | Built frontend |
| `install-service.ps1` | Install as a Windows service |
| `download-release.ps1` | Download a release from GitHub |
| `update-release.ps1` | Update the installation from GitHub |
| `web.config` | IIS hosting support (optional) |
| `docs/` | Help: logs, security, **GitHub installation** |

After the first start, these files appear next to the application:

- `WinAdmin.db` - database (keys, users, audit), unless a separate path is configured
- `bootstrap-key.txt` - one-time admin API key, if no keys existed yet

---

## 1. Copy to the Server

1. Copy the **entire** `v1.0.0` folder to the target server, for example:
   ```
   C:\apps\WinAdmin\
   ```
2. Make sure the server is running **Windows x64** (not 32-bit).

For GitHub installation without manually downloading the ZIP, see **`docs/github-releases.md`**.

---

## 2. Quick Start (console)

Open **PowerShell as Administrator**:

```powershell
cd C:\apps\WinAdmin
.\WinAdmin.exe --urls http://0.0.0.0:8080
```

Open in a browser: **http://<server-name>:8080**

Health check:

```powershell
Invoke-RestMethod http://localhost:8080/health
```

Stop with `Ctrl + C` in the console window.

> **Administrator rights** are required to read the Security log ("Authorization") and to
> manage services/power. Without them, some features return 403 or an access error.

---

## 3. First Sign-In

On the first start there are no users yet. Create an administrator in a **new**
PowerShell window while the application is running:

```powershell
cd C:\apps\WinAdmin
.\WinAdmin.exe user add --login admin --password "YourStrongPassword" --scopes admin
```

Then sign in to the web interface with login `admin` and your password.

Alternatively, use the API key from `bootstrap-key.txt` (scope `admin`).  
**Delete the file** after copying the key.

---

## 4. Run as a Windows Service (recommended)

In **PowerShell as Administrator**, from the installation folder:

```powershell
cd C:\apps\WinAdmin
.\install-service.ps1 -Port 8080
```

The script:

- creates the `WinAdmin` service with automatic startup;
- opens the port in Windows Firewall;
- sets `WinAdmin__DatabasePath` -> `C:\ProgramData\WinAdmin\WinAdmin.db`.

Manage the service:

```powershell
Start-Service WinAdmin
Stop-Service WinAdmin
Get-Service WinAdmin
```

Delete the service:

```powershell
Stop-Service WinAdmin
sc.exe delete WinAdmin
```

### Manual Service Installation (without the script)

```powershell
sc.exe create WinAdmin binPath="C:\apps\WinAdmin\WinAdmin.exe --urls http://0.0.0.0:8080" start= auto
sc.exe start WinAdmin
```

---

## 5. Firewall (if you did not use install-service.ps1)

```powershell
New-NetFirewallRule -DisplayName "WinAdmin HTTP 8080" `
  -Direction Inbound -Protocol TCP -LocalPort 8080 -Action Allow
```

---

## 6. Persistent Settings (recommended)

Set these **before** the first start, or through machine environment variables:

```powershell
# Database (so it is not stored in the application folder)
[Environment]::SetEnvironmentVariable("WinAdmin__DatabasePath", "C:\ProgramData\WinAdmin\WinAdmin.db", "Machine")

# JWT secret (otherwise sessions reset on every restart)
[Environment]::SetEnvironmentVariable("WinAdmin__Jwt__Secret", "<random-long-base64-string>", "Machine")
```

After changing variables, **restart** the application or service.

---

## 7. Security Log ("Authorization" Section)

By default, the Security log is **20 MB**, so old records are overwritten quickly.
To keep multiple days of history, increase the size as Administrator:

```powershell
# 512 MB - recommended minimum for a server
wevtutil sl Security /ms:536870912

# verify
wevtutil gl Security | findstr /i maxSize
```

More details: `docs/event-logs.md`

---

## 8. Host under IIS (optional)

IIS requires the **ASP.NET Core Hosting Bundle** on the server (~25 MB).  
The self-contained exe can run **without IIS**, which is simpler for Server 2019.

If you still use IIS:

1. Install the [Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/10.0) for .NET 10.
2. Copy the folder to `C:\inetpub\WinAdmin`.
3. Configure the site with `web.config` from this folder (in-process).
4. Use an application pool with **No Managed Code** and an account with local administrator rights.

Full instructions: `docs/deploy-iis.md` (in the source repository).

---

## 9. CLI: User Management

```powershell
.\WinAdmin.exe user add --login operator --password "..." --scopes "system.read,services.read"
.\WinAdmin.exe user list
.\WinAdmin.exe user set-password --login admin --password "new"
```

---

## 10. Troubleshooting

| Symptom | Solution |
|---|---|
| 403 in "Authorization" | Run as Administrator |
| Few events for "30 days" | Increase the Security log size (section 7) |
| 401 on sign-in | Create a user (`user add`) |
| Port is busy | Change the port: `--urls http://0.0.0.0:9090` |
| Sessions reset | Set `WinAdmin__Jwt__Secret` |
| Cannot open from another machine | Firewall (section 5), `0.0.0.0` in `--urls` |

Swagger API: `http://<server>:8080/swagger`

---

## System Requirements

- Windows Server 2019 / 2022 / 2025 or Windows 10/11 **x64**
- ~150 MB of disk space for the application
- Local administrator rights for full functionality

Version: **1.0.0** / Build: self-contained `win-x64` / .NET 10
