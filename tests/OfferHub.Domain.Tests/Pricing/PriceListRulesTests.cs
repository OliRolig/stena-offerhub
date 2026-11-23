using OfferHub.Domain.Pricing;

namespace OfferHub.Domain.Tests.Pricing;

public class PriceListRulesTests
{
    [Fact]
    public void SelectApplicablePriceList_NoPriceLists_ReturnsDefaultPriceList()
    {
        Assert.Equal(15000, PriceListRules.SelectApplicablePriceList([]));
    }

    [Fact]
    public void SelectApplicablePriceList_SeveralPriceLists_ReturnsLowestNumber()
    {
        Assert.Equal(1225, PriceListRules.SelectApplicablePriceList([12523, 1225, 15000]));
    }

    [Fact]
    public void SelectApplicablePriceList_SmallCustomerListAssigned_OverridesOtherLists()
    {
        Assert.Equal(15, PriceListRules.SelectApplicablePriceList([100, 15]));
    }

    [Fact]
    public void InPriorityOrder_SeveralPriceLists_LowestNumberFirstThenDefault()
    {
        Assert.Equal([33, 9657, 15000], PriceListRules.InPriorityOrder([9657, 33, 33]));
    }

    [Fact]
    public void InPriorityOrder_ListAboveDefault_StillBeforeDefault()
    {
        Assert.Equal([20000, 15000], PriceListRules.InPriorityOrder([20000]));
    }

    [Fact]
    public void InPriorityOrder_NoPriceLists_OnlyDefault()
    {
        Assert.Equal([15000], PriceListRules.InPriorityOrder([]));
    }
<<<<<<< HEAD

    [Fact]
    public void InPriorityOrder_SeveralPriceLists_LowestNumberFirstThenDefault()
    {
        Assert.Equal([33, 9657, 15000], PriceListRules.InPriorityOrder([9657, 33, 33]));
    }

    [Fact]
    public void InPriorityOrder_ListAboveDefault_StillBeforeDefault()
    {
        Assert.Equal([20000, 15000], PriceListRules.InPriorityOrder([20000]));
    }

    [Fact]
    public void InPriorityOrder_NoPriceLists_OnlyDefault()
    {
        Assert.Equal([15000], PriceListRules.InPriorityOrder([]));
    }
=======
>>>>>>> 06c5447b43a1c142d80b2fe79e2addcbd1d5400d
}
