namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Một bậc trong phiên bản biểu giá điện. Bậc cuối có UpperBoundKwh = null.
/// </summary>
public sealed class TariffTier
{
    public int Id { get; set; }
    public int TariffVersionId { get; set; }
    public int TierOrder { get; set; }
    public int? UpperBoundKwh { get; set; }
    public long UnitPriceVnd { get; set; }

    public TariffVersion TariffVersion { get; set; } = null!;
}
