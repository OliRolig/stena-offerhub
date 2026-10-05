using OfferHub.Domain.Pricing;

namespace OfferHub.Domain.Tests.Pricing;

public class PriceListTests
{
    private static readonly DateOnly _august = new(2026, 8, 1);
    private static readonly DateOnly _september = new(2026, 9, 1);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_NonPositiveNumber_ThrowsArgumentOutOfRangeException(int number)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PriceList(number, "Standard"));
    }

    [Fact]
    public void PublishVersion_FirstVersion_AddsVersionWithPrices()
    {
        var priceList = new PriceList(100, "Standard");

        var version = priceList.PublishVersion(_august, [TestPrices.Cardboard()]);

        Assert.Same(version, Assert.Single(priceList.Versions));
        Assert.Equal(100, version.PriceListNumber);
        Assert.Equal(_august, version.ValidFrom);
        Assert.NotEqual(Guid.Empty, version.Id);
    }

    [Fact]
    public void PublishVersion_NewVersion_KeepsPreviousVersionUnchanged()
    {
        var priceList = new PriceList(100, "Standard");
        var first = priceList.PublishVersion(_august, [TestPrices.Cardboard(customerPriceA: 0.6m)]);

        var second = priceList.PublishVersion(_september, [TestPrices.Cardboard(customerPriceA: 0.7m)]);

        Assert.Equal(2, priceList.Versions.Count);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(0.6m, first.FindPrice("F-100")!.GetCustomerPricePerKg(CustomerSegment.A));
        Assert.Equal(0.7m, second.FindPrice("F-100")!.GetCustomerPricePerKg(CustomerSegment.A));
    }

    [Fact]
    public void PublishVersion_ValidFromNotAfterLatestVersion_ThrowsInvalidOperationException()
    {
        var priceList = new PriceList(100, "Standard");
        priceList.PublishVersion(_september, [TestPrices.Cardboard()]);

        Assert.Throws<InvalidOperationException>(() => priceList.PublishVersion(_september, [TestPrices.Cardboard()]));
        Assert.Throws<InvalidOperationException>(() => priceList.PublishVersion(_august, [TestPrices.Cardboard()]));
        Assert.Single(priceList.Versions);
    }

    [Fact]
    public void GetVersionValidOn_DateBeforeFirstVersion_ReturnsNull()
    {
        var priceList = new PriceList(100, "Standard");
        priceList.PublishVersion(_august, [TestPrices.Cardboard()]);

        Assert.Null(priceList.GetVersionValidOn(_august.AddDays(-1)));
    }

    [Fact]
    public void GetVersionValidOn_DateBetweenVersions_ReturnsEarlierVersion()
    {
        var priceList = new PriceList(100, "Standard");
        var first = priceList.PublishVersion(_august, [TestPrices.Cardboard()]);
        var second = priceList.PublishVersion(_september, [TestPrices.Cardboard()]);

        Assert.Same(first, priceList.GetVersionValidOn(_august));
        Assert.Same(first, priceList.GetVersionValidOn(_september.AddDays(-1)));
        Assert.Same(second, priceList.GetVersionValidOn(_september));
        Assert.Same(second, priceList.GetVersionValidOn(_september.AddYears(1)));
    }

    [Fact]
    public void GetVersion_KnownAndUnknownId_ReturnsVersionOrNull()
    {
        var priceList = new PriceList(100, "Standard");
        var version = priceList.PublishVersion(_august, [TestPrices.Cardboard()]);

        Assert.Same(version, priceList.GetVersion(version.Id));
        Assert.Null(priceList.GetVersion(Guid.NewGuid()));
    }
}
