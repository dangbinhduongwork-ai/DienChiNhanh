namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Bản ghi chỉ số điện theo từng công tơ và kỳ.
/// </summary>
public sealed class MeterReading
{
    public int Id { get; set; }
    public int MeterId { get; set; }
    public int BillingPeriodId { get; set; }
    public int OldIndex { get; set; }
    public int NewIndex { get; set; }
    public int CarryoverKwh { get; set; }
    public int ConsumptionKwh { get; set; }
    public ReadingStatus Status { get; set; } = ReadingStatus.Draft;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? IssuedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public Meter Meter { get; set; } = null!;
    public BillingPeriod BillingPeriod { get; set; } = null!;
    public Invoice? Invoice { get; set; }
}
