using OfferHub.Domain.Quotations;

namespace OfferHub.Domain.Tests.Quotations;

public class BvCalculatorTests
{
    /// <summary>
    /// The fictitious example filled into the current quotation workbook (two fractions, 90 tons).
    /// The workbook calculates BV1 = 46,400, BV2 = 50,680 and BV3 = 43,480 for it.
    /// </summary>
    private static QuotationLines WorkbookExample() => new()
    {
        Fractions =
        [
            new FractionLine("Iron", 20_000m, 1m, 1.5m),
            new FractionLine("Stainless steel", 70_000m, 1m, 1.5m),
        ],
        Fees =
        [
            new FeeLine("Processing iron", 20_000m, 0.07m),
            new FeeLine("Processing stainless steel", 70_000m, 0m),
        ],
        Transports =
        [
            new TransportLine("Hook lift, 10 km", 4m, -1_000m, -900m),
            new TransportLine("Crane, 60 km", 17m, -2_000m, -1_800m),
        ],
        Containers =
        [
            new ContainerLine("28 m3 container", 1m, -620m, -600m),
            new ContainerLine("28 m3 container", 1m, -620m, -600m),
        ],
        FractionCosts =
        [
            new FractionCostLine(20_000m, null, "T1", null),
            new FractionCostLine(70_000m, null, "T2", null),
        ],
    };

    [Fact]
    public void Calculate_WorkbookExample_MatchesWorkbookResults()
    {
        var result = BvCalculator.Calculate(WorkbookExample());

        Assert.Equal(90m, result.TotalVolumeTons);
        Assert.Equal(144_280m, result.NumericRevenue);
        Assert.Equal(46_400m, result.Bv1);
        Assert.Equal(50_680m, result.Bv2);
        Assert.Equal(43_480m, result.Bv3);
    }

    [Fact]
    public void Calculate_WorkbookExample_MatchesWorkbookPerTonResults()
    {
        var result = BvCalculator.Calculate(WorkbookExample());

        Assert.Equal(46_400m / 90m, result.Bv1PerTon);
        Assert.Equal(50_680m / 90m, result.Bv2PerTon);
        Assert.Equal(43_480m / 90m, result.Bv3PerTon);
    }

    [Fact]
    public void Calculate_NoLines_ReturnsZeroAndNoPerTonValues()
    {
        var result = BvCalculator.Calculate(new QuotationLines());

        Assert.Equal(0m, result.Bv1);
        Assert.Equal(0m, result.Bv2);
        Assert.Equal(0m, result.Bv3);
        Assert.Null(result.Bv1PerTon);
        Assert.Null(result.Bv2PerTon);
        Assert.Null(result.Bv3PerTon);
    }

    [Fact]
    public void Calculate_InternalTransport_IsIncludedInBv1ButNotInBv2OrBv3()
    {
        var lines = new QuotationLines
        {
            Fractions = [new FractionLine("Cardboard", 10_000m, 0.5m, 0.8m)],
            FractionCosts = [new FractionCostLine(10_000m, "B1", "T1", 200m)],
        };

        var result = BvCalculator.Calculate(lines);

        // Fraction BV1 = 3,000; internal transport = -0.2 * 10,000 = -2,000; handling = -0.08 * 10,000 = -800.
        Assert.Equal(1_000m, result.Bv1);
        Assert.Equal(3_000m, result.Bv2);
        Assert.Equal(2_200m, result.Bv3);
    }

    [Fact]
    public void Calculate_NegativeFeeTotal_UsesAbsoluteValue()
    {
        var lines = new QuotationLines
        {
            Fees = [new FeeLine("Fee", 1_000m, -0.1m)],
        };

        var result = BvCalculator.Calculate(lines);

        Assert.Equal(100m, result.Bv1);
        Assert.Equal(100m, result.Bv2);
    }

    [Fact]
    public void Calculate_TransportAndContainers_AffectBv2AndBv3Only()
    {
        var lines = new QuotationLines
        {
            Transports = [new TransportLine("Transport", 10m, -1_000m, -800m)],
            Containers = [new ContainerLine("Container", 2m, -500m, -450m)],
        };

        var result = BvCalculator.Calculate(lines);

        // Transport profit = 2,000; container profit = 2 * 12 * 50 = 1,200.
        Assert.Equal(0m, result.Bv1);
        Assert.Equal(3_200m, result.Bv2);
        Assert.Equal(3_200m, result.Bv3);
    }

    [Fact]
    public void Calculate_NullLines_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => BvCalculator.Calculate(null!));
    }
}
