using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Data;

/// <summary>
/// Factory giữ cấu hình kết nối SQL Server hiện hành và cho phép cập nhật động trong phiên chạy.
/// </summary>
public sealed class DynamicAppDbContextFactory : IDbContextFactory<AppDbContext>
{
    private readonly object _sync = new();
    private DatabaseConnectionSettings _currentSettings;
    private DbContextOptions<AppDbContext> _options;

    public DynamicAppDbContextFactory(DatabaseConnectionSettings initialSettings)
    {
        _currentSettings = initialSettings;
        _options = BuildOptions(initialSettings);
    }

    public DatabaseConnectionSettings CurrentSettings
    {
        get
        {
            lock (_sync)
            {
                return _currentSettings;
            }
        }
    }

    public void UpdateSettings(DatabaseConnectionSettings settings)
    {
        var nextOptions = BuildOptions(settings);
        lock (_sync)
        {
            _currentSettings = settings;
            _options = nextOptions;
        }
    }

    public AppDbContext CreateDbContext()
    {
        DbContextOptions<AppDbContext> options;
        lock (_sync)
        {
            options = _options;
        }

        return new AppDbContext(options);
    }

    private static DbContextOptions<AppDbContext> BuildOptions(DatabaseConnectionSettings settings) =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(DatabaseConfig.BuildConnectionString(settings))
            .Options;
}
