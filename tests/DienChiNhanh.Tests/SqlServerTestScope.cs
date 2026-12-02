using DienChiNhanh.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Tests;

internal sealed class SqlServerTestScope : IAsyncDisposable
{
    public string DatabaseName { get; }
    public IDbContextFactory<AppDbContext> ContextFactory { get; }

    private SqlServerTestScope(string databaseName, IDbContextFactory<AppDbContext> contextFactory)
    {
        DatabaseName = databaseName;
        ContextFactory = contextFactory;
    }

    public static async Task<SqlServerTestScope> CreateInitializedAsync()
    {
        var server = Environment.GetEnvironmentVariable("DIENCHINHANH_TEST_SERVER");
        var dbName = $"DienChiNhanh_Test_{Guid.NewGuid():N}";
        var settings = new DatabaseConnectionSettings(
            Server: string.IsNullOrWhiteSpace(server) ? "." : server,
            Database: dbName,
            UseWindowsAuth: true,
            TrustServerCertificate: true);

        var factory = new DynamicAppDbContextFactory(settings);
        await DatabaseInitializer.InitializeAsync(factory);
        return new SqlServerTestScope(dbName, factory);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await using var db = await ContextFactory.CreateDbContextAsync();
            await db.Database.EnsureDeletedAsync();
        }
        finally
        {
            SqlConnection.ClearAllPools();
        }
    }
}
