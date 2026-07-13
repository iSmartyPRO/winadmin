# Overview and Architecture

**WinAdmin** is a standalone web app for monitoring and managing a Windows machine
(workstation or server) hosted under IIS. Each machine runs one instance; that
instance manages its local system and exposes a REST API for integration with
external systems.

## Capabilities

- **Technical information:** OS, version, architecture, manufacturer/model, BIOS,
  CPU cores/threads, RAM size, uptime, network adapters, and addresses.
- **Explorer-style disks:** physical disks -> partitions -> logical volumes with
  colored usage bars, file system, and free space.
- **Live metrics:** CPU load, memory usage, and network traffic (receive/transmit).
- **Services:** list with status and startup type; start, stop, and restart.
- **Processes:** list of applications and background processes; terminate by PID.
- **Printers:** status and queue; pause, resume, and purge the queue.
- **Software:** installed applications (registry + Store) and Windows updates;
  uninstall and rollback with progress in a side drawer.
- **Power:** reboot, shut down, and cancel a scheduled action.
- **API access:** keys with granular scopes, local key administration, and audit log.
- **Documentation:** Swagger UI plus integration guides for curl, PowerShell, C#, and Python.

## Technologies

| Layer | Technology |
|------|------------|
| Backend | ASP.NET Core 10 (C#), `net10.0-windows` |
| Data collection | WMI/CIM (`System.Management`), `ServiceController`, `Process`, `PerformanceCounter`, P/Invoke |
| Storage | SQLite (EF Core) for hashed API keys and audit records |
| Frontend | React 19 + Vite + TypeScript + Ant Design + AG Grid + Recharts |
| Hosting | IIS (ASP.NET Core Module, in-process); SPA served from `wwwroot` |
| API | REST, `/api/v1` prefix, authentication through `X-API-Key` |

## Solution Layout

```
WinAdmin.slnx
├─ src/WinAdmin.Core            models, DTOs, interfaces, scopes
├─ src/WinAdmin.Infrastructure  data collection and actions (WMI/P/Invoke), storage (EF/SQLite)
├─ src/WinAdmin.Api             Web API + SPA hosting (Program.cs, controllers, auth)
├─ web                          React frontend (builds into src/WinAdmin.Api/wwwroot)
├─ deploy                       web.config, install.ps1
└─ docs                         documentation
```

## Requirements

- Windows 10/11 or Windows Server 2019/2022.
- IIS with the ASP.NET Core module (**ASP.NET Core Hosting Bundle**).
- For full management features (services, power), run the application pool under an
  account with local administrator rights (see [01-deploy-iis.md](01-deploy-iis.md)).

## Quick Start (Development)

```powershell
# Backend (Kestrel, port 5099)
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project src/WinAdmin.Api --urls http://localhost:5099

# Frontend (Vite dev, proxies /api to the backend)
npm --prefix web run dev
```

On first startup, WinAdmin creates an initial admin key, writes it to the log, and
saves it in `bootstrap-key.txt` next to the application.

See also: [01-deploy-iis.md](01-deploy-iis.md) · [02-security.md](02-security.md) ·
[03-api-reference.md](03-api-reference.md) · [04-integration-guides.md](04-integration-guides.md) ·
[05-troubleshooting.md](05-troubleshooting.md)
