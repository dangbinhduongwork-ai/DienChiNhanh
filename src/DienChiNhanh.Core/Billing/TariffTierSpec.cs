namespace DienChiNhanh.Core.Billing;

/// <summary>
/// Đặc tả một bậc giá điện dùng cho hàm tính thuần.
/// </summary>
public sealed record TariffTierSpec(
    int TierOrder,
    int? UpperBoundKwh,
    long UnitPriceVnd);
