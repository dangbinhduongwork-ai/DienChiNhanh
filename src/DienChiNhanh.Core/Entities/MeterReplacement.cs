namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Biên bản đổi công tơ giữa kỳ, chốt sản lượng công tơ cũ để cộng dồn vào công tơ mới.
/// </summary>
public sealed class MeterReplacement
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int OldMeterId { get; set; }
    public int NewMeterId { get; set; }
    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }
    public int OldMeterStartIndex { get; set; }
    public int OldMeterFinalIndex { get; set; }
    public int OldMeterKwh { get; set; }
    public int NewMeterInitialIndex { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ReplacedAt { get; set; } = DateTime.Now;

    public Customer Customer { get; set; } = null!;
    public Meter OldMeter { get; set; } = null!;
    public Meter NewMeter { get; set; } = null!;
}
