using DienChiNhanh.Core.Billing;
using DienChiNhanh.Core.Entities;
using DienChiNhanh.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Data.Services;

/// <summary>
/// Use case quản lý phiên bản biểu giá điện bậc thang theo nhóm khách hàng và khóa chỉnh sửa khi đã sử dụng.
/// </summary>
public sealed class TariffService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public TariffService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<IReadOnlyList<TariffVersionDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var versions = await db.TariffVersions
            .AsNoTracking()
            .Include(v => v.Tiers)
            .OrderBy(v => v.CustomerType)
            .ThenByDescending(v => v.EffectiveFrom)
            .ToListAsync(cancellationToken);

        var usedIds = await db.Invoices
            .AsNoTracking()
            .Select(i => i.TariffVersionId)
            .Distinct()
            .ToHashSetAsync(cancellationToken);

        return versions.Select(v => new TariffVersionDto(
            Id: v.Id,
            EffectiveFrom: v.EffectiveFrom,
            SourceLabel: v.SourceLabel,
            VatBasisPoints: v.VatBasisPoints,
            IsLocked: usedIds.Contains(v.Id),
            Tiers: v.Tiers
                .OrderBy(t => t.TierOrder)
                .Select(t => new TariffTierSpec(t.TierOrder, t.UpperBoundKwh, t.UnitPriceVnd))
                .ToList(),
            CustomerType: v.CustomerType,
            RowVersion: RowVersionHelper.Encode(v.RowVersion)))
            .ToList();
    }

    public async Task<TariffVersionDto> SaveAsync(
        SaveTariffVersionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.EffectiveFrom.Day != 1)
        {
            throw new DomainValidationException(
                "Ngày hiệu lực của biểu giá phải là ngày đầu tháng (ngày 01).",
                "EffectiveFrom");
        }

        var sourceLabel = (request.SourceLabel ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(sourceLabel))
        {
            throw new DomainValidationException("Nhãn nguồn biểu giá không được để trống.", "SourceLabel");
        }

        var orderedTiers = TariffCalculator.ValidateTariff(
            new TariffSpec(request.VatBasisPoints, request.Tiers));

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var duplicateDate = await db.TariffVersions.AnyAsync(
            v => v.CustomerType == request.CustomerType &&
                 v.EffectiveFrom == request.EffectiveFrom &&
                 (!request.Id.HasValue || v.Id != request.Id.Value),
            cancellationToken);

        if (duplicateDate)
        {
            var groupLabel = request.CustomerType == CustomerType.Business ? "Kinh doanh" : "Sinh hoạt";
            throw new DomainValidationException(
                $"Đã tồn tại biểu giá nhóm {groupLabel} có ngày hiệu lực {CurrencyFormatter.FormatDate(request.EffectiveFrom)}.",
                "EffectiveFrom");
        }

        const string concurrencyMessage =
            "Biểu giá điện vừa được người khác cập nhật hoặc đã khóa. Vui lòng tải lại trang biểu giá.";

        TariffVersion entity;
        if (request.Id.HasValue)
        {
            var isUsed = await db.Invoices.AnyAsync(i => i.TariffVersionId == request.Id.Value, cancellationToken);
            if (isUsed)
            {
                throw new DomainValidationException(
                    "Phiên bản biểu giá này đã được dùng phát hành hóa đơn nên đã khóa sửa. Vui lòng tạo phiên bản mới cho kỳ sau.",
                    "Tariff");
            }

            entity = await db.TariffVersions
                .Include(v => v.Tiers)
                .FirstOrDefaultAsync(v => v.Id == request.Id.Value, cancellationToken)
                ?? throw new DomainValidationException("Không tìm thấy phiên bản biểu giá cần sửa.");

            RowVersionHelper.ApplyExpectedRowVersion(
                db,
                entity,
                entity.RowVersion,
                request.RowVersion,
                concurrencyMessage);

            entity.CustomerType = request.CustomerType;
            entity.EffectiveFrom = request.EffectiveFrom;
            entity.SourceLabel = sourceLabel;
            entity.VatBasisPoints = request.VatBasisPoints;
            db.Entry(entity).Property(x => x.SourceLabel).IsModified = true;

            db.TariffTiers.RemoveRange(entity.Tiers);
            await db.SaveChangesAsync(cancellationToken);

            entity.Tiers = orderedTiers.Select(t => new TariffTier
            {
                TariffVersionId = entity.Id,
                TierOrder = t.TierOrder,
                UpperBoundKwh = t.UpperBoundKwh,
                UnitPriceVnd = t.UnitPriceVnd
            }).ToList();

            db.TariffTiers.AddRange(entity.Tiers);
        }
        else
        {
            entity = new TariffVersion
            {
                CustomerType = request.CustomerType,
                EffectiveFrom = request.EffectiveFrom,
                SourceLabel = sourceLabel,
                VatBasisPoints = request.VatBasisPoints,
                CreatedAt = DateTime.UtcNow,
                Tiers = orderedTiers.Select(t => new TariffTier
                {
                    TierOrder = t.TierOrder,
                    UpperBoundKwh = t.UpperBoundKwh,
                    UnitPriceVnd = t.UnitPriceVnd
                }).ToList()
            };

            db.TariffVersions.Add(entity);
        }

        await RowVersionHelper.SaveChangesWithConcurrencyAsync(db, concurrencyMessage, cancellationToken);

        return new TariffVersionDto(
            Id: entity.Id,
            EffectiveFrom: entity.EffectiveFrom,
            SourceLabel: entity.SourceLabel,
            VatBasisPoints: entity.VatBasisPoints,
            IsLocked: false,
            Tiers: orderedTiers,
            CustomerType: entity.CustomerType,
            RowVersion: RowVersionHelper.Encode(entity.RowVersion));
    }
}
