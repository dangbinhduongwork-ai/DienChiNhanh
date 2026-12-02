namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Công tơ điện gắn với một hộ khách hàng.
/// </summary>
public sealed class Meter
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string SerialNumber { get; set; } = string.Empty;
    public int StartYear { get; set; }
    public int StartMonth { get; set; }
    public int InitialIndex { get; set; }
    public bool IsActive { get; set; } = true;

    public Customer Customer { get; set; } = null!;
    public ICollection<MeterReading> Readings { get; set; } = new List<MeterReading>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}
