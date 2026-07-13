# Server Roles Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** On Windows Server, show a «Роли сервера» menu item and a read-only page listing installed Server Manager roles (display name + description); hide the feature on client OS.

**Architecture:** Extend `SystemInfo` with `IsWindowsServer` from WMI `ProductType` (2 or 3). New `GET /api/v1/server-roles` (scope `system.read`) runs PowerShell `Get-WindowsFeature`, filters `InstallState=Installed` and `FeatureType=Role`, and returns `ServerRoleInfo[]`. Frontend gates the sidebar item on `isWindowsServer` and renders an AG Grid page like Services.

**Tech Stack:** ASP.NET Core / C# (`WinAdmin.*`), WMI + PowerShell ServerManager, React 19 + TypeScript + Ant Design + AG Grid, xUnit.

## Global Constraints

- Detect Server via WMI `ProductType` ∈ {2, 3} — never `OsName.Contains("Server")` (spec: `docs/superpowers/specs/2026-07-13-server-roles-design.md`).
- List only installed **Roles** (`FeatureType -eq 'Role'`); exclude Role Services and Features.
- Read-only: no install/uninstall APIs or UI.
- Reuse scope `system.read` — do **not** add `serverroles.read`.
- Non-Server: menu hidden; API returns `[]` (not 404); page Empty state if URL opened directly.
- API path must be kebab-case: `/api/v1/server-roles` (override `[controller]` like `ExcludedUsersController`).
- UI copy in Russian to match current main UI: «Роли сервера», «Имя», «Описание».

## File structure

| File | Responsibility |
|---|---|
| `src/backend/WinAdmin.Core/Models/SystemInfo.cs` | Add `IsWindowsServer` |
| `src/backend/WinAdmin.Core/Models/ServerRoleModels.cs` | `ServerRoleInfo` DTO |
| `src/backend/WinAdmin.Core/Abstractions/IServerRolesService.cs` | Service contract |
| `src/backend/WinAdmin.Infrastructure/System/ServerOs.cs` | Pure `IsWindowsServer(productType)` |
| `src/backend/WinAdmin.Infrastructure/MachineInfo/SystemInfoService.cs` | Read `ProductType`, set flag |
| `src/backend/WinAdmin.Infrastructure/ServerRoles/ServerRoleJsonParser.cs` | Parse PowerShell JSON → roles |
| `src/backend/WinAdmin.Infrastructure/ServerRoles/ServerRolesService.cs` | ProductType gate + PowerShell |
| `src/backend/WinAdmin.Api/Controllers/ServerRolesController.cs` | `GET` endpoint |
| `src/backend/WinAdmin.Infrastructure/DependencyInjection.cs` | Register service |
| `src/tests/WinAdmin.Tests/ServerOsTests.cs` | ProductType mapping tests |
| `src/tests/WinAdmin.Tests/ServerRoleJsonParserTests.cs` | JSON parse tests |
| `src/frontend/src/api/types.ts` | Types |
| `src/frontend/src/api/client.ts` | `api.serverRoles` |
| `src/frontend/src/pages/ServerRoles.tsx` | Page |
| `src/frontend/src/components/AppLayout.tsx` | Conditional menu |
| `src/frontend/src/App.tsx` | Route + pass flag |
| `src/frontend/src/pages/ApiDocs.tsx` | Document endpoint |
| `docs/03-api-reference.md` | Document `isWindowsServer` + endpoint |

---

### Task 1: Detect Windows Server (`IsWindowsServer`)

**Files:**
- Create: `src/backend/WinAdmin.Infrastructure/System/ServerOs.cs`
- Create: `src/tests/WinAdmin.Tests/ServerOsTests.cs`
- Modify: `src/backend/WinAdmin.Core/Models/SystemInfo.cs`
- Modify: `src/backend/WinAdmin.Infrastructure/MachineInfo/SystemInfoService.cs`
- Modify: `src/frontend/src/api/types.ts` (add `isWindowsServer: boolean` to `SystemInfo`)
- Modify: `docs/03-api-reference.md` (add field to `GET /system` sample)

**Interfaces:**
- Produces: `ServerOs.IsWindowsServer(int productType) -> bool`; `SystemInfo.IsWindowsServer`; JSON `isWindowsServer`.
- Consumes: existing WMI helpers in `SystemInfoService`.

- [ ] **Step 1: Write failing tests for `ServerOs`**

Create `src/tests/WinAdmin.Tests/ServerOsTests.cs`:

```csharp
using WinAdmin.Infrastructure.System;

namespace WinAdmin.Tests;

public sealed class ServerOsTests
{
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(99, false)]
    public void IsWindowsServer_MapsProductType(int productType, bool expected)
    {
        Assert.Equal(expected, ServerOs.IsWindowsServer(productType));
    }
}
```

- [ ] **Step 2: Run tests — expect FAIL**

Run: `dotnet test src/tests/WinAdmin.Tests/WinAdmin.Tests.csproj --filter "FullyQualifiedName~ServerOsTests" -v n`

Expected: FAIL (type/namespace not found).

- [ ] **Step 3: Implement `ServerOs`**

Create `src/backend/WinAdmin.Infrastructure/System/ServerOs.cs`:

```csharp
namespace WinAdmin.Infrastructure.System;

/// <summary>Helpers for Win32_OperatingSystem.ProductType.</summary>
public static class ServerOs
{
    /// <summary>1 = Workstation, 2 = Domain Controller, 3 = Server.</summary>
    public static bool IsWindowsServer(int productType) => productType is 2 or 3;
}
```

- [ ] **Step 4: Extend `SystemInfo` and wire WMI**

In `SystemInfo.cs`, add after `OsArchitecture`:

```csharp
    /// <summary>True when Win32_OperatingSystem.ProductType is Domain Controller (2) or Server (3).</summary>
    public bool IsWindowsServer { get; init; }
```

In `SystemInfoService.GetSystemInfo()`, change the OS query to include `ProductType`:

```csharp
        var os = QueryFirst("SELECT Caption, Version, OSArchitecture, LastBootUpTime, ProductType FROM Win32_OperatingSystem");
```

And set the property on the returned object:

```csharp
            IsWindowsServer = ServerOs.IsWindowsServer(AsInt(os, "ProductType")),
```

Add `using WinAdmin.Infrastructure.System;` at the top of `SystemInfoService.cs`.

- [ ] **Step 5: Run tests — expect PASS**

Run: `dotnet test src/tests/WinAdmin.Tests/WinAdmin.Tests.csproj --filter "FullyQualifiedName~ServerOsTests" -v n`

Expected: PASS.

- [ ] **Step 6: Update frontend type + API docs sample**

In `src/frontend/src/api/types.ts`, add to `SystemInfo`:

```typescript
  isWindowsServer: boolean
```

In `docs/03-api-reference.md` under `GET /system` JSON sample, add `"isWindowsServer": false` next to the OS fields.

- [ ] **Step 7: Commit**

```bash
git add src/backend/WinAdmin.Infrastructure/System/ServerOs.cs \
  src/tests/WinAdmin.Tests/ServerOsTests.cs \
  src/backend/WinAdmin.Core/Models/SystemInfo.cs \
  src/backend/WinAdmin.Infrastructure/MachineInfo/SystemInfoService.cs \
  src/frontend/src/api/types.ts \
  docs/03-api-reference.md
git commit -m "feat: detect Windows Server via WMI ProductType"
```

---

### Task 2: Parse installed roles from PowerShell JSON

**Files:**
- Create: `src/backend/WinAdmin.Core/Models/ServerRoleModels.cs`
- Create: `src/backend/WinAdmin.Infrastructure/ServerRoles/ServerRoleJsonParser.cs`
- Create: `src/tests/WinAdmin.Tests/ServerRoleJsonParserTests.cs`

**Interfaces:**
- Produces: `ServerRoleInfo { DisplayName, Description }`; `ServerRoleJsonParser.Parse(string json) -> IReadOnlyList<ServerRoleInfo>`.
- Consumed by Task 3 (`ServerRolesService`).

- [ ] **Step 1: Write failing parser tests**

Create `src/tests/WinAdmin.Tests/ServerRoleJsonParserTests.cs`:

```csharp
using WinAdmin.Infrastructure.ServerRoles;

namespace WinAdmin.Tests;

public sealed class ServerRoleJsonParserTests
{
    [Fact]
    public void Parse_EmptyOrNullish_ReturnsEmpty()
    {
        Assert.Empty(ServerRoleJsonParser.Parse(""));
        Assert.Empty(ServerRoleJsonParser.Parse("   "));
        Assert.Empty(ServerRoleJsonParser.Parse("null"));
    }

    [Fact]
    public void Parse_SingleObject_ReturnsOneRole()
    {
        const string json = """{"DisplayName":"DNS Server","Description":"Name resolution"}""";
        var roles = ServerRoleJsonParser.Parse(json);
        Assert.Single(roles);
        Assert.Equal("DNS Server", roles[0].DisplayName);
        Assert.Equal("Name resolution", roles[0].Description);
    }

    [Fact]
    public void Parse_Array_ReturnsAllRoles()
    {
        const string json = """
            [
              {"DisplayName":"Active Directory Domain Services","Description":"AD DS"},
              {"DisplayName":"Web Server (IIS)","Description":"IIS"}
            ]
            """;
        var roles = ServerRoleJsonParser.Parse(json);
        Assert.Equal(2, roles.Count);
        Assert.Equal("Active Directory Domain Services", roles[0].DisplayName);
        Assert.Equal("Web Server (IIS)", roles[1].DisplayName);
    }

    [Fact]
    public void Parse_CamelCaseProperties_Works()
    {
        const string json = """[{"displayName":"File Server","description":"SMB"}]""";
        var roles = ServerRoleJsonParser.Parse(json);
        Assert.Single(roles);
        Assert.Equal("File Server", roles[0].DisplayName);
        Assert.Equal("SMB", roles[0].Description);
    }

    [Fact]
    public void Parse_SkipsEntriesWithoutDisplayName()
    {
        const string json = """[{"DisplayName":"","Description":"x"},{"DisplayName":"DHCP","Description":"leases"}]""";
        var roles = ServerRoleJsonParser.Parse(json);
        Assert.Single(roles);
        Assert.Equal("DHCP", roles[0].DisplayName);
    }

    [Fact]
    public void Parse_MalformedJson_ReturnsEmpty()
    {
        Assert.Empty(ServerRoleJsonParser.Parse("{not-json"));
    }
}
```

- [ ] **Step 2: Run tests — expect FAIL**

Run: `dotnet test src/tests/WinAdmin.Tests/WinAdmin.Tests.csproj --filter "FullyQualifiedName~ServerRoleJsonParserTests" -v n`

Expected: FAIL (types missing).

- [ ] **Step 3: Add model + parser**

Create `src/backend/WinAdmin.Core/Models/ServerRoleModels.cs`:

```csharp
namespace WinAdmin.Core.Models;

/// <summary>Установленная роль Windows Server (Server Manager).</summary>
public sealed record ServerRoleInfo
{
    public required string DisplayName { get; init; }
    public required string Description { get; init; }
}
```

Create `src/backend/WinAdmin.Infrastructure/ServerRoles/ServerRoleJsonParser.cs`:

```csharp
using System.Text.Json;
using WinAdmin.Core.Models;

namespace WinAdmin.Infrastructure.ServerRoles;

public static class ServerRoleJsonParser
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    private sealed class Row
    {
        public string? DisplayName { get; set; }
        public string? Description { get; set; }
    }

    public static IReadOnlyList<ServerRoleInfo> Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Trim().Equals("null", StringComparison.OrdinalIgnoreCase))
            return [];

        try
        {
            using var doc = JsonDocument.Parse(json);
            IEnumerable<Row> rows = doc.RootElement.ValueKind switch
            {
                JsonValueKind.Array => JsonSerializer.Deserialize<List<Row>>(json, Options) ?? [],
                JsonValueKind.Object =>
                [
                    JsonSerializer.Deserialize<Row>(json, Options) ?? new Row()
                ],
                _ => [],
            };

            return rows
                .Where(r => !string.IsNullOrWhiteSpace(r.DisplayName))
                .Select(r => new ServerRoleInfo
                {
                    DisplayName = r.DisplayName!.Trim(),
                    Description = (r.Description ?? string.Empty).Trim(),
                })
                .OrderBy(r => r.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
```

- [ ] **Step 4: Run tests — expect PASS**

Run: `dotnet test src/tests/WinAdmin.Tests/WinAdmin.Tests.csproj --filter "FullyQualifiedName~ServerRoleJsonParserTests" -v n`

Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/backend/WinAdmin.Core/Models/ServerRoleModels.cs \
  src/backend/WinAdmin.Infrastructure/ServerRoles/ServerRoleJsonParser.cs \
  src/tests/WinAdmin.Tests/ServerRoleJsonParserTests.cs
git commit -m "feat: parse installed Server Role JSON payloads"
```

---

### Task 3: Server roles API (`GET /api/v1/server-roles`)

**Files:**
- Create: `src/backend/WinAdmin.Core/Abstractions/IServerRolesService.cs`
- Create: `src/backend/WinAdmin.Infrastructure/ServerRoles/ServerRolesService.cs`
- Create: `src/backend/WinAdmin.Api/Controllers/ServerRolesController.cs`
- Modify: `src/backend/WinAdmin.Infrastructure/DependencyInjection.cs`
- Modify: `docs/03-api-reference.md`
- Modify: `src/frontend/src/pages/ApiDocs.tsx`

**Interfaces:**
- Consumes: `ServerOs.IsWindowsServer`, `ServerRoleJsonParser.Parse`, WMI `ProductType`.
- Produces: `IServerRolesService.GetInstalledRoles() -> IReadOnlyList<ServerRoleInfo>`; HTTP `GET /api/v1/server-roles`.

- [ ] **Step 1: Add interface**

Create `src/backend/WinAdmin.Core/Abstractions/IServerRolesService.cs`:

```csharp
using WinAdmin.Core.Models;

namespace WinAdmin.Core.Abstractions;

public interface IServerRolesService
{
    IReadOnlyList<ServerRoleInfo> GetInstalledRoles();
}
```

- [ ] **Step 2: Implement `ServerRolesService`**

Create `src/backend/WinAdmin.Infrastructure/ServerRoles/ServerRolesService.cs`:

```csharp
using System.Diagnostics;
using System.Management;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Extensions.Logging;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Infrastructure.System;

namespace WinAdmin.Infrastructure.ServerRoles;

[SupportedOSPlatform("windows")]
public sealed class ServerRolesService : IServerRolesService
{
    private readonly ILogger<ServerRolesService> _logger;

    public ServerRolesService(ILogger<ServerRolesService> logger) => _logger = logger;

    public IReadOnlyList<ServerRoleInfo> GetInstalledRoles()
    {
        if (!ServerOs.IsWindowsServer(ReadProductType()))
            return [];

        try
        {
            var json = RunPowerShell("""
                Import-Module ServerManager -ErrorAction Stop;
                Get-WindowsFeature |
                  Where-Object { $_.InstallState -eq 'Installed' -and $_.FeatureType -eq 'Role' } |
                  Select-Object DisplayName, Description |
                  ConvertTo-Json -Compress
                """);
            return ServerRoleJsonParser.Parse(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enumerate installed Windows Server roles");
            throw;
        }
    }

    private static int ReadProductType()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT ProductType FROM Win32_OperatingSystem");
            foreach (ManagementBaseObject o in searcher.Get())
            {
                if (o["ProductType"] is { } v && int.TryParse(v.ToString(), out var pt))
                    return pt;
            }
        }
        catch
        {
            // Fall through — treat as non-server.
        }
        return 1;
    }

    private static string RunPowerShell(string script)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command -",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            },
        };

        process.Start();
        process.StandardInput.Write(script);
        process.StandardInput.Close();

        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(120_000);

        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(stderr) ? $"PowerShell exited {process.ExitCode}" : stderr.Trim());

        return stdout.Trim();
    }
}
```

- [ ] **Step 3: Controller + DI**

Create `src/backend/WinAdmin.Api/Controllers/ServerRolesController.cs`:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Controllers;

/// <summary>Установленные роли Windows Server (только чтение).</summary>
[Route("api/v1/server-roles")]
public sealed class ServerRolesController : WinAdminControllerBase
{
    private readonly IServerRolesService _roles;

    public ServerRolesController(IServerRolesService roles) => _roles = roles;

    /// <summary>Список установленных ролей (пустой на клиентской ОС).</summary>
    [HttpGet]
    [Authorize(Policy = "scope:" + Scopes.SystemRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ServerRoleInfo>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<ServerRoleInfo>> Get() => Ok(_roles.GetInstalledRoles());
}
```

In `DependencyInjection.cs`, add:

```csharp
using WinAdmin.Infrastructure.ServerRoles;
```

and registration next to other scoped services:

```csharp
        services.AddScoped<IServerRolesService, ServerRolesService>();
```

- [ ] **Step 4: Document API**

In `docs/03-api-reference.md`, after the System section, add:

```markdown
## Роли сервера

### `GET /server-roles` — scope `system.read`
Установленные роли Windows Server (`Get-WindowsFeature`, только `FeatureType=Role` и `InstallState=Installed`).
На клиентской ОС возвращает `[]`.

```json
[
  { "displayName": "Web Server (IIS)", "description": "..." },
  { "displayName": "DNS Server", "description": "..." }
]
```
```

In `src/frontend/src/pages/ApiDocs.tsx`, add to the endpoints array (near system entries):

```typescript
  { method: 'GET', path: '/api/v1/server-roles', scope: 'system.read', desc: 'Установленные роли Windows Server' },
```

- [ ] **Step 5: Build backend**

Run: `dotnet build src/backend/WinAdmin.Api/WinAdmin.Api.csproj -v q`

Expected: build succeeded.

Manual smoke (if on Windows Server with API running):

```powershell
# with a valid API key that has system.read
Invoke-RestMethod -Headers @{ 'X-API-Key' = 'sp_...' } http://localhost:5xxx/api/v1/server-roles
```

On Windows 10/11 expect `[]`.

- [ ] **Step 6: Commit**

```bash
git add src/backend/WinAdmin.Core/Abstractions/IServerRolesService.cs \
  src/backend/WinAdmin.Infrastructure/ServerRoles/ServerRolesService.cs \
  src/backend/WinAdmin.Api/Controllers/ServerRolesController.cs \
  src/backend/WinAdmin.Infrastructure/DependencyInjection.cs \
  docs/03-api-reference.md \
  src/frontend/src/pages/ApiDocs.tsx
git commit -m "feat: add GET /api/v1/server-roles for installed roles"
```

---

### Task 4: Frontend menu, route, and page

**Files:**
- Create: `src/frontend/src/pages/ServerRoles.tsx`
- Modify: `src/frontend/src/api/client.ts`
- Modify: `src/frontend/src/api/types.ts` (add `ServerRoleInfo`)
- Modify: `src/frontend/src/App.tsx`
- Modify: `src/frontend/src/components/AppLayout.tsx`

**Interfaces:**
- Consumes: `SystemInfo.isWindowsServer`, `GET /server-roles` → `ServerRoleInfo[]`.
- Produces: menu item `/server-roles` (Server only), page with name + description grid.

- [ ] **Step 1: Types + API client**

In `types.ts`, add:

```typescript
export interface ServerRoleInfo {
  displayName: string
  description: string
}
```

In `client.ts`, after `metrics`:

```typescript
  serverRoles: () => http.get<ServerRoleInfo[]>('/server-roles').then((r) => r.data),
```

Import `ServerRoleInfo` if the file imports types explicitly (match existing style).

- [ ] **Step 2: Create `ServerRoles.tsx`**

Check `src/frontend/src/hooks/useApi.ts` first. If it has no `{ enabled }` option, always call `useApi(api.serverRoles)` (API returns `[]` on client) and show Empty when `!isWindowsServer`.

```tsx
import { useMemo, useState } from 'react'
import { AgGridReact } from 'ag-grid-react'
import type { ColDef } from 'ag-grid-community'
import { Empty, Input } from 'antd'
import { api } from '../api/client'
import { useApi } from '../hooks/useApi'
import type { ServerRoleInfo } from '../api/types'
import PageHeader from '../components/PageHeader'
import { defaultColDef, gridTheme } from '../components/grid'

export default function ServerRoles({ isWindowsServer }: { isWindowsServer: boolean }) {
  const { data, loading, refresh } = useApi(api.serverRoles)
  const [quickFilter, setQuickFilter] = useState('')

  const columns = useMemo<ColDef<ServerRoleInfo>[]>(() => [
    { field: 'displayName', headerName: 'Имя', flex: 1.2, filter: 'agTextColumnFilter' },
    { field: 'description', headerName: 'Описание', flex: 2, filter: 'agTextColumnFilter' },
  ], [])

  if (!isWindowsServer) {
    return (
      <>
        <PageHeader title="Роли сервера" />
        <Empty description="Доступно только на Windows Server" />
      </>
    )
  }

  return (
    <>
      <PageHeader
        title="Роли сервера"
        subtitle={data ? `${data.length} ролей` : undefined}
        onRefresh={refresh}
        loading={loading}
        extra={
          <Input.Search
            allowClear
            placeholder="Поиск роли"
            style={{ width: 240 }}
            onChange={(e) => setQuickFilter(e.target.value)}
          />
        }
      />
      {!loading && data?.length === 0 ? (
        <Empty description="Установленные роли не найдены" />
      ) : (
        <div style={{ height: 'calc(100vh - 200px)' }}>
          <AgGridReact<ServerRoleInfo>
            theme={gridTheme}
            rowData={data ?? []}
            columnDefs={columns}
            defaultColDef={defaultColDef}
            quickFilterText={quickFilter}
            animateRows
            loading={loading && !data}
          />
        </div>
      )}
    </>
  )
}
```

- [ ] **Step 3: Wire `App.tsx`**

Replace hostname-only state with system flags:

```tsx
  const [machine, setMachine] = useState<string>()
  const [isWindowsServer, setIsWindowsServer] = useState(false)

  useEffect(() => {
    if (!authed) return
    api.system().then((s) => {
      setMachine(s.hostname)
      setIsWindowsServer(Boolean(s.isWindowsServer))
    }).catch(() => undefined)
  }, [authed])

  const handleLogout = () => {
    setAuthed(false)
    setMachine(undefined)
    setIsWindowsServer(false)
  }
```

Pass props and add route:

```tsx
        <Route element={<AppLayout machine={machine} isWindowsServer={isWindowsServer} onLogout={handleLogout} />}>
          {/* existing routes */}
          <Route path="/server-roles" element={<ServerRoles isWindowsServer={isWindowsServer} />} />
```

Import `ServerRoles` at the top.

- [ ] **Step 4: Conditional menu in `AppLayout.tsx`**

Update props:

```tsx
export default function AppLayout({
  machine,
  isWindowsServer = false,
}: {
  machine?: string
  isWindowsServer?: boolean
  onLogout: () => void
}) {
```

Import `CloudServerOutlined` from `@ant-design/icons`.

Insert menu item after Services:

```tsx
    { key: '/services', icon: <ApiOutlined />, label: 'Службы' },
    ...(isWindowsServer
      ? [{ key: '/server-roles', icon: <CloudServerOutlined />, label: 'Роли сервера' }]
      : []),
    { key: '/processes', icon: <AppstoreOutlined />, label: 'Процессы' },
```

- [ ] **Step 5: Manual UI check**

- On Windows 10/11: sidebar has no «Роли сервера»; open `/server-roles` → Empty «Доступно только на Windows Server».
- On Windows Server: menu item visible; page lists installed roles matching Server Manager (Roles only); search filters by name/description; Refresh reloads.

- [ ] **Step 6: Commit**

```bash
git add src/frontend/src/pages/ServerRoles.tsx \
  src/frontend/src/api/client.ts \
  src/frontend/src/api/types.ts \
  src/frontend/src/App.tsx \
  src/frontend/src/components/AppLayout.tsx
git commit -m "feat: show Server Roles page on Windows Server"
```

---

## Spec coverage checklist

| Spec requirement | Task |
|---|---|
| `IsWindowsServer` from ProductType 2/3 | Task 1 |
| Menu «Роли сервера» only on Server | Task 4 |
| Route `/server-roles` + Empty on client | Task 4 |
| `GET /api/v1/server-roles` + `system.read` | Task 3 |
| Installed Roles only (name + description) | Tasks 2–3 |
| Non-Server → `[]` | Task 3 |
| No install/uninstall | All tasks (YAGNI) |
| ApiDocs + api-reference | Tasks 1, 3 |

## Self-review notes

- No placeholders; `useApi` always fetches (API returns `[]` on client).
- Types: `ServerRoleInfo.DisplayName` / `Description` consistent across Core, parser, API JSON camelCase, frontend.
- Route override `api/v1/server-roles` matches kebab-case used by `excluded-users`.
