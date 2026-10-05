using OfferHub.Domain.Pricing;

namespace OfferHub.Infrastructure.InMemory.Pricing;

/// <summary>
/// Fictitious price lists for demonstration. All item numbers and prices are made up;
/// never put real Stena prices here.
/// </summary>
public static class SamplePriceLists
{
    public const int StandardPriceListNumber = 100;

    public static IReadOnlyList<PriceList> Create()
    {
        var standard = new PriceList(StandardPriceListNumber, "Standard price list");
        standard.PublishVersion(new DateOnly(2026, 8, 1),
        [
            Price("F-100", "Cardboard, baled", terminal: 0.80m, branch: 0.70m, a: 0.60m, b: 0.50m, c: 0.40m, d: 0.20m),
            Price("F-200", "Plastic film, clear", terminal: 1.20m, branch: 1.05m, a: 0.90m, b: 0.75m, c: 0.60m, d: 0.30m),
            Price("F-300", "Mixed office paper", terminal: 0.60m, branch: 0.50m, a: 0.45m, b: 0.35m, c: 0.25m, d: 0.10m),
            Price("F-400", "Residual waste for incineration", terminal: -0.70m, branch: -0.75m, a: -0.90m, b: -1.00m, c: -1.10m, d: -1.30m),
        ]);
        standard.PublishVersion(new DateOnly(2026, 9, 1),
        [
            Price("F-100", "Cardboard, baled", terminal: 0.85m, branch: 0.75m, a: 0.65m, b: 0.55m, c: 0.45m, d: 0.25m),
            Price("F-200", "Plastic film, clear", terminal: 1.10m, branch: 0.95m, a: 0.80m, b: 0.65m, c: 0.50m, d: 0.25m),
            Price("F-300", "Mixed office paper", terminal: 0.60m, branch: 0.50m, a: 0.45m, b: 0.35m, c: 0.25m, d: 0.10m),
            Price("F-400", "Residual waste for incineration", terminal: -0.70m, branch: -0.75m, a: -0.90m, b: -1.00m, c: -1.10m, d: -1.30m),
        ]);

        var smallCustomers = new PriceList(PriceListRules.SmallCustomerPriceListNumber, "Small customers");
        smallCustomers.PublishVersion(new DateOnly(2026, 1, 1),
        [
            FlatPrice("F-100", "Cardboard, baled", terminal: 0.80m, branch: 0.70m, customer: 0.05m),
            FlatPrice("F-200", "Plastic film, clear", terminal: 1.10m, branch: 0.95m, customer: 0.10m),
            FlatPrice("F-300", "Mixed office paper", terminal: 0.60m, branch: 0.50m, customer: 0m),
            FlatPrice("F-400", "Residual waste for incineration", terminal: -0.70m, branch: -0.75m, customer: -1.60m),
        ]);

        var fallback = new PriceList(PriceListRules.DefaultPriceListNumber, "Default (no price agreement)");
        fallback.PublishVersion(new DateOnly(2026, 1, 1),
        [
            FlatPrice("F-100", "Cardboard, baled", terminal: 0.80m, branch: 0.70m, customer: 0.15m),
            FlatPrice("F-200", "Plastic film, clear", terminal: 1.10m, branch: 0.95m, customer: 0.20m),
            FlatPrice("F-300", "Mixed office paper", terminal: 0.60m, branch: 0.50m, customer: 0.05m),
            FlatPrice("F-400", "Residual waste for incineration", terminal: -0.70m, branch: -0.75m, customer: -1.40m),
        ]);

        return [smallCustomers, standard, fallback];
    }

    private static FractionPrice Price(
        string itemNumber, string description, decimal terminal, decimal branch, decimal a, decimal b, decimal c, decimal d) =>
        new(itemNumber, description, terminal, branch, new Dictionary<CustomerSegment, decimal>
        {
            [CustomerSegment.A] = a,
            [CustomerSegment.B] = b,
            [CustomerSegment.C] = c,
            [CustomerSegment.D] = d,
        });

    private static FractionPrice FlatPrice(string itemNumber, string description, decimal terminal, decimal branch, decimal customer) =>
        Price(itemNumber, description, terminal, branch, customer, customer, customer, customer);
}
