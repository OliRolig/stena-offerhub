using OfferHub.Domain.Pricing;

namespace OfferHub.Domain.Tests.Pricing;

public class FractionPriceTests
{
    [Fact]
    public void GetCustomerPricePerKg_SegmentOnPriceList_ReturnsPrice()
    {
        var price = TestPrices.Cardboard(customerPriceA: 0.6m);

        Assert.Equal(0.6m, price.GetCustomerPricePerKg(CustomerSegment.A));
    }

    [Fact]
    public void GetCustomerPricePerKg_SegmentMissing_ReturnsNull()
    {
        var price = TestPrices.Cardboard();

        Assert.Null(price.GetCustomerPricePerKg(CustomerSegment.D));
    }

    [Theory]
    [InlineData(CalculationBasis.TerminalPrice, 0.8)]
    [InlineData(CalculationBasis.BranchPrice, 0.7)]
    public void GetCostPricePerKg_Basis_ReturnsMatchingCostPrice(CalculationBasis basis, double expected)
    {
        var price = TestPrices.Cardboard();

        Assert.Equal((decimal)expected, price.GetCostPricePerKg(basis));
    }

    [Fact]
    public void Constructor_SourceDictionaryChangedAfterwards_PricesAreUnchanged()
    {
        var customerPrices = new Dictionary<CustomerSegment, decimal> { [CustomerSegment.A] = 0.6m };
        var price = new FractionPrice("F-100", "Cardboard", 0.8m, 0.7m, customerPrices);

        customerPrices[CustomerSegment.A] = 99m;

        Assert.Equal(0.6m, price.GetCustomerPricePerKg(CustomerSegment.A));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyItemNumber_ThrowsArgumentException(string itemNumber)
    {
        Assert.Throws<ArgumentException>(() =>
            new FractionPrice(itemNumber, "Cardboard", 0.8m, 0.7m, new Dictionary<CustomerSegment, decimal>()));
    }
}
