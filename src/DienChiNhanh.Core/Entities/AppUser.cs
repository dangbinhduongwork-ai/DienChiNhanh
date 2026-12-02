namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Tài khoản nhân viên sử dụng hệ thống Điện Chi Nhánh.
/// </summary>
public sealed class AppUser
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.MeterReader;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
