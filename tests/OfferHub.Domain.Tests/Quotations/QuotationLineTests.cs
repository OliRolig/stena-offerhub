using OfferHub.Domain.Quotations;

namespace OfferHub.Domain.Tests.Quotations;

public class QuotationLineTests
{
    [Fact]
    public void FractionLine_Bv1_IsTerminalValueMinusRevenue()
    {
        var line = new FractionLine("Iron", 20_000m, 1m, 1.5m);

        Assert.Equal(20_000m, line.Revenue);
        Assert.Equal(10_000m, line.Bv1);
    }

    [Fact]
    public void FeeLine_Profit_EqualsRevenue()
    {
        var line = new FeeLine("Processing", 20_000m, 0.07m);

        Assert.Equal(1_400m, line.Revenue);
        Assert.Equal(1_400m, line.Profit);
    }

    [Fact]
    public void TransportLine_Profit_IsCostMinusRevenue()
    {
        var line = new TransportLine("Hook lift", 4m, -1_000m, -900m);

        Assert.Equal(-4_000m, line.Revenue);
        Assert.Equal(400m, line.Profit);
    }

    [Fact]
    public void ContainerLine_AnnualRentAndProfit_AreCalculatedOverTwelveMonths()
    {
        var line = new ContainerLine("28 m3 container", 1m, -620m, -600m);

        Assert.Equal(-7_440m, line.AnnualRent);
        Assert.Equal(240m, line.Profit);
    }

    [Theory]
    [InlineData("T1", "T1")]
    [InlineData("t1", "T1")]
    [InlineData(null, null)]
    [InlineData("", null)]
    public void FractionCostLine_SameBranchAndTerminal_HasNoCosts(string? branch, string? terminal)
    {
        var line = new FractionCostLine(10_000m, branch, terminal, 200m);

        Assert.Equal(0m, line.InternalTransportPerKg);
        Assert.Equal(0m, line.InternalTransportTotal);
        Assert.Equal(0m, line.HandlingCostTotal);
    }

    [Fact]
    public void FractionCostLine_DifferentSites_ChargesInternalTransportAndHandling()
    {
        var line = new FractionCostLine(10_000m, "B1", "T1", 200m);

        Assert.Equal(-0.2m, line.InternalTransportPerKg);
        Assert.Equal(-2_000m, line.InternalTransportTotal);
        Assert.Equal(-0.08m, line.HandlingCostPerKg);
        Assert.Equal(-800m, line.HandlingCostTotal);
    }

    [Fact]
    public void FractionCostLine_UnknownInternalTransportPrice_CountsAsZeroButStillChargesHandling()
    {
        var line = new FractionCostLine(20_000m, null, "T1", null);

        Assert.Null(line.InternalTransportPerKg);
        Assert.Equal(0m, line.InternalTransportTotal);
        Assert.Equal(-1_600m, line.HandlingCostTotal);
    }
}
