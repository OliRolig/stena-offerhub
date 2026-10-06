using OfferHub.Domain.Pricing;

namespace OfferHub.Infrastructure.InMemory.Pricing;

/// <summary>
/// Sample price lists covering Stena's full fraction catalogue (<see cref="FractionCatalogue"/>).
/// </summary>
/// <remarks>
/// The quotation workbook has no price lists: the sales representative types the prices by hand.
/// The prices here are therefore estimated per waste stream (a base price, varied per item number) until
/// Stena's real price lists are available. Item numbers and descriptions are real.
/// </remarks>
public static class SamplePriceLists
{
    public const int StandardPriceListNumber = 100;

    /// <summary>Waste streams with an estimated terminal price per kg (negative = the customer pays Stena).</summary>
    private static readonly IReadOnlyDictionary<int, (WasteStream Stream, decimal TerminalPricePerKg)> _wasteStreams =
        new Dictionary<int, (WasteStream, decimal)>
        {
            [1] = (new WasteStream(1, "Jern"), 1.40m),
            [2] = (new WasteStream(2, "Metaller"), 7.50m),
            [3] = (new WasteStream(3, "Rustfrit"), 6.00m),
            [4] = (new WasteStream(4, "Pap og papir"), 0.60m),
            [5] = (new WasteStream(5, "Plast"), 0.30m),
            [6] = (new WasteStream(6, "Farligt affald"), -2.50m),
            [7] = (new WasteStream(7, "ØVA"), -0.90m),
            [8] = (new WasteStream(8, "Elektronik"), 0.80m),
            [15] = (new WasteStream(15, "Batterier"), -1.00m),
        };

    /// <summary>Customer margin per segment on the standard price list, as a share of the terminal price.</summary>
    private static readonly IReadOnlyDictionary<CustomerSegment, decimal> _standardMargins =
        new Dictionary<CustomerSegment, decimal>
        {
            [CustomerSegment.A] = 0.10m,
            [CustomerSegment.B] = 0.15m,
            [CustomerSegment.C] = 0.20m,
            [CustomerSegment.D] = 0.30m,
        };

    public static IReadOnlyList<PriceList> Create()
    {
        var standard = new PriceList(StandardPriceListNumber, "Standardprisliste");
        standard.PublishVersion(new DateOnly(2026, 8, 1), CreatePrices(_standardMargins, metalIndex: 1.00m));
        standard.PublishVersion(new DateOnly(2026, 9, 1), CreatePrices(_standardMargins, metalIndex: 1.05m));

        var smallCustomers = new PriceList(PriceListRules.SmallCustomerPriceListNumber, "Småkunder");
        smallCustomers.PublishVersion(new DateOnly(2026, 1, 1), CreatePrices(FlatMargin(0.45m), metalIndex: 1.00m));

        var fallback = new PriceList(PriceListRules.DefaultPriceListNumber, "Sikkerhedsprisliste (ingen prisaftale)");
        fallback.PublishVersion(new DateOnly(2026, 1, 1), CreatePrices(FlatMargin(0.35m), metalIndex: 1.00m));

        return [smallCustomers, standard, fallback];
    }

    /// <param name="margins">Customer margin per segment as a share of the terminal price.</param>
    /// <param name="metalIndex">Factor on metal prices (waste streams 1-3), to simulate a market change between versions.</param>
    private static IEnumerable<FractionPrice> CreatePrices(IReadOnlyDictionary<CustomerSegment, decimal> margins, decimal metalIndex) =>
        FractionCatalogue.Entries.Select(entry =>
        {
            var (stream, basePrice) = _wasteStreams[entry.WasteStreamNumber];
            var index = entry.WasteStreamNumber <= 3 ? metalIndex : 1m;
            var terminal = Round(basePrice * Variation(entry.ItemNumber) * index);
            var branch = Round(terminal - (Math.Abs(terminal) * 0.05m) - 0.05m);
            var customerPrices = margins.ToDictionary(
                m => m.Key,
                m => Round(terminal - (Math.Abs(terminal) * m.Value) - 0.05m));

            return new FractionPrice(entry.ItemNumber, entry.Description, terminal, branch, customerPrices, stream);
        });

    /// <summary>A stable factor between 0.70 and 1.30 per item number, so fractions in a stream differ in price.</summary>
    private static decimal Variation(string itemNumber)
    {
        var hash = itemNumber.Aggregate(17, (h, c) => unchecked((h * 31) + c));
        return 0.70m + (Math.Abs(hash % 61) / 100m);
    }

    private static Dictionary<CustomerSegment, decimal> FlatMargin(decimal margin) =>
        Enum.GetValues<CustomerSegment>().ToDictionary(s => s, _ => margin);

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
