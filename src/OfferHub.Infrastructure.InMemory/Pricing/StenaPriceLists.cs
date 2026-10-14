using System.Globalization;
using OfferHub.Domain.Pricing;

namespace OfferHub.Infrastructure.InMemory.Pricing;

/// <summary>
/// Stena's real prices for the fraction catalogue (<see cref="FractionCatalogue"/>), merged into one price list.
/// </summary>
/// <remarks>
/// <para>
/// <c>StenaPrices.csv</c> (embedded) is extracted from Stena's export "Priser og prislister - Data trukket d. 12.10.26":
/// for every price list and catalogue item number, the "Afhentet pris" of the row with the latest start date.
/// Rows for a single department ("Afdelingskode"), rows priced per piece or month, and rows without a start date
/// are left out.
/// </para>
/// <para>
/// The sales representative does not choose a price list: each fraction gets its newest price across all price
/// lists. Many lists change on the same date, so on a tie <see cref="TerminalPriceListNumber"/> wins, otherwise the
/// lowest list number. The result is published as <see cref="PriceListRules.DefaultPriceListNumber"/>, the list
/// that applies when a customer has no price list, with one version valid from the newest start date.
/// </para>
/// <para>
/// Assumptions to fit the model (confirm with Stena): the customer price is the same for all segments A-D, the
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

        var newest = rows
            .GroupBy(r => r.ItemNumber)
            .Select(g => g
                .OrderByDescending(r => r.ValidFrom)
                .ThenBy(r => r.PriceListNumber == TerminalPriceListNumber ? 0 : 1)
                .ThenBy(r => r.PriceListNumber)
                .First())
            .ToList();

        var prices = new List<FractionPrice>();
        foreach (var row in newest)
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

        var priceList = new PriceList(PriceListRules.DefaultPriceListNumber, "Seneste priser (alle prislister)");
        priceList.PublishVersion(newest.Max(r => r.ValidFrom), prices);
        return [priceList];
    }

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
