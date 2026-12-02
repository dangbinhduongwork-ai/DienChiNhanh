using DienChiNhanh.Core.Entities;
using DienChiNhanh.Core.Security;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Data;

public sealed record SqlServerTestResult(string ServerVersion, bool DatabaseExists);

/// <summary>
/// Khởi tạo cơ sở dữ liệu Microsoft SQL Server, áp EF migrations và nạp dữ liệu minh họa đúng một lần.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IDbContextFactory<AppDbContext> contextFactory,
        CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
        await SeedDemoDataIfEmptyAsync(db, cancellationToken);
    }

    public static async Task<SqlServerTestResult> TestServerConnectionAsync(
        DatabaseConnectionSettings settings,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Thử kết nối thẳng tới CSDL đích trước để tương thích Azure SQL / Somee (không cần quyền đọc master).
            var targetConnStr = DatabaseConfig.BuildConnectionString(settings, connectToMaster: false);
            var version = await QueryServerVersionAsync(targetConnStr, cancellationToken);
            return new SqlServerTestResult(version, DatabaseExists: true);
        }
        catch (SqlException ex) when (ex.Number == 4060)
        {
            // Mã 4060: CSDL đích chưa tồn tại -> thử kết nối master để kiểm tra máy chủ có sẵn sàng tạo CSDL hay không.
            var masterConnStr = DatabaseConfig.BuildConnectionString(settings, connectToMaster: true);
            var version = await QueryServerVersionAsync(masterConnStr, cancellationToken);
            return new SqlServerTestResult(version, DatabaseExists: false);
        }
    }

    private static async Task<string> QueryServerVersionAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT CAST(@@VERSION AS nvarchar(200))";

        var raw = await cmd.ExecuteScalarAsync(cancellationToken) as string;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "Microsoft SQL Server";
        }

        return raw.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim()
            ?? "Microsoft SQL Server";
    }

    private static async Task SeedDemoDataIfEmptyAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var hasTariff = await db.TariffVersions.AnyAsync(cancellationToken);
        var hasCustomers = await db.Customers.AnyAsync(cancellationToken);

        if (!hasTariff)
        {
            var demoTariff = new TariffVersion
            {
                EffectiveFrom = new DateOnly(2026, 1, 1),
                SourceLabel = "Giá minh họa dùng cho đồ án",
                VatBasisPoints = 1000,
                CreatedAt = DateTime.UtcNow,
                Tiers =
                [
                    new TariffTier { TierOrder = 1, UpperBoundKwh = 50, UnitPriceVnd = 2000 },
                    new TariffTier { TierOrder = 2, UpperBoundKwh = 100, UnitPriceVnd = 2500 },
                    new TariffTier { TierOrder = 3, UpperBoundKwh = null, UnitPriceVnd = 3000 }
                ]
            };

            db.TariffVersions.Add(demoTariff);
        }

        if (!await db.BillingPeriods.AnyAsync(p => p.Year == 2026 && p.Month == 1, cancellationToken))
        {
            db.BillingPeriods.Add(new BillingPeriod
            {
                Year = 2026,
                Month = 1
            });
        }

        if (!hasCustomers)
        {
            var kh001 = new Customer
            {
                Code = "KH001",
                FullName = "Nguyễn Văn An",
                Address = "123 Đường Lê Lợi, Phường Bến Nghé, Quận 1",
                IsActive = true,
                Meters =
                [
                    new Meter
                    {
                        SerialNumber = "CT-2026-0001",
                        StartYear = 2026,
                        StartMonth = 1,
                        InitialIndex = 1250,
                        IsActive = true
                    }
                ]
            };

            var kh002 = new Customer
            {
                Code = "KH002",
                FullName = "Trần Thị Bình",
                Address = "45 Đường Nguyễn Huệ, Phường Bến Nghé, Quận 1",
                IsActive = true,
                Meters =
                [
                    new Meter
                    {
                        SerialNumber = "CT-2026-0002",
                        StartYear = 2026,
                        StartMonth = 1,
                        InitialIndex = 500,
                        IsActive = true
                    }
                ]
            };

            var kh003 = new Customer
            {
                Code = "KH003",
                FullName = "Lê Minh Châu",
                Address = "78 Đường Hai Bà Trưng, Phường Đa Kao, Quận 1",
                IsActive = true,
                Meters =
                [
                    new Meter
                    {
                        SerialNumber = "CT-2026-0003",
                        StartYear = 2026,
                        StartMonth = 1,
                        InitialIndex = 800,
                        IsActive = true
                    }
                ]
            };

            db.Customers.AddRange(kh001, kh002, kh003);
        }

        if (!await db.AppUsers.AnyAsync(cancellationToken))
        {
            db.AppUsers.AddRange(
                new AppUser
                {
                    Username = "admin",
                    FullName = "Quản trị viên",
                    PasswordHash = PasswordHasher.HashPassword("admin123"),
                    Role = UserRole.Admin,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new AppUser
                {
                    Username = "ghidien",
                    FullName = "Nguyễn Văn Ghi",
                    PasswordHash = PasswordHasher.HashPassword("123456"),
                    Role = UserRole.MeterReader,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new AppUser
                {
                    Username = "hoadon",
                    FullName = "Trần Thị Hóa Đơn",
                    PasswordHash = PasswordHasher.HashPassword("123456"),
                    Role = UserRole.BillingClerk,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new AppUser
                {
                    Username = "thungan",
                    FullName = "Lê Minh Thu Ngân",
                    PasswordHash = PasswordHasher.HashPassword("123456"),
                    Role = UserRole.Cashier,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
        }

        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
