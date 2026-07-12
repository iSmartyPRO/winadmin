using System.Xml.Linq;
using WinAdmin.Core.Models;

namespace WinAdmin.Infrastructure.EventLogs;

/// <summary>
/// Builds XPath filters and parses event log XML records without depending on
/// the real Event Log API, so unit tests can cover it fully.
/// </summary>
public static class EventLogQueryHelpers
{
    private static readonly XNamespace EventNs = "http://schemas.microsoft.com/win/2004/08/events/event";

    private static readonly string[] UserXPathFields = ["TargetUserName", "SubjectUserName", "AccountName"];

    public static string BuildXPathFilter(EventLogQueryRequest request)
    {
        var conditions = new List<string>
        {
            $"TimeCreated[@SystemTime>='{FormatXPathTime(request.StartTime)}' and @SystemTime<='{FormatXPathTime(request.EndTime)}']",
        };

        if (request.EventIds is { Count: > 0 })
        {
            var ids = string.Join(" or ", request.EventIds.Select(id => $"EventID={id}"));
            conditions.Add($"({ids})");
        }

        if (request.Levels is { Count: > 0 })
        {
            var levels = string.Join(" or ", request.Levels.Select(l => $"Level={LevelToNumber(l)}"));
            conditions.Add($"({levels})");
        }

        var systemPart = $"System[{string.Join(" and ", conditions)}]";
        var user = NormalizeUser(request.User);
        if (user is null)
            return $"*[{systemPart}]";

        var escaped = EscapeXPathLiteral(user);
        var userMatch = string.Join(" or ", UserXPathFields.Select(f => $"Data[@Name='{f}']={escaped}"));
        return $"*[{systemPart} and EventData[{userMatch}]]";
    }

    /// <summary>Trim; empty string -> null (no user filter is applied).</summary>
    private static string? NormalizeUser(string? user)
    {
        var trimmed = user?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Escapes an XPath literal: XML entities and quote selection.</summary>
    private static string EscapeXPathLiteral(string value)
    {
        var escaped = value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);

        if (escaped.Contains('\''))
            return $"\"{escaped.Replace("\"", "&quot;", StringComparison.Ordinal)}\"";

        return $"'{escaped}'";
    }

    public static string FormatXPathTime(DateTime dt) =>
        dt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ");

    public static int LevelToNumber(string level) => level switch
    {
        "Critical" => 1,
        "Error" => 2,
        "Warning" => 3,
        "Information" => 4,
        _ => throw new ArgumentException($"Unknown level: {level}", nameof(level)),
    };

    private static readonly (string NameField, string? SidField)[] UserFieldPriority =
    {
        ("TargetUserName", "TargetUserSid"),
        ("SubjectUserName", "SubjectUserSid"),
        ("AccountName", null),
    };

    private const string SidSystem = "S-1-5-18";
    private const string SidLocalService = "S-1-5-19";
    private const string SidNetworkService = "S-1-5-20";

    /// <summary>
    /// Extracts an account (name, SID) from EventData by scanning field pairs:
    /// TargetUserName/TargetUserSid -> SubjectUserName/SubjectUserSid -> AccountName (without SID).
    /// Stops at the first non-empty name that is not "-"; SID is taken from the paired field
    /// for the same record when that priority declares one.
    /// </summary>
    public static (string? Name, string? Sid) ExtractUserInfo(string recordXml)
    {
        XDocument doc;
        try
        {
            doc = XDocument.Parse(recordXml);
        }
        catch (System.Xml.XmlException)
        {
            return (null, null);
        }

        var dataElements = doc.Descendants(EventNs + "Data").ToList();

        string? FieldValue(string fieldName) =>
            dataElements.FirstOrDefault(d => (string?)d.Attribute("Name") == fieldName)?.Value;

        foreach (var (nameField, sidField) in UserFieldPriority)
        {
            var name = FieldValue(nameField);
            if (string.IsNullOrWhiteSpace(name) || name == "-") continue;
            var sid = sidField != null ? FieldValue(sidField) : null;
            return (name, string.IsNullOrWhiteSpace(sid) ? null : sid);
        }

        return (null, null);
    }

    /// <summary>
    /// Extracts the logon type (LogonType) from EventData. Returns null when the field is missing
    /// (events without logon, such as 4672 or account changes) or is not numeric.
    /// </summary>
    public static int? ExtractLogonType(string recordXml)
    {
        XDocument doc;
        try
        {
            doc = XDocument.Parse(recordXml);
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }

        var value = doc.Descendants(EventNs + "Data")
            .FirstOrDefault(d => (string?)d.Attribute("Name") == "LogonType")?.Value;

        return int.TryParse(value, out var logonType) ? logonType : null;
    }

    /// <summary>
    /// Extracts the logon source IP address from EventData (IpAddress field). Returns null
    /// when the field is missing, empty, or "-" (local logon without a network source).
    /// </summary>
    public static string? ExtractIpAddress(string recordXml)
    {
        XDocument doc;
        try
        {
            doc = XDocument.Parse(recordXml);
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }

        var value = doc.Descendants(EventNs + "Data")
            .FirstOrDefault(d => (string?)d.Attribute("Name") == "IpAddress")?.Value;

        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed == "-" ? null : trimmed;
    }

    /// <summary>
    /// Detects built-in system accounts by SID (language-independent): SYSTEM/LOCAL SERVICE/NETWORK SERVICE,
    /// or by the "$" suffix in the name (machine account, a NetBIOS naming convention that is also
    /// language-independent). If SID is unavailable and the name does not end with "$", the record is
    /// not treated as system; localized names are intentionally not guessed.
    /// </summary>
    public static bool IsSystemAccount(string? sid, string? name)
    {
        if (sid is SidSystem or SidLocalService or SidNetworkService) return true;
        return name is not null && name.EndsWith('$');
    }

    /// <summary>
    /// Checks whether the event account is in the blocklist (case-insensitive).
    /// Compares both the full extracted name (for example "DOMAIN\svc" or "svc") and the part
    /// after the last "\", so a configured name matches the domain-qualified variant too.
    /// Expects <paramref name="excluded"/> to be created with
    /// StringComparer.OrdinalIgnoreCase.
    /// </summary>
    public static bool IsExcludedUser(string? user, IReadOnlySet<string> excluded)
    {
        if (string.IsNullOrEmpty(user) || excluded.Count == 0) return false;
        if (excluded.Contains(user)) return true;

        var slash = user.LastIndexOf('\\');
        return slash >= 0 && slash < user.Length - 1 && excluded.Contains(user[(slash + 1)..]);
    }

    public static bool MatchesSubstring(string? haystack, string? needle) =>
        string.IsNullOrEmpty(needle) || (haystack?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false);

    public static IReadOnlyList<int>? ParseIntList(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return null;
        var result = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => int.TryParse(s, out _))
            .Select(int.Parse)
            .ToList();
        return result.Count > 0 ? result : null;
    }

    public static IReadOnlyList<string>? ParseStringList(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return null;
        var result = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        return result.Count > 0 ? result : null;
    }
}
