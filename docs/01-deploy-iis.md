# Deploy Under IIS

## 1. Prerequisites

1. **IIS** with Web Server components. You can enable it from **Programs and
   Features** -> **Turn Windows features on or off** -> **Internet Information Services**.
2. **ASP.NET Core Hosting Bundle** (includes ASP.NET Core Module V2 and the runtime):
   <https://dotnet.microsoft.com/download/dotnet/10.0> -> **Hosting Bundle**.
   Run `iisreset` after installation.

## 2. Publish

```powershell
dotnet publish src/WinAdmin.Api -c Release -o C:\inetpub\WinAdmin
```

The frontend must be built into `wwwroot` before publishing (it is part of the project):

```powershell
npm --prefix web install
npm --prefix web run build   # places the build in src/WinAdmin.Api/wwwroot
```

## 3. Privilege Model (Important)

Full management operations (stopping services, rebooting, shutting down) require the
IIS worker process to have **administrator rights** and the **SeShutdownPrivilege**
privilege. Because of that, the application pool should run under a **dedicated
service account**, not under `ApplicationPoolIdentity`.

Recommended setup:

1. Create a domain or local account, for example `svc-WinAdmin` (commands are in
   [Create the Service Account](#4-create-the-service-account)).
2. Add it to the local **Administrators** group.
3. Confirm that it has the **Shut down the system** right (`secpol.msc` -> **Local
   Policies** -> **User Rights Assignment** -> **Shut down the system**).

> The security model relies on API access being limited by scoped keys and every
> action being audited. Restrict network access to the application port.

## 4. Create the Service Account

The account is not pre-created; an administrator creates it for the application and
sets the password. Choose one of the three options below.

### Option A. Local Account (Non-Domain Machine)

Use this for a standalone workstation or server. Run **as Administrator**:

```powershell
# 1. Create the account (choose your own password)
net user svc-WinAdmin "YourStrongPassword" /add
Set-LocalUser -Name svc-WinAdmin -PasswordNeverExpires $true

# 2. Add it to the local Administrators group for service and power management
$admins = (Get-LocalGroup -SID 'S-1-5-32-544').Name
Add-LocalGroupMember -Group $admins -Member svc-WinAdmin
```

Administrators have the **Shut down the system** right (`SeShutdownPrivilege`) by
default. During installation, use `.\svc-WinAdmin` and the password you set.

### Option B. Domain Account (Active Directory)

A domain administrator creates the account (`dsa.msc` or `New-ADUser`) and sets its
password:

```powershell
# On the domain controller
New-ADUser -Name svc-WinAdmin -SamAccountName svc-WinAdmin `
  -AccountPassword (Read-Host "Password" -AsSecureString) `
  -Enabled $true -PasswordNeverExpires $true
```

Then add it to the local Administrators group on each machine:

```powershell
$admins = (Get-LocalGroup -SID 'S-1-5-32-544').Name
Add-LocalGroupMember -Group $admins -Member "DOMAIN\svc-WinAdmin"
```

During installation, use `DOMAIN\svc-WinAdmin` and the domain password.

### Option C. gMSA Without a Password (Recommended in a Domain)

**Group Managed Service Account**: Active Directory generates and automatically
rotates the password, so you do not need to store or enter it.

```powershell
# On the domain controller (the forest needs one KDS Root Key)
Add-KdsRootKey -EffectiveImmediately   # if it does not already exist
New-ADServiceAccount -Name svc-WinAdmin -DNSHostName host.domain.local `
  -PrincipalsAllowedToRetrieveManagedPassword "WS-01$","WS-02$"

# On each machine that will run WinAdmin
Install-ADServiceAccount svc-WinAdmin
Test-ADServiceAccount svc-WinAdmin      # should return True
```

In IIS, set the pool identity to `DOMAIN\svc-WinAdmin$` with an **empty password**;
Windows supplies it automatically. Add the account to the machine's local
Administrators group as well.

> Do not confuse the service account password (set by you, or omitted for gMSA) with
> the **bootstrap admin key**. The bootstrap key is an API key generated automatically
> by the application on first startup (see [First Startup and Initial Key](#7-first-startup-and-initial-key)).

## 5. Automatic Install (Script)

```powershell
# Run as Administrator
$pwd = Read-Host "Service account password" -AsSecureString
.\deploy\install.ps1 -SiteName WinAdmin -Port 8080 `
    -PhysicalPath C:\inetpub\WinAdmin `
    -DataPath C:\ProgramData\WinAdmin `
    -ServiceAccount "DOMAIN\svc-WinAdmin" -ServicePassword $pwd
```

The script publishes the application, creates the pool (No Managed Code,
SpecificUser), creates the site on the selected port, and creates the SQLite data
directory.

## 6. Manual Install

1. Copy the published files to `C:\inetpub\WinAdmin`.
2. In **IIS Manager**, create the `WinAdmin` application pool:
   - .NET CLR version: **No Managed Code**;
   - Identity: **Custom account** -> service account.
3. Create the `WinAdmin` site: physical path is the publish directory, port is for
   example 8080, and application pool is `WinAdmin`.
4. Set the database path outside the application directory so reinstalls do not
   overwrite data. Use `appsettings.Production.json` or an environment variable:

   ```json
   {
     "WinAdmin": {
       "DatabasePath": "C:\\ProgramData\\WinAdmin\\WinAdmin.db"
     }
   }
   ```

   Grant the service account full access to this directory.

## 7. First Startup and Initial Key

On the first request, WinAdmin creates an initial **admin** key. It is:

- written to the application log (stdout/Event Log);
- saved in `bootstrap-key.txt` next to the application.

Copy the key, sign in to the UI (`http://<host>:<port>/`), create operational keys
with the required scopes, and **delete** `bootstrap-key.txt`. You can optionally set
your own initial key ahead of time:

```json
{ "WinAdmin": { "BootstrapKey": "sp_your_preconfigured_key" } }
```

## 8. HTTPS

For production, configure an HTTPS binding on the site with a certificate in IIS. In
non-Development environments, the application enables HTTPS redirect.

## 9. Verification

```powershell
Invoke-RestMethod http://localhost:8080/health
# { status = ok; machine = <name>; time = ... }
```

Open `http://localhost:8080/swagger` for the API specification.
