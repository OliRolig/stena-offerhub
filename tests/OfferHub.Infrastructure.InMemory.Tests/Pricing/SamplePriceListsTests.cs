using OfferHub.Domain.Pricing;
using OfferHub.Infrastructure.InMemory.Pricing;

namespace OfferHub.Infrastructure.InMemory.Tests.Pricing;

public class SamplePriceListsTests
{
    [Fact]
    public void Create_Always_ContainsDefaultSmallCustomerAndStandardPriceLists()
    {
        var numbers = SamplePriceLists.Create().Select(p => p.Number);

        Assert.Contains(PriceListRules.DefaultPriceListNumber, numbers);
        Assert.Contains(PriceListRules.SmallCustomerPriceListNumber, numbers);
        Assert.Contains(SamplePriceLists.StandardPriceListNumber, numbers);
    }

    [Fact]
    public void Create_Always_EveryPriceListHasAllSegmentPricesForEveryFraction()
    {
        foreach (var priceList in SamplePriceLists.Create())
        {
            Assert.NotEmpty(priceList.Versions);
            foreach (var price in priceList.Versions.SelectMany(v => v.Prices))
            {
                Assert.All(Enum.GetValues<CustomerSegment>(), s => Assert.NotNull(price.GetCustomerPricePerKg(s)));
            }
        }
    }

    [Fact]
    public void Create_Always_StandardPriceListHasHistory()
    {
        var standard = SamplePriceLists.Create().Single(p => p.Number == SamplePriceLists.StandardPriceListNumber);

        Assert.True(standard.Versions.Count > 1);
    }
}
