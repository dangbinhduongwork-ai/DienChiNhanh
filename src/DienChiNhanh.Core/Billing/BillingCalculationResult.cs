namespace DienChiNhanh.Core.Billing;

/// <summary>
/// Kết quả tính tiền điện bậc thang đầy đủ dùng chung cho xem trước và phát hành.
/// </summary>
public sealed record BillingCalculationResult(
    int ConsumptionKwh,
    IReadOnlyList<InvoiceLineCalculation> Lines,
    long SubtotalVnd,
    int VatBasisPoints,
    long VatAmountVnd,
    long TotalVnd);
