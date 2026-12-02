using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DienChiNhanh.Data;

/// <summary>
/// Factory phục vụ công cụ dotnet-ef khi tạo và cập nhật EF Migrations trên SQL Server.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var settings = DatabaseConfig.LoadSettings();
        optionsBuilder.UseSqlServer(DatabaseConfig.BuildConnectionString(settings));
        return new AppDbContext(optionsBuilder.Options);
    }
}
