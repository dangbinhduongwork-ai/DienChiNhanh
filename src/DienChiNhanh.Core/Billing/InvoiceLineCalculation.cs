namespace DienChiNhanh.Core.Billing;

/// <summary>
/// Kết quả tính tiền của một bậc giá (chỉ gồm các bậc có sản lượng > 0).
/// </summary>
public sealed record InvoiceLineCalculation(
    int TierOrder,
    string TierDescription,
    int FromKwh,
    int? ToKwh,
    int Kwh,
    long UnitPriceVnd,
    long LineAmountVnd);
