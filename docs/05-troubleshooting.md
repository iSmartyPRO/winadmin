# Troubleshooting

## Reboot or Shutdown Returns an Error (Code 1314 / Privilege Not Held)

Cause: the worker process does not have the `SeShutdownPrivilege` privilege or
administrator rights. Fix: run the application pool under an account with local
administrator rights and the **Shut down the system** right (see the **Privilege
Model** section in [01-deploy-iis.md](01-deploy-iis.md)).

## Stopping a Service Returns "Action Failed"

Cause: the pool account has insufficient rights, the service does not allow stopping
(`canStop = false`), or dependent services are blocking the action. Check `canStop`
in `GET /services` and verify the account permissions.

## Empty Disk or Service Lists, or WMI Errors

- Make sure the **Windows Management Instrumentation (Winmgmt)** service is running.
- The pool account must have access to WMI; administrators have this by default.
- If the WMI repository is damaged, run `winmgmt /verifyrepository`.

## CPU Metrics Always Show 0%

The first `PerformanceCounter.NextValue()` call always returns 0; this is expected,
and the value appears on the second poll. The UI polls metrics every 3 seconds. If
values remain at 0, check the performance counters with `lodctr /R` to rebuild them,
then restart.

## 401 on Every Request

- Check the `X-API-Key` header and the key itself; it must not be revoked or expired.
- Right after installation, no operational keys exist yet. Use the initial key from
  `bootstrap-key.txt`.

## 403 Even with a Key

The key does not have the required scope. Grant the required scope or use a key with
the `admin` scope.

## 429 Too Many Requests

The rate limit was exceeded (120 requests per minute per key/IP). Reduce polling
frequency or distribute the load. The limit is configured in `Program.cs`
(`PermitLimit`, `Window`).

## Database: "no such table" or Data Is Not Saved

- Make sure `WinAdmin:DatabasePath` is set to a valid non-empty file path. An empty
  string creates a temporary database that is lost between connections.
- The pool account must have write permissions to the database directory.

## Application Does Not Start Under IIS (502.5 / ANCM)

- Is the **ASP.NET Core Hosting Bundle** installed? Run `iisreset` after installation.
- Enable stdout logging in `web.config` (`stdoutLogEnabled="true"`) and inspect files
  under `.\logs\stdout*`.
- Verify that the pool is in **No Managed Code** mode and `processPath` points to
  `.\WinAdmin.exe`.

## SPA Does Not Open (Placeholder or 404)

Build the frontend with `npm --prefix web run build` (places files in
`src/WinAdmin.Api/wwwroot`), then republish the application.
