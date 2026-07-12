# Integration Guides

Examples for calling the WinAdmin API from other systems. Replace `HOST`, `PORT`, and
`sp_YOUR_KEY` with your values. The key must have the required scope (see
[02-security.md](02-security.md)).

## curl

```bash
# System information
curl -H "X-API-Key: sp_YOUR_KEY" http://HOST:PORT/api/v1/system

# Disks
curl -H "X-API-Key: sp_YOUR_KEY" http://HOST:PORT/api/v1/disks

# Restart a service
curl -X POST -H "X-API-Key: sp_YOUR_KEY" \
  http://HOST:PORT/api/v1/services/Spooler/restart

# Reboot in 60 seconds
curl -X POST -H "X-API-Key: sp_YOUR_KEY" -H "Content-Type: application/json" \
  -d '{"delaySeconds":60,"comment":"Update"}' \
  http://HOST:PORT/api/v1/power/reboot
```

## PowerShell

```powershell
$h = @{ "X-API-Key" = "sp_YOUR_KEY" }
$base = "http://HOST:PORT/api/v1"

# System information
Invoke-RestMethod -Uri "$base/system" -Headers $h

# Metrics for monitoring
$m = Invoke-RestMethod -Uri "$base/system/metrics" -Headers $h
"CPU: $($m.cpuUsagePercent)%  RAM: $($m.memoryUsagePercent)%"

# Stop a service
Invoke-RestMethod -Method Post -Uri "$base/services/Spooler/stop" -Headers $h

# Shut down and force applications to close
$body = @{ delaySeconds = 30; force = $true } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "$base/power/shutdown" -Headers $h `
  -Body $body -ContentType "application/json"
```

## C# (.NET HttpClient)

```csharp
using System.Net.Http;
using System.Net.Http.Json;

var http = new HttpClient { BaseAddress = new Uri("http://HOST:PORT/api/v1/") };
http.DefaultRequestHeaders.Add("X-API-Key", "sp_YOUR_KEY");

// System information
var system = await http.GetFromJsonAsync<JsonElement>("system");
Console.WriteLine(system.GetProperty("hostname").GetString());

// Restart a service
var resp = await http.PostAsync("services/Spooler/restart", null);
Console.WriteLine(await resp.Content.ReadAsStringAsync());

// Reboot
await http.PostAsJsonAsync("power/reboot", new { delaySeconds = 60, comment = "Maintenance" });
```

## Python (requests)

```python
import requests

BASE = "http://HOST:PORT/api/v1"
H = {"X-API-Key": "sp_YOUR_KEY"}

# System information
r = requests.get(f"{BASE}/system", headers=H, timeout=10)
r.raise_for_status()
print(r.json()["hostname"])

# Metrics
m = requests.get(f"{BASE}/system/metrics", headers=H).json()
print(f"CPU {m['cpuUsagePercent']}%  RAM {m['memoryUsagePercent']}%")

# Terminate a process by PID
requests.delete(f"{BASE}/processes/1234", headers=H)

# Reboot
requests.post(f"{BASE}/power/reboot", headers=H,
              json={"delaySeconds": 60, "comment": "Update"})
```

## Common Scenarios

**Fleet monitoring.** A monitoring system periodically polls `GET /system/metrics` and
`GET /disks` on each machine (using a key with `system.read` and `disks.read`) and
builds dashboards or alerts, for example when a volume is more than 90% full.

**Remote service restart from a service desk.** During an incident, an orchestrator
calls `POST /services/{name}/restart` (scope `services.manage`); WinAdmin records the
result and initiator in the audit log.

**Scheduled maintenance.** A scheduler sends `POST /power/reboot` with a delay and
comment (scope `power.manage`); if the maintenance window is canceled, it sends
`POST /power/cancel`.

## Error Handling

- `401` means the key is missing, invalid, or revoked.
- `403` means the key does not have the required scope.
- `409` means the action failed; the body contains `{ "success": false, "message": "..." }`.
- `429` means the rate limit was exceeded; retry later.

Always check the `success` field in management action responses.
