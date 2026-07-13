# API Reference

Base URL: `http(s)://<host>:<port>/api/v1`  
Authentication: `X-API-Key: sp_<secret>` header, except for `/health`.  
Interactive specification: `/swagger`; machine-readable specification: `/swagger/v1/swagger.json`.

Response codes: `200` OK · `201` created · `202` accepted (background job) · `204` no content ·
`400` bad request · `401` missing/invalid key · `403` missing required scope · `404` not found ·
`409` action failed · `429` rate limit.

---

## System

### `GET /system` — scope `system.read`
Machine summary.

```json
{
  "hostname": "WS-01", "domain": "CORP", "osName": "Windows 11 Pro",
  "osVersion": "10.0.26200", "osArchitecture": "64-bit",
  "manufacturer": "Dell Inc.", "model": "Latitude", "biosVersion": "1.2.3",
  "cpuName": "Intel Core Ultra 7", "cpuPhysicalCores": 16, "cpuLogicalCores": 22,
  "totalMemoryBytes": 16730009600, "lastBootTime": "2026-06-23T08:00:00+06:00",
  "uptime": "10:02:33", "networkAdapters": [
    { "name": "Ethernet", "macAddress": "AA:BB:...", "ipAddresses": ["192.168.1.5"], "isUp": true, "speedBitsPerSec": 1000000000 }
  ]
}
```

### `GET /system/metrics` — scope `system.read`
Point-in-time metrics.

```json
{ "cpuUsagePercent": 7.6, "memoryTotalBytes": 16730009600, "memoryUsedBytes": 14500000000,
  "memoryUsagePercent": 86.8, "networkBytesSentPerSec": 92600, "networkBytesReceivedPerSec": 19000,
  "timestamp": "2026-06-23T12:00:00Z" }
```

## Disks

### `GET /disks` — scope `disks.read`
Physical disks with volumes.

```json
[ { "model": "SSSTC CL4-8D1024", "interfaceType": "SCSI", "mediaType": "SSD",
    "sizeBytes": 1024209543168, "partitions": 3,
    "volumes": [ { "drive": "C:", "label": "iDisk", "fileSystem": "NTFS",
      "driveType": "Fixed", "totalBytes": 1023117619200, "freeBytes": 565251514368,
      "usedBytes": 457866104832, "usedPercent": 44.8 } ] } ]
```

## Services

### `GET /services` — scope `services.read`
```json
[ { "name": "Spooler", "displayName": "Print Spooler", "status": "Running",
    "startType": "Auto", "canStop": true, "canPauseAndContinue": false, "account": "LocalSystem" } ]
```

### `POST /services/{name}/{action}` — scope `services.manage`
`action` is one of `start` | `stop` | `restart`. Response: `OperationResult` (`200` or `409`).

```json
{ "success": true, "message": "Service 'Spooler' restarted" }
```

## Processes

### `GET /processes` — scope `processes.read`
```json
[ { "pid": 1234, "name": "chrome", "mainWindowTitle": "...", "workingSetBytes": 650000000,
    "threadCount": 42, "startTime": "...", "hasWindow": true } ]
```

### `DELETE /processes/{pid}` — scope `processes.manage`
Terminates the process, including its child process tree. Response: `OperationResult`.

## Printers

### `GET /printers` — scope `printers.read`
```json
[ { "name": "HP M428", "portName": "192.168.1.50", "driverName": "HP ...",
    "isDefault": true, "isShared": false, "workOffline": false, "status": "Idle", "queuedJobs": 0 } ]
```

### `POST /printers/{name}/{action}` — scope `printers.manage`
`action` is one of `pause` | `resume` | `purge`. Response: `OperationResult`.

## Power

### `POST /power/reboot` · `POST /power/shutdown` — scope `power.manage`
Optional body:

```json
{ "delaySeconds": 30, "comment": "Scheduled maintenance", "force": false }
```

### `POST /power/cancel` — scope `power.manage`
Cancels the scheduled action. Response: `OperationResult`.

## Software

Installed applications (Uninstall registry + Microsoft Store) and Windows updates.
Identifiers use **prefixes**: `reg:` (registry), `store:` (Microsoft Store), `upd:` (KB).
In path parameters `{id}` must be **URL-encoded**
(for example `reg:Google.Chrome` → `reg%3AGoogle.Chrome`).

Destructive operations (uninstall / rollback) run as **background jobs** with status
polling. Jobs are stored **in process memory** — they are lost after a WinAdmin restart;
completed jobs are removed by TTL (~1 hour). A job in `Running` longer than **30 minutes**
is automatically marked `Failed`. At most **one** active operation (`Queued`/`Running`)
is allowed; a second start returns `409`:

```json
{ "message": "Another software job is already active.", "activeJobId": "a1b2c3" }
```

### `GET /software/applications` — scope `software.read`
List of installed applications.

```json
[ { "id": "reg:Google.Chrome", "name": "Google Chrome", "version": "126.0.6478.127",
    "publisher": "Google LLC", "installDate": "2025-03-15T00:00:00",
    "installLocation": "C:\\Program Files\\Google\\Chrome\\Application",
    "sizeBytes": 524288000, "source": "Registry", "isSystem": false,
    "canUninstall": true, "uninstallString": "..." },
  { "id": "store:Microsoft.WindowsTerminal_8wekyb3d8bbwe!App", "name": "Terminal",
    "version": "1.20.11281.0", "publisher": "Microsoft Corporation", "installDate": null,
    "installLocation": null, "sizeBytes": null, "source": "Store", "isSystem": false,
    "canUninstall": true, "uninstallString": null } ]
```

`source`: `Registry` | `Store`. `isSystem` marks system/framework packages
(hidden in the UI by default). `canUninstall` indicates whether uninstall is available.

### `POST /software/applications/{id}/uninstall` — scope `software.manage`
Starts application uninstall. `{id}` is a prefixed id (`reg:…` or `store:…`), URL-encoded.
Response `202` + `SoftwareJob`. Unknown id → `404`; cannot uninstall → `400`;
active job already exists → `409` (see body above).

### `GET /software/updates` — scope `software.read`
List of installed Windows updates.

```json
[ { "id": "upd:KB5039893", "kbArticle": "KB5039893", "title": "2024-06 Cumulative Update",
    "description": "...", "installedOn": "2024-06-12T00:00:00",
    "canUninstall": true, "canRollback": false } ]
```

### `POST /software/updates/{id}/uninstall` — scope `software.manage`
Uninstall an update. `{id}` is a prefixed id (`upd:KB…`), URL-encoded.
Response `202` + `SoftwareJob`. Errors match applications.

### `POST /software/updates/{id}/rollback` — scope `software.manage`
Roll back an update (only when `canRollback=true`). `{id}` is a prefixed id (`upd:KB…`), URL-encoded.
Response `202` + `SoftwareJob`.

### `GET /software/jobs/{jobId}` — scope `software.manage`
Current job status (UI polls about once per second).

```json
{ "id": "a1b2c3", "type": "UninstallApp", "targetId": "reg:Google.Chrome",
  "targetName": "Google Chrome", "status": "Running", "progressPercent": 45,
  "statusMessage": "Uninstalling...", "error": null,
  "startedAt": "2026-07-12T10:00:00Z", "finishedAt": null }
```

`type`: `UninstallApp` | `UninstallUpdate` | `RollbackUpdate`.
`status`: `Queued` | `Running` | `Succeeded` | `Failed`.
`progressPercent` is `0`–`100` or `null` (indeterminate).
Job not found → `404`.

### `GET /software/jobs/active` — scope `software.manage`
Current active job (`Queued`/`Running`) or `204 No Content` when idle.
Used by the UI to restore the drawer after a page reload.

## Administration

### `GET /apikeys` · `GET /apikeys/scopes` · `POST /apikeys` · `DELETE /apikeys/{id}` — scope `admin`
Create a key:

```json
// Request
{ "name": "monitoring", "scopes": ["system.read","disks.read"], "expiresAt": "2027-01-01T00:00:00Z" }
// 201 Response
{ "key": { "id": "...", "name": "monitoring", "scopes": [...], "hint": "Ab12" },
  "plaintextKey": "sp_..." }   // shown once
```

### `GET /audit?limit=200&actor=<name>` — scope `admin`
Audit log entries in descending time order.

## Service

### `GET /health` — no key required
```json
{ "status": "ok", "machine": "WS-01", "time": "2026-06-23T12:00:00Z" }
```
