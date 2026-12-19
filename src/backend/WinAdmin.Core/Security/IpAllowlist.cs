using System.Net;
using System.Net.Sockets;

namespace WinAdmin.Core.Security;

/// <summary>Optional CIDR / exact IP allowlist for API keys (empty = any IP).</summary>
public static class IpAllowlist
{
    public static bool IsAllowed(string? allowlistCsv, IPAddress? remoteIp)
    {
        if (string.IsNullOrWhiteSpace(allowlistCsv))
            return true;
        if (remoteIp is null)
            return false;

        var candidate = remoteIp.IsIPv4MappedToIPv6 ? remoteIp.MapToIPv4() : remoteIp;
        foreach (var raw in allowlistCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (MatchesEntry(raw, candidate))
                return true;
        }
        return false;
    }

    public static string? Normalize(IEnumerable<string>? entries)
    {
        if (entries is null)
            return null;
        var list = entries
            .Select(e => e.Trim())
            .Where(e => e.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (list.Count == 0)
            return null;
        foreach (var e in list)
        {
            if (!IsValidEntry(e))
                throw new ArgumentException($"Invalid IP allowlist entry: '{e}'");
        }
        return string.Join(',', list);
    }

    private static bool IsValidEntry(string entry)
    {
        if (entry.Contains('/'))
        {
            var parts = entry.Split('/');
            return parts.Length == 2
                && IPAddress.TryParse(parts[0], out _)
                && int.TryParse(parts[1], out var prefix)
                && prefix >= 0
                && prefix <= 128;
        }
        return IPAddress.TryParse(entry, out _);
    }

    private static bool MatchesEntry(string entry, IPAddress remote)
    {
        if (!entry.Contains('/'))
        {
            if (!IPAddress.TryParse(entry, out var exact))
                return false;
            exact = exact.IsIPv4MappedToIPv6 ? exact.MapToIPv4() : exact;
            return exact.Equals(remote);
        }

        var parts = entry.Split('/');
        if (parts.Length != 2
            || !IPAddress.TryParse(parts[0], out var network)
            || !int.TryParse(parts[1], out var prefixLength))
            return false;

        network = network.IsIPv4MappedToIPv6 ? network.MapToIPv4() : network;
        if (network.AddressFamily != remote.AddressFamily)
            return false;

        var networkBytes = network.GetAddressBytes();
        var remoteBytes = remote.GetAddressBytes();
        if (networkBytes.Length != remoteBytes.Length)
            return false;

        int fullBytes = prefixLength / 8;
        int remBits = prefixLength % 8;
        for (int i = 0; i < fullBytes; i++)
        {
            if (networkBytes[i] != remoteBytes[i])
                return false;
        }
        if (remBits == 0)
            return true;
        if (fullBytes >= networkBytes.Length)
            return true;
        int mask = (byte)~(0xFF >> remBits);
        return (networkBytes[fullBytes] & mask) == (remoteBytes[fullBytes] & mask);
    }
}
