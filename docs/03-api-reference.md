# API Reference

Base URL: `http(s)://<host>:<port>/api/v1`  
Authentication: `X-API-Key: sp_<secret>` header, except for `/health`.  
Interactive specification: `/swagger`; machine-readable specification: `/swagger/v1/swagger.json`.

Response codes: `200` OK · `201` created · `400` bad request · `401` missing/invalid key ·
`403` missing required scope · `404` not found · `409` action failed · `429` rate limit.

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
