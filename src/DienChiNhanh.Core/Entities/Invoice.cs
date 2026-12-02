namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Hóa đơn tiền điện mô phỏng đã chốt snapshot tại thời điểm phát hành.
/// </summary>
public sealed class Invoice
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int MeterReadingId { get; set; }
    public int MeterId { get; set; }
    public int BillingPeriodId { get; set; }
    public int TariffVersionId { get; set; }

    public string CustomerCodeSnapshot { get; set; } = string.Empty;
    public string CustomerNameSnapshot { get; set; } = string.Empty;
    public string CustomerAddressSnapshot { get; set; } = string.Empty;
    public string MeterSerialSnapshot { get; set; } = string.Empty;
    public string TariffSourceSnapshot { get; set; } = string.Empty;
    public CustomerType CustomerTypeSnapshot { get; set; } = CustomerType.Household;

    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }
    public int OldIndex { get; set; }
    public int NewIndex { get; set; }
    public int CarryoverKwh { get; set; }
    public int ConsumptionKwh { get; set; }

    public long SubtotalVnd { get; set; }
    public int VatBasisPoints { get; set; }
    public long VatAmountVnd { get; set; }
    public long TotalVnd { get; set; }
    public DateTime IssuedAt { get; set; }

    public MeterReading MeterReading { get; set; } = null!;
    public Meter Meter { get; set; } = null!;
    public BillingPeriod BillingPeriod { get; set; } = null!;
    public TariffVersion TariffVersion { get; set; } = null!;
    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
    public Payment? Payment { get; set; }
}
