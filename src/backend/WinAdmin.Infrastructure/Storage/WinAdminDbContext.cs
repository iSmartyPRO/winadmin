using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WinAdmin.Infrastructure.Storage;

/// <summary>Local database (SQLite): API keys and audit log.</summary>
public sealed class WinAdminDbContext : DbContext
{
    public WinAdminDbContext(DbContextOptions<WinAdminDbContext> options) : base(options) { }

    public DbSet<ApiKeyEntity> ApiKeys => Set<ApiKeyEntity>();
    public DbSet<AuditEntryEntity> AuditEntries => Set<AuditEntryEntity>();
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<RefreshTokenEntity> RefreshTokens => Set<RefreshTokenEntity>();
    public DbSet<ExcludedUserEntity> ExcludedUsers => Set<ExcludedUserEntity>();

    // SQLite cannot ORDER BY DateTimeOffset; store UTC ticks (long),
    // which are sortable and preserve the instant.
    private static readonly ValueConverter<DateTimeOffset, long> DtoConverter = new(
        v => v.UtcTicks,
        v => new DateTimeOffset(v, TimeSpan.Zero));

    private static readonly ValueConverter<DateTimeOffset?, long?> NullableDtoConverter = new(
        v => v.HasValue ? v.Value.UtcTicks : null,
        v => v.HasValue ? new DateTimeOffset(v.Value, TimeSpan.Zero) : null);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApiKeyEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.KeyHash).IsRequired();
            e.HasIndex(x => x.KeyHash).IsUnique();
            e.Property(x => x.Scopes).IsRequired();
            e.Property(x => x.CreatedAt).HasConversion(DtoConverter);
            e.Property(x => x.ExpiresAt).HasConversion(NullableDtoConverter);
            e.Property(x => x.LastUsedAt).HasConversion(NullableDtoConverter);
        });

        modelBuilder.Entity<AuditEntryEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Actor).IsRequired();
            e.Property(x => x.Action).IsRequired();
            e.Property(x => x.Timestamp).HasConversion(DtoConverter);
            e.HasIndex(x => x.Timestamp);
        });

        modelBuilder.Entity<UserEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Login).IsRequired().HasMaxLength(100);
            e.HasIndex(x => x.Login).IsUnique();
            e.Property(x => x.PasswordHash).IsRequired();
            e.Property(x => x.Scopes).IsRequired();
            e.Property(x => x.CreatedAt).HasConversion(DtoConverter);
            e.Property(x => x.LockoutEnd).HasConversion(NullableDtoConverter);
        });

        modelBuilder.Entity<RefreshTokenEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).IsRequired();
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.Property(x => x.ExpiresAt).HasConversion(DtoConverter);
            e.Property(x => x.RevokedAt).HasConversion(NullableDtoConverter);
            e.Property(x => x.CreatedAt).HasConversion(DtoConverter);
            e.HasOne(x => x.User).WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ExcludedUserEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.UserName).IsRequired().HasMaxLength(256);
            e.HasIndex(x => x.UserName).IsUnique();
            e.Property(x => x.CreatedAt).HasConversion(DtoConverter);
        });
    }
}

/// <summary>API key. Only the secret hash is stored.</summary>
public sealed class ApiKeyEntity
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string KeyHash { get; set; } = "";

    /// <summary>Last 4 characters of the raw key, for identification.</summary>
    public string? Hint { get; set; }

    /// <summary>Comma-separated scopes.</summary>
    public string Scopes { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public bool IsRevoked { get; set; }

    /// <summary>Comma-separated CIDR or IP allowlist; null/empty = any client.</summary>
    public string? AllowedCidrs { get; set; }
}

/// <summary>Audit record for management actions.</summary>
public sealed class AuditEntryEntity
{
    public long Id { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public string? Target { get; set; }
    public bool Success { get; set; }
    public string? Details { get; set; }
    public string? SourceIp { get; set; }
}

public sealed class UserEntity
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Scopes { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsActive { get; set; } = true;

    /// <summary>Base32 TOTP secret; null when MFA is disabled.</summary>
    public string? TotpSecret { get; set; }
    public bool TotpEnabled { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }

    public ICollection<RefreshTokenEntity> RefreshTokens { get; set; } = [];
}

public sealed class RefreshTokenEntity
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserId { get; set; } = "";
    public UserEntity User { get; set; } = null!;
    public string TokenHash { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Account hidden from event logs (global settings blocklist).</summary>
public sealed class ExcludedUserEntity
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
