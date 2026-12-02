using DienChiNhanh.Core.Billing;

namespace DienChiNhanh.Tests;

public class TariffCalculatorTests
{
    private static readonly TariffSpec StandardDemoTariff = new(
        VatBasisPoints: 1000,
        Tiers:
        [
            new TariffTierSpec(1, 50, 2000),
            new TariffTierSpec(2, 100, 2500),
            new TariffTierSpec(3, null, 3000)
        ]);

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1, 2000, 200, 2200)]
    [InlineData(49, 98000, 9800, 107800)]
    [InlineData(50, 100000, 10000, 110000)]
    [InlineData(51, 102500, 10250, 112750)]
    [InlineData(99, 222500, 22250, 244750)]
    [InlineData(100, 225000, 22500, 247500)]
    [InlineData(101, 228000, 22800, 250800)]
    [InlineData(125, 300000, 30000, 330000)]
    public void Calculate_StandardReferenceTable_MatchesExpectedValues(
        int kwh,
        long expectedSubtotal,
        long expectedVat,
        long expectedTotal)
    {
        var result = TariffCalculator.Calculate(kwh, StandardDemoTariff);

        Assert.Equal(kwh, result.ConsumptionKwh);
        Assert.Equal(expectedSubtotal, result.SubtotalVnd);
        Assert.Equal(expectedVat, result.VatAmountVnd);
        Assert.Equal(expectedTotal, result.TotalVnd);
        Assert.Equal(kwh, result.Lines.Sum(l => l.Kwh));
    }

    [Fact]
    public void Calculate_125Kwh_ProducesThreeExactTierLines()
    {
        var result = TariffCalculator.Calculate(125, StandardDemoTariff);

        Assert.Equal(3, result.Lines.Count);

        Assert.Equal(1, result.Lines[0].TierOrder);
        Assert.Equal(50, result.Lines[0].Kwh);
        Assert.Equal(2000, result.Lines[0].UnitPriceVnd);
        Assert.Equal(100000, result.Lines[0].LineAmountVnd);

        Assert.Equal(2, result.Lines[1].TierOrder);
        Assert.Equal(50, result.Lines[1].Kwh);
        Assert.Equal(2500, result.Lines[1].UnitPriceVnd);
        Assert.Equal(125000, result.Lines[1].LineAmountVnd);

        Assert.Equal(3, result.Lines[2].TierOrder);
        Assert.Equal(25, result.Lines[2].Kwh);
        Assert.Equal(3000, result.Lines[2].UnitPriceVnd);
        Assert.Equal(75000, result.Lines[2].LineAmountVnd);
    }

    [Fact]
    public void Calculate_0Kwh_OmitsZeroKwhLines()
    {
        var result = TariffCalculator.Calculate(0, StandardDemoTariff);

        Assert.Empty(result.Lines);
        Assert.Equal(0, result.SubtotalVnd);
        Assert.Equal(0, result.VatAmountVnd);
        Assert.Equal(0, result.TotalVnd);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-50)]
    public void Calculate_NegativeConsumption_ThrowsDomainValidationException(int negativeKwh)
    {
        var ex = Assert.Throws<DomainValidationException>(() =>
            TariffCalculator.Calculate(negativeKwh, StandardDemoTariff));

        Assert.Contains("không được âm", ex.Message);
    }

    [Theory]
    [InlineData(5, 1, 1000, 5, 1, 6)]   // 5 * 10% = 0.5 -> 1 (AwayFromZero)
    [InlineData(25, 1, 1000, 25, 3, 28)] // 25 * 10% = 2.5 -> 3 (AwayFromZero, khác ToEven là 2)
    [InlineData(15, 1, 1000, 15, 2, 17)] // 15 * 10% = 1.5 -> 2 (AwayFromZero)
    [InlineData(14, 1, 1000, 14, 1, 15)] // 14 * 10% = 1.4 -> 1
    public void Calculate_ExactHalfDongVat_RoundsAwayFromZero(
        long unitPrice,
        int kwh,
        int vatBasisPoints,
        long expectedSubtotal,
        long expectedVat,
        long expectedTotal)
    {
        var testTariff = new TariffSpec(
            VatBasisPoints: vatBasisPoints,
            Tiers: [new TariffTierSpec(1, null, unitPrice)]);

        var result = TariffCalculator.Calculate(kwh, testTariff);

        Assert.Equal(expectedSubtotal, result.SubtotalVnd);
        Assert.Equal(expectedVat, result.VatAmountVnd);
        Assert.Equal(expectedTotal, result.TotalVnd);
    }

    [Fact]
    public void ValidateTariff_EmptyTiers_Throws()
    {
        var invalid = new TariffSpec(1000, Array.Empty<TariffTierSpec>());
        Assert.Throws<DomainValidationException>(() => TariffCalculator.ValidateTariff(invalid));
    }

    [Fact]
    public void ValidateTariff_NonIncreasingBounds_Throws()
    {
        var invalid = new TariffSpec(1000,
        [
            new TariffTierSpec(1, 50, 2000),
            new TariffTierSpec(2, 50, 2500),
            new TariffTierSpec(3, null, 3000)
        ]);
        Assert.Throws<DomainValidationException>(() => TariffCalculator.ValidateTariff(invalid));
    }

    [Fact]
    public void ValidateTariff_LastTierHasUpperBound_Throws()
    {
        var invalid = new TariffSpec(1000,
        [
            new TariffTierSpec(1, 50, 2000),
            new TariffTierSpec(2, 100, 2500)
        ]);
        Assert.Throws<DomainValidationException>(() => TariffCalculator.ValidateTariff(invalid));
    }

    [Fact]
    public void ValidateTariff_MiddleTierUnbounded_Throws()
    {
        var invalid = new TariffSpec(1000,
        [
            new TariffTierSpec(1, null, 2000),
            new TariffTierSpec(2, null, 2500)
        ]);
        Assert.Throws<DomainValidationException>(() => TariffCalculator.ValidateTariff(invalid));
    }

    [Fact]
    public void ValidateTariff_NegativePriceOrNegativeVat_Throws()
    {
        var negPrice = new TariffSpec(1000, [new TariffTierSpec(1, null, -100)]);
        var negVat = new TariffSpec(-1, [new TariffTierSpec(1, null, 2000)]);

        Assert.Throws<DomainValidationException>(() => TariffCalculator.ValidateTariff(negPrice));
        Assert.Throws<DomainValidationException>(() => TariffCalculator.ValidateTariff(negVat));
    }
}
