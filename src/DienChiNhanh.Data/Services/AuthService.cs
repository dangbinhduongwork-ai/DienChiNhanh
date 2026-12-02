using DienChiNhanh.Core.Billing;
using DienChiNhanh.Core.Entities;
using DienChiNhanh.Core.Security;
using DienChiNhanh.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Data.Services;

/// <summary>
/// Use case xác thực đăng nhập và quản lý tài khoản phân quyền tại chi nhánh.
/// </summary>
public sealed class AuthService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public AuthService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<UserDto> AuthenticateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalized = (username ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new DomainValidationException("Tên đăng nhập không được để trống.", "Username");
        }

        if (string.IsNullOrEmpty(password))
        {
            throw new DomainValidationException("Mật khẩu không được để trống.", "Password");
        }

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var user = await db.AppUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalized, cancellationToken);

        if (user is null || !PasswordHasher.VerifyPassword(password, user.PasswordHash))
        {
            throw new DomainValidationException("Tên đăng nhập hoặc mật khẩu không đúng.", "Password");
        }

        if (!user.IsActive)
        {
            throw new DomainValidationException("Tài khoản này đã bị tạm khóa. Vui lòng liên hệ Quản trị viên.", "Username");
        }

        return MapDto(user);
    }

    public async Task<IReadOnlyList<UserDto>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var users = await db.AppUsers
            .AsNoTracking()
            .OrderBy(u => u.Role)
            .ThenBy(u => u.Username)
            .ToListAsync(cancellationToken);

        return users.Select(MapDto).ToList();
    }

    public async Task<UserDto> SaveUserAsync(
        SaveUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var username = (request.Username ?? string.Empty).Trim().ToLowerInvariant();
        var fullName = (request.FullName ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
        {
            throw new DomainValidationException("Tên đăng nhập phải có ít nhất 3 ký tự.", "Username");
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new DomainValidationException("Họ tên nhân viên không được để trống.", "FullName");
        }

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var duplicate = await db.AppUsers.AnyAsync(
            u => u.Username.ToLower() == username && (!request.Id.HasValue || u.Id != request.Id.Value),
            cancellationToken);
        if (duplicate)
        {
            throw new DomainValidationException($"Tên đăng nhập '{username}' đã tồn tại.", "Username");
        }

        AppUser entity;
        if (request.Id.HasValue)
        {
            entity = await db.AppUsers.FirstOrDefaultAsync(u => u.Id == request.Id.Value, cancellationToken)
                ?? throw new DomainValidationException("Không tìm thấy tài khoản cần cập nhật.");

            if (entity.Role == UserRole.Admin && request.Role != UserRole.Admin)
            {
                var otherAdmins = await db.AppUsers.CountAsync(
                    u => u.Id != entity.Id && u.IsActive && u.Role == UserRole.Admin,
                    cancellationToken);
                if (otherAdmins == 0)
                {
                    throw new DomainValidationException("Hệ thống phải giữ lại ít nhất một tài khoản Quản trị viên đang hoạt động.", "Role");
                }
            }

            entity.Username = username;
            entity.FullName = fullName;
            entity.Role = request.Role;

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                if (request.Password.Length < 6)
                {
                    throw new DomainValidationException("Mật khẩu mới phải có ít nhất 6 ký tự.", "Password");
                }

                entity.PasswordHash = PasswordHasher.HashPassword(request.Password);
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            {
                throw new DomainValidationException("Mật khẩu tài khoản mới phải có ít nhất 6 ký tự.", "Password");
            }

            entity = new AppUser
            {
                Username = username,
                FullName = fullName,
                PasswordHash = PasswordHasher.HashPassword(request.Password),
                Role = request.Role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            db.AppUsers.Add(entity);
        }

        await db.SaveChangesAsync(cancellationToken);
        return MapDto(entity);
    }

    public async Task SetUserActiveAsync(
        int userId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var user = await db.AppUsers.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new DomainValidationException("Không tìm thấy tài khoản.");

        if (!isActive && user.Role == UserRole.Admin)
        {
            var otherAdmins = await db.AppUsers.CountAsync(
                u => u.Id != user.Id && u.IsActive && u.Role == UserRole.Admin,
                cancellationToken);
            if (otherAdmins == 0)
            {
                throw new DomainValidationException("Không thể khóa tài khoản Quản trị viên duy nhất đang hoạt động.");
            }
        }

        user.IsActive = isActive;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static UserDto MapDto(AppUser user) =>
        new(
            Id: user.Id,
            Username: user.Username,
            FullName: user.FullName,
            Role: user.Role,
            IsActive: user.IsActive,
            CreatedAt: user.CreatedAt);
}
