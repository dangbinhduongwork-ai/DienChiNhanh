namespace DienChiNhanh.Core.Billing;

/// <summary>
/// Đặc tả phiên bản biểu giá điện dùng cho hàm tính thuần.
/// </summary>
public sealed record TariffSpec(
    int VatBasisPoints,
    IReadOnlyList<TariffTierSpec> Tiers);
