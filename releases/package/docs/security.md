# Security - Quick Reference

## Web Interface Sign-In

1. Create a user once:
   ```powershell
   .\WinAdmin.exe user add --login admin --password "<password>" --scopes admin
   ```
2. Sign in on the login page with the username and password.

## API Keys

- JWT alternative: `X-API-Key: sp_<secret>` header.
- Initial key: `bootstrap-key.txt`, created on first startup if no keys exist.
- **Delete** `bootstrap-key.txt` after copying the key.

## Important Environment Variables

| Variable | Purpose |
|---|---|
| `WinAdmin__DatabasePath` | Path to SQLite (`WinAdmin.db`) |
| `WinAdmin__Jwt__Secret` | Persistent JWT secret; without it, sessions reset after restart |
| `WinAdmin__BootstrapKey` | Preconfigure your own bootstrap key (optional) |

Example (machine scope, as Administrator):

```powershell
[Environment]::SetEnvironmentVariable("WinAdmin__DatabasePath", "C:\ProgramData\WinAdmin\WinAdmin.db", "Machine")
[Environment]::SetEnvironmentVariable("WinAdmin__Jwt__Secret", "<long-random-string>", "Machine")
```

## Scopes (for API keys and users)

| Scope | Access |
|---|---|
| `system.read` | System, metrics |
| `disks.read` | Disks |
| `services.read` / `services.manage` | Services |
| `processes.read` / `processes.manage` | Processes |
| `printers.read` / `printers.manage` | Printers |
| `power.manage` | Restart/shutdown |
| `eventlogs.read` | Windows logs |
| `admin` | Everything plus keys, users, audit |

## Audit

All management actions are written to the audit log (UI: **Audit**, API: `GET /api/v1/audit`).

## Server Recommendations

- Run under an account with local administrator rights.
- Set `WinAdmin__Jwt__Secret` before production use.
- Store the database in `C:\ProgramData\WinAdmin\`, not in the application folder.
- Restrict port access with Windows Firewall to the required subnets only.
- Use HTTPS behind a reverse proxy or IIS if access is external.
