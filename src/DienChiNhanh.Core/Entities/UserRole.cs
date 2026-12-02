namespace DienChiNhanh.Core.Entities;

/// <summary>
/// Vai trò phân quyền người dùng tại chi nhánh điện.
/// </summary>
public enum UserRole
{
    Admin = 0,
    MeterReader = 1,
    BillingClerk = 2,
    Cashier = 3
}
