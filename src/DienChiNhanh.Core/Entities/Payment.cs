namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Bản ghi thu đủ tiền cho một hóa đơn (tối đa một lần thu).
/// </summary>
public sealed class Payment
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public long AmountVnd { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public DateTime PaidAt { get; set; }
    public string Note { get; set; } = string.Empty;

    public Invoice Invoice { get; set; } = null!;
}
