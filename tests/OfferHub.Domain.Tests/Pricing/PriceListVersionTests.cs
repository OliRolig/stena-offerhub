using OfferHub.Domain.Pricing;

namespace OfferHub.Domain.Tests.Pricing;

public class PriceListVersionTests
{
    private static readonly DateOnly _validFrom = new(2026, 8, 1);

    [Fact]
    public void PublishVersion_DuplicateItemNumbers_ThrowsArgumentException()
    {
        var priceList = new PriceList(100, "Standard");

        Assert.Throws<ArgumentException>(() =>
            priceList.PublishVersion(_validFrom, [TestPrices.Cardboard(), TestPrices.Cardboard()]));
        Assert.Empty(priceList.Versions);
    }

    [Fact]
    public void FindPrice_KnownItemNumberInAnyCase_ReturnsPrice()
    {
        var version = new PriceList(100, "Standard").PublishVersion(_validFrom, [TestPrices.Cardboard(), TestPrices.Plastic()]);

        Assert.Equal("Plastic", version.FindPrice("f-200")?.Description);
    }

    [Fact]
    public void FindPrice_UnknownItemNumber_ReturnsNull()
    {
        var version = new PriceList(100, "Standard").PublishVersion(_validFrom, [TestPrices.Cardboard()]);

        Assert.Null(version.FindPrice("F-999"));
    }

    [Fact]
    public void Prices_AfterPublish_CannotBeModified()
    {
        var prices = new List<FractionPrice> { TestPrices.Cardboard() };
        var version = new PriceList(100, "Standard").PublishVersion(_validFrom, prices);

        prices.Add(TestPrices.Plastic());

        Assert.Single(version.Prices);
        Assert.True(((ICollection<FractionPrice>)version.Prices).IsReadOnly);
    }
}
