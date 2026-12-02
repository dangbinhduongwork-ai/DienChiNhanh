namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Thông tin hộ khách hàng sử dụng điện sinh hoạt.
/// </summary>
public sealed class Customer
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public CustomerType CustomerType { get; set; } = CustomerType.Household;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<Meter> Meters { get; set; } = new List<Meter>();
}
