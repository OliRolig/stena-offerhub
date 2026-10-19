using System.Globalization;
using OfferHub.Domain.Pricing;

namespace OfferHub.Infrastructure.InMemory.Pricing;

/// <summary>
/// Stena's real price lists for the fraction catalogue (<see cref="FractionCatalogue"/>), one per price list number.
/// </summary>
/// <remarks>
/// <para>
/// <c>StenaPrices.csv</c> (embedded) is extracted from Stena's export "Priser og prislister - Data trukket d. 12.10.26":
/// for every price list and catalogue item number, the "Afhentet pris" of the row with the latest start date.
/// Rows for a single department ("Afdelingskode"), rows priced per piece or month, and rows without a start date
/// are left out.
/// </para>
/// <para>
/// Every price list number in the export becomes a <see cref="PriceList"/> with one version, valid from the newest
/// start date on that list. The sales representative assigns the customer's lists (user group, 21.10.2026), and each
/// fraction gets its price from the first of them that has it (<see cref="PriceListRules.InPriorityOrder"/>); list
/// <see cref="PriceListRules.DefaultPriceListNumber"/>, which is in the export, catches the rest.
/// </para>
/// <para>
/// Assumptions to fit the model (confirm with Stena): a list's price is the customer price for all segments A-D, the
/// terminal price is the item's price on <see cref="TerminalPriceListNumber"/> and the branch price its price on
/// <see cref="BranchPriceListNumber"/>. If one of the two is missing the other is used; items on neither are left
/// out, since no BV can be calculated.
/// </para>
/// </remarks>
public static class StenaPriceLists
{
    /// <summary>Price list taken as Stena's terminal price (assumption).</summary>
    public const int TerminalPriceListNumber = 4;

    /// <summary>Price list taken as Stena's branch price (assumption; the department-independent rows).</summary>
    public const int BranchPriceListNumber = 6;

    private const string ResourceName = "OfferHub.Infrastructure.InMemory.Pricing.StenaPrices.csv";

    private static readonly IReadOnlyDictionary<int, WasteStream> _wasteStreams =
        new[]
        {
            new WasteStream(1, "Jern"),
            new WasteStream(2, "Metaller"),
            new WasteStream(3, "Rustfrit"),
            new WasteStream(4, "Pap og papir"),
            new WasteStream(5, "Plast"),
            new WasteStream(6, "Farligt affald"),
            new WasteStream(7, "ØVA"),
            new WasteStream(8, "Elektronik"),
            new WasteStream(15, "Batterier"),
        }.ToDictionary(s => s.Number);

    public static IReadOnlyList<PriceList> Create()
    {
        var rows = ReadRows();
        var catalogue = FractionCatalogue.Entries.ToDictionary(e => e.ItemNumber);
        var terminalPrices = PricesOn(rows, TerminalPriceListNumber);
        var branchPrices = PricesOn(rows, BranchPriceListNumber);

        var priceLists = new List<PriceList>();
        foreach (var list in rows.GroupBy(r => r.PriceListNumber).OrderBy(g => g.Key))
        {
            var prices = new List<FractionPrice>();
            foreach (var row in list)
            {
                var hasTerminal = terminalPrices.TryGetValue(row.ItemNumber, out var terminal);
                var hasBranch = branchPrices.TryGetValue(row.ItemNumber, out var branch);
                if (!hasTerminal && !hasBranch)
                {
                    continue;
                }

                var entry = catalogue[row.ItemNumber];
                var customerPrices = Enum.GetValues<CustomerSegment>().ToDictionary(s => s, _ => row.PricePerKg);
                prices.Add(new FractionPrice(
                    entry.ItemNumber,
                    entry.Description,
                    hasTerminal ? terminal : branch,
                    hasBranch ? branch : terminal,
                    customerPrices,
                    _wasteStreams[entry.WasteStreamNumber]));
            }

            if (prices.Count == 0)
            {
                continue;
            }

            var priceList = new PriceList(list.Key, Name(list.Key));
            priceList.PublishVersion(list.Max(r => r.ValidFrom), prices);
            priceLists.Add(priceList);
        }

        return priceLists;
    }

    /// <summary>The export has numbers only; the lists whose use is known get a name.</summary>
    private static string Name(int number) => number switch
    {
        TerminalPriceListNumber => $"Prisliste {number} (terminalpris)",
        BranchPriceListNumber => $"Prisliste {number} (filialpris)",
        PriceListRules.SmallCustomerPriceListNumber => $"Prisliste {number} (småkunder)",
        PriceListRules.DefaultPriceListNumber => $"Prisliste {number} (standard)",
        _ => $"Prisliste {number}",
    };

    private static Dictionary<string, decimal> PricesOn(IEnumerable<PriceRow> rows, int priceListNumber) =>
        rows.Where(r => r.PriceListNumber == priceListNumber).ToDictionary(r => r.ItemNumber, r => r.PricePerKg);

    private static List<PriceRow> ReadRows()
    {
        using var stream = typeof(StenaPriceLists).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' is missing.");
        using var reader = new StreamReader(stream);

        var rows = new List<PriceRow>();
        reader.ReadLine();
        while (reader.ReadLine() is { Length: > 0 } line)
        {
            var fields = line.Split(';');
            rows.Add(new PriceRow(
                int.Parse(fields[0], CultureInfo.InvariantCulture),
                fields[1],
                DateOnly.ParseExact(fields[2], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                decimal.Parse(fields[3], NumberStyles.Number, CultureInfo.InvariantCulture)));
        }

        return rows;
    }

    private sealed record PriceRow(int PriceListNumber, string ItemNumber, DateOnly ValidFrom, decimal PricePerKg);
}
