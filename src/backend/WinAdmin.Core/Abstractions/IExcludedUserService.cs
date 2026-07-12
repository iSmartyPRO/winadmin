using WinAdmin.Core.Models;

namespace WinAdmin.Core.Abstractions;

/// <summary>
/// Manages the global account blocklist for accounts that should not
/// appear in event logs (administrator setting).
/// </summary>
public interface IExcludedUserService
{
    Task<IReadOnlyList<ExcludedUserDto>> ListAsync(CancellationToken ct = default);

    /// <summary>Names only, for applying the filter when querying logs.</summary>
    Task<IReadOnlyList<string>> ListNamesAsync(CancellationToken ct = default);

    Task<ExcludedUserDto> AddAsync(string userName, CancellationToken ct = default);

    Task<bool> RemoveAsync(string id, CancellationToken ct = default);
}
