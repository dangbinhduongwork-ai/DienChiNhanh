namespace DienChiNhanh.Core.Billing;

/// <summary>
/// Bộ tính tiền điện bậc thang thuần túy, làm nguồn tính toán duy nhất cho xem trước và phát hành.
/// </summary>
public static class TariffCalculator
{
    /// <summary>
    /// Kiểm tra tính hợp lệ của cấu hình biểu giá bậc thang và trả về danh sách bậc đã sắp xếp.
    /// </summary>
    public static IReadOnlyList<TariffTierSpec> ValidateTariff(TariffSpec tariff)
    {
        if (tariff is null)
        {
            throw new DomainValidationException("Biểu giá không được để trống.", "Tariff");
        }

        if (tariff.VatBasisPoints < 0)
        {
            throw new DomainValidationException("Thuế suất VAT không được âm.", "VatPercent");
        }

        if (tariff.Tiers is null || tariff.Tiers.Count == 0)
        {
            throw new DomainValidationException("Biểu giá phải có ít nhất một bậc.", "Tiers");
        }

        var ordered = tariff.Tiers.OrderBy(t => t.TierOrder).ToList();
        var seenOrders = new HashSet<int>();
        var previousUpper = 0;

        for (var i = 0; i < ordered.Count; i++)
        {
            var tier = ordered[i];
            if (tier.TierOrder <= 0 || !seenOrders.Add(tier.TierOrder))
            {
                throw new DomainValidationException("Thứ tự bậc giá phải là số nguyên dương và không trùng lặp.", "Tiers");
            }

            if (tier.UnitPriceVnd < 0)
            {
                throw new DomainValidationException($"Đơn giá ở bậc {tier.TierOrder} không được âm.", "Tiers");
            }

            var isLast = i == ordered.Count - 1;
            if (!isLast)
            {
                if (!tier.UpperBoundKwh.HasValue)
                {
                    throw new DomainValidationException(
                        $"Bậc {tier.TierOrder} không phải bậc cuối nên phải có cận trên.",
                        "Tiers");
                }

                if (tier.UpperBoundKwh.Value <= previousUpper)
                {
                    throw new DomainValidationException(
                        $"Cận trên của bậc {tier.TierOrder} ({tier.UpperBoundKwh.Value}) phải lớn hơn cận trước ({previousUpper}).",
                        "Tiers");
                }

                previousUpper = tier.UpperBoundKwh.Value;
            }
            else
            {
                if (tier.UpperBoundKwh.HasValue)
                {
                    throw new DomainValidationException(
                        "Bậc cuối cùng của biểu giá phải để trống cận trên (không giới hạn).",
                        "Tiers");
                }
            }
        }

        return ordered;
    }

    /// <summary>
    /// Tính tiền điện theo biểu giá bậc thang và làm tròn thuế một lần trên tổng trước thuế (AwayFromZero).
    /// </summary>
    public static BillingCalculationResult Calculate(int consumptionKwh, TariffSpec tariff)
    {
        if (consumptionKwh < 0)
        {
            throw new DomainValidationException("Sản lượng điện tiêu thụ (kWh) không được âm.", "NewIndex");
        }

        var orderedTiers = ValidateTariff(tariff);
        var lines = new List<InvoiceLineCalculation>();
        var remaining = consumptionKwh;
        var previousUpper = 0;
        decimal subtotalDecimal = 0m;

        foreach (var tier in orderedTiers)
        {
            if (remaining <= 0)
            {
                break;
            }

            int tierKwh;
            string description;

            if (tier.UpperBoundKwh.HasValue)
            {
                var capacity = tier.UpperBoundKwh.Value - previousUpper;
                tierKwh = Math.Min(remaining, capacity);
                description = $"Bậc {tier.TierOrder} ({previousUpper + 1} – {tier.UpperBoundKwh.Value} kWh)";
            }
            else
            {
                tierKwh = remaining;
                description = previousUpper == 0
                    ? $"Bậc {tier.TierOrder} (Toàn bộ sản lượng)"
                    : $"Bậc {tier.TierOrder} (Trên {previousUpper} kWh)";
            }

            if (tierKwh > 0)
            {
                var lineAmountDecimal = (decimal)tierKwh * tier.UnitPriceVnd;
                var lineAmountVnd = decimal.ToInt64(lineAmountDecimal);
                subtotalDecimal += lineAmountDecimal;

                lines.Add(new InvoiceLineCalculation(
                    TierOrder: tier.TierOrder,
                    TierDescription: description,
                    FromKwh: previousUpper + 1,
                    ToKwh: tier.UpperBoundKwh,
                    Kwh: tierKwh,
                    UnitPriceVnd: tier.UnitPriceVnd,
                    LineAmountVnd: lineAmountVnd));
            }

            remaining -= tierKwh;
            if (tier.UpperBoundKwh.HasValue)
            {
                previousUpper = tier.UpperBoundKwh.Value;
            }
        }

        if (lines.Sum(l => l.Kwh) != consumptionKwh)
        {
            throw new InvalidOperationException("Tổng kWh phân bổ các bậc không khớp sản lượng tiêu thụ.");
        }

        var subtotalVnd = decimal.ToInt64(subtotalDecimal);
        var vatDecimal = subtotalDecimal * tariff.VatBasisPoints / 10000m;
        var vatAmountVnd = decimal.ToInt64(Math.Round(vatDecimal, 0, MidpointRounding.AwayFromZero));
        var totalVnd = subtotalVnd + vatAmountVnd;

        return new BillingCalculationResult(
            ConsumptionKwh: consumptionKwh,
            Lines: lines,
            SubtotalVnd: subtotalVnd,
            VatBasisPoints: tariff.VatBasisPoints,
            VatAmountVnd: vatAmountVnd,
            TotalVnd: totalVnd);
    }
}
