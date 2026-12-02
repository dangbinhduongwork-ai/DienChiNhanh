using DienChiNhanh.Core.Billing;
using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Data;

/// <summary>
/// Hỗ trợ mã hóa, giải mã và kiểm tra xung đột đồng thời (Optimistic Concurrency) bằng RowVersion.
/// </summary>
internal static class RowVersionHelper
{
    public static string? Encode(byte[]? rowVersion) =>
        rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : null;

    public static byte[]? Decode(string? encoded, string fieldName = "RowVersion")
    {
        if (string.IsNullOrWhiteSpace(encoded))
        {
            return null;
        }

        try
        {
            var bytes = Convert.FromBase64String(encoded.Trim());
            if (bytes.Length == 0)
            {
                throw new DomainValidationException("Mã phiên bản dữ liệu (RowVersion) không hợp lệ.", fieldName);
            }

            return bytes;
        }
        catch (FormatException)
        {
            throw new DomainValidationException("Mã phiên bản dữ liệu (RowVersion) không hợp lệ.", fieldName);
        }
    }

    public static void ApplyExpectedRowVersion<TEntity>(
        AppDbContext db,
        TEntity entity,
        byte[] currentRowVersion,
        string? expectedRowVersion,
        string conflictMessage,
        string fieldName = "RowVersion")
        where TEntity : class
    {
        var expectedBytes = Decode(expectedRowVersion, fieldName);
        if (expectedBytes is null)
        {
            return;
        }

        if (currentRowVersion.Length > 0 && !currentRowVersion.AsSpan().SequenceEqual(expectedBytes))
        {
            throw new DomainValidationException(conflictMessage, fieldName);
        }

        db.Entry(entity).Property("RowVersion").OriginalValue = expectedBytes;
    }

    public static async Task SaveChangesWithConcurrencyAsync(
        AppDbContext db,
        string conflictMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainValidationException(conflictMessage, "RowVersion");
        }
    }
}
