# Keys, Scopes, and Audit

## Authentication

All endpoints except `GET /health` require this header:

```
X-API-Key: sp_<secret>
```

The UI stores the key in `localStorage` and sends it in the same header. The `sp_key`
cookie is also supported. Keys are verified by **SHA-256 hash**; the raw secret is not
stored in the database and is shown only once during creation.

## Scopes (Permissions)

Each key is assigned a set of scopes. An endpoint requires a specific scope; a key
with the `admin` scope passes every scope check.

| Scope | Access |
|-------|--------|
| `system.read` | System information and metrics |
| `disks.read` | Disks and volumes |
| `services.read` | Service list |
| `services.manage` | Service management |
| `processes.read` | Process list |
| `processes.manage` | Process termination |
| `printers.read` | Printer list |
| `printers.manage` | Printer management |
| `power.manage` | Reboot and shutdown |
| `admin` | Key management, audit, and implicitly everything else |

**Principle of least privilege:** give external systems only the scopes they need.
For example, a monitoring system usually needs `system.read` and `disks.read`; an
orchestration system that restarts a service needs `services.manage`.

## Key Management

- UI: **API Keys** page (`/cp/apikeys`) for creation (scope and expiration selection),
  one-time secret display, and revocation.
- API: `GET/POST/DELETE /api/v1/apikeys` (scope `admin`).
- A revoked or expired key stops working immediately (`401`).

## Audit

Every management action and every key operation is written to the audit log:
who (key name), what (action), target object, result, details, source IP, and time.

- UI: **Audit** page (`/cp/audit`).
- API: `GET /api/v1/audit` (scope `admin`).

## Network Controls

- **Rate limiting:** 120 requests per minute per key/IP (fixed window) returns `429`.
- **HTTPS redirect** is enabled outside Development.
- **CORS** is closed by default; allowed origins are set in configuration:

  ```json
  { "WinAdmin": { "CorsOrigins": [ "https://portal.example.com" ] } }
  ```

## Hardening Recommendations

1. Restrict access to the application port with a firewall so only trusted systems can reach it.
2. Use HTTPS with a valid certificate.
3. Store the database (`WinAdmin.db`) outside the application directory and grant access
   only to the service account.
4. Delete `bootstrap-key.txt` after initial setup.
5. Set expiration dates (`expiresAt`) for integration keys and rotate them.
6. In production, restrict access to `/swagger` with a reverse proxy or IIS rules if needed.
