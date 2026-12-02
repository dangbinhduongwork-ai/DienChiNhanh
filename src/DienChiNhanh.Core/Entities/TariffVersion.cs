namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Phiên bản biểu giá điện bậc thang áp dụng từ ngày đầu tháng.
/// </summary>
public sealed class TariffVersion
{
    public int Id { get; set; }
    public CustomerType CustomerType { get; set; } = CustomerType.Household;
    public DateOnly EffectiveFrom { get; set; }
    public string SourceLabel { get; set; } = string.Empty;
    public int VatBasisPoints { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<TariffTier> Tiers { get; set; } = new List<TariffTier>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}
