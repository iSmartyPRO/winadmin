using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WinAdmin.Infrastructure.Storage;

/// <summary>
/// Used only by EF tools (dotnet ef) to create the context
/// during development without running the API startup logic.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<WinAdminDbContext>
{
    public WinAdminDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<WinAdminDbContext>()
            .UseSqlite("Data Source=WinAdmin-design.db")
            .Options;
        return new WinAdminDbContext(options);
    }
}
