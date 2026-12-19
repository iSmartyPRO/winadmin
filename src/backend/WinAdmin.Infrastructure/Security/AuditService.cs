using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Infrastructure.Storage;

namespace WinAdmin.Infrastructure.Security;

/// <summary>Writes audit to SQLite and mirrors to the Windows Application event log.</summary>
public sealed class AuditService : IAuditService
{
    public const string EventSource = "WinAdmin";
    private readonly WinAdminDbContext _db;
    private readonly ILogger<AuditService> _logger;

    public AuditService(WinAdminDbContext db, ILogger<AuditService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task WriteAsync(AuditEntryDto entry, CancellationToken ct = default)
    {
        var timestamp = entry.Timestamp == default ? DateTimeOffset.UtcNow : entry.Timestamp;
        _db.AuditEntries.Add(new AuditEntryEntity
        {
            Timestamp = timestamp,
            Actor = entry.Actor,
            Action = entry.Action,
            Target = entry.Target,
            Success = entry.Success,
            Details = entry.Details,
            SourceIp = entry.SourceIp,
        });
        await _db.SaveChangesAsync(ct);
        MirrorToWindowsEventLog(entry, timestamp);
    }

    public async Task<IReadOnlyList<AuditEntryDto>> QueryAsync(int limit = 200, string? actor = null, CancellationToken ct = default)
    {
        IQueryable<AuditEntryEntity> q = _db.AuditEntries.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(actor))
            q = q.Where(e => e.Actor == actor);

        var rows = await q.OrderByDescending(e => e.Timestamp)
            .Take(Math.Clamp(limit, 1, 2000))
            .ToListAsync(ct);

        return rows.Select(e => new AuditEntryDto
        {
            Id = e.Id,
            Timestamp = e.Timestamp,
            Actor = e.Actor,
            Action = e.Action,
            Target = e.Target,
            Success = e.Success,
            Details = e.Details,
            SourceIp = e.SourceIp,
        }).ToList();
    }

    private void MirrorToWindowsEventLog(AuditEntryDto entry, DateTimeOffset timestamp)
    {
        try
        {
            if (!OperatingSystem.IsWindows())
                return;

            EnsureEventSource();
            var message =
                $"[{timestamp:u}] actor={entry.Actor} action={entry.Action} target={entry.Target} " +
                $"success={entry.Success} ip={entry.SourceIp} details={entry.Details}";
            var type = entry.Success ? EventLogEntryType.Information : EventLogEntryType.Warning;
            EventLog.WriteEntry(EventSource, message, type, eventID: entry.Success ? 1000 : 1001);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to mirror audit entry to Windows Event Log");
        }
    }

    private static void EnsureEventSource()
    {
        try
        {
            if (!EventLog.SourceExists(EventSource))
                EventLog.CreateEventSource(EventSource, "Application");
        }
        catch
        {
            // Creating a source often requires elevation; WriteEntry may still work if source exists.
        }
    }
}
