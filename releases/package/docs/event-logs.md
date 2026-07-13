# Windows Logs - Server Configuration

## Permissions

- The **Security** log ("Authorization" preset) can be read only when WinAdmin runs
  **as Administrator** or under an account with rights to read the Security log.
- Without the required rights, the API returns **403**.

## Why There Are Few Records for "30 Days"

The default Security log size is **20 MB**, and its mode is **Circular**, so old events
are overwritten. Actual coverage can be **minutes or hours**, not weeks.
The "30 days" filter in WinAdmin shows only the events still present on disk.

## Check

```powershell
wevtutil gl Security

Get-WinEvent -ListLog Security | Select-Object LogMode, RecordCount,
  @{n='MaxMB';e={[math]::Round($_.MaximumSizeInBytes/1MB,1)}}

(Get-WinEvent -LogName Security -Oldest -MaxEvents 1).TimeCreated
(Get-WinEvent -LogName Security -MaxEvents 1).TimeCreated
```

## Increase Size (Server 2019)

```powershell
# 128 MB
wevtutil sl Security /ms:134217728

# 512 MB - recommended for a server
wevtutil sl Security /ms:536870912

# 1 GB - intensive auditing
wevtutil sl Security /ms:1073741824

# through PowerShell
Limit-EventLog -LogName Security -MaximumSize 512MB
```

Verify:

```powershell
wevtutil gl Security | findstr /i maxSize
```

Increasing the size **does not restore** already deleted events.

## GPO (multiple servers)

**Computer Configuration -> Administrative Templates -> Windows Components ->
Event Log Service -> Security** - set the maximum size.

## "Authorization" Preset in WinAdmin

Service logons (LogonType 3 and 5) and system accounts are hidden automatically
("Users only" toggle). Real sign-ins, sign-outs, and account changes remain visible.
