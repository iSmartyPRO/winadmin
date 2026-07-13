using System.Diagnostics.Eventing.Reader;
using System.Runtime.Versioning;
using System.Security.Principal;
using Microsoft.Extensions.Logging;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;

namespace WinAdmin.Infrastructure.EventLogs;

/// <summary>Reads Windows event logs through the Event Log API with OS-side filtering.</summary>
[SupportedOSPlatform("windows")]
public sealed class EventLogService : IEventLogService
{
    private const int ScanCap = 100_000;
    private readonly ILogger<EventLogService> _logger;

    public EventLogService(ILogger<EventLogService> logger) => _logger = logger;

    public IReadOnlyList<string> GetLogNames()
    {
        try
        {
            using var session = new EventLogSession();
            return session.GetLogNames().OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list event logs");
            return Array.Empty<string>();
        }
    }

    public EventLogQueryResult Query(EventLogQueryRequest request)
    {
        var xpath = EventLogQueryHelpers.BuildXPathFilter(request);
        var entries = new List<EventLogEntryDto>();
        var scanned = 0;
        var truncated = false;

        var excludedUsers = request.ExcludeUserNames is { Count: > 0 }
            ? new HashSet<string>(request.ExcludeUserNames, StringComparer.OrdinalIgnoreCase)
            : null;

        try
        {
            var query = new EventLogQuery(request.LogName, PathType.LogName, xpath) { ReverseDirection = true };
            using var reader = new EventLogReader(query);

            EventRecord? record;
            while ((record = reader.ReadEvent()) != null)
            {
                using (record)
                {
                    scanned++;
                    if (scanned > ScanCap)
                    {
                        truncated = true;
                        break;
                    }

                    string? message;
                    try { message = record.FormatDescription(); }
                    catch (EventLogException) { message = null; }

                    if (!EventLogQueryHelpers.MatchesSubstring(message, request.Keyword))
                        continue;

                    string? xml;
                    try { xml = record.ToXml(); }
                    catch (EventLogException) { xml = null; }

                    if (xml != null && request.ExcludeLogonTypes is { Count: > 0 })
                    {
                        var logonType = EventLogQueryHelpers.ExtractLogonType(xml);
                        if (logonType is int lt && request.ExcludeLogonTypes.Contains(lt))
                            continue;
                    }

                    var (extractedName, sid) = xml != null
                        ? EventLogQueryHelpers.ExtractUserInfo(xml)
                        : ((string?)null, (string?)null);
                    var user = extractedName ?? TryTranslateSid(record.UserId);

                    if (request.ExcludeSystemAccounts && EventLogQueryHelpers.IsSystemAccount(sid, user))
                        continue;

                    if (excludedUsers != null && EventLogQueryHelpers.IsExcludedUser(user, excludedUsers))
                        continue;

                    entries.Add(new EventLogEntryDto
                    {
                        Id = record.RecordId ?? 0,
                        TimeCreated = record.TimeCreated ?? DateTime.MinValue,
                        LogName = request.LogName,
                        ProviderName = record.ProviderName,
                        EventId = record.Id,
                        Level = record.Level?.ToString(),
                        LevelDisplayName = SafeLevelDisplayName(record),
                        User = user,
                        Message = message,
                        MachineName = record.MachineName,
                        IpAddress = xml != null ? EventLogQueryHelpers.ExtractIpAddress(xml) : null,
                    });

                    if (entries.Count >= request.MaxRecords)
                    {
                        truncated = true;
                        break;
                    }
                }
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Access denied to log {LogName}", request.LogName);
            throw new EventLogAccessDeniedException(
                $"Access denied to log \"{request.LogName}\"; administrator rights are required.");
        }
        catch (EventLogNotFoundException ex)
        {
            _logger.LogWarning(ex, "Log {LogName} was not found", request.LogName);
            throw new EventLogMissingException($"Log \"{request.LogName}\" was not found on this machine.");
        }

        return new EventLogQueryResult { Entries = entries, Truncated = truncated, ScannedCount = scanned };
    }

    private static string? TryTranslateSid(SecurityIdentifier? sid)
    {
        if (sid == null) return null;
        try { return sid.Translate(typeof(NTAccount)).ToString(); }
        catch (IdentityNotMappedException) { return sid.Value; }
    }

    private static string? SafeLevelDisplayName(EventRecord record)
    {
        try { return record.LevelDisplayName; }
        catch (EventLogNotFoundException) { return record.Level?.ToString(); }
    }
}
