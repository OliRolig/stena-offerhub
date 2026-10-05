using OfferHub.Domain.Pricing;

namespace OfferHub.Domain.Tests.Pricing;

internal static class TestPrices
{
    public static FractionPrice Cardboard(decimal customerPriceA = 0.6m) =>
        new("F-100", "Cardboard", 0.8m, 0.7m, new Dictionary<CustomerSegment, decimal>
        {
            [CustomerSegment.A] = customerPriceA,
            [CustomerSegment.B] = 0.5m,
        });

    public static FractionPrice Plastic() =>
        new("F-200", "Plastic", 1.2m, 1.0m, new Dictionary<CustomerSegment, decimal>
        {
            [CustomerSegment.A] = 0.9m,
        });
}
