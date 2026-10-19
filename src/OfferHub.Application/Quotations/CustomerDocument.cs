using OfferHub.Domain.Containers;
using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>What a row on the customer's quotation shows.</summary>
public enum CustomerDocumentRowKind
{
    Fraction,
    Container,
    Transport,
}

/// <summary>
/// One row of the customer's quotation. Amounts follow the workbook's sign convention: negative = the customer pays.
/// </summary>
/// <param name="Kind">Fraction, container or transport.</param>
/// <param name="ItemNumber">Stena's item number; empty for a summed row with several items.</param>
/// <param name="Text">What the row is, e.g. the fraction or container.</param>
/// <param name="Note">Extra line below the text, e.g. placement or emptying frequency; null for none.</param>
/// <param name="Quantity">Volume, count or trips per year.</param>
/// <param name="QuantityUnit">Danish unit of the quantity, e.g. "kg".</param>
/// <param name="UnitPrice">Price per unit, or null for a summed row with different prices.</param>
/// <param name="PriceUnit">Danish unit of the price, e.g. "kr./kg".</param>
/// <param name="Amount">Amount per year.</param>
public sealed record CustomerDocumentRow(
    CustomerDocumentRowKind Kind,
    string ItemNumber,
    string Text,
    string? Note,
    decimal Quantity,
    string QuantityUnit,
    decimal? UnitPrice,
    string PriceUnit,
    decimal Amount);

/// <summary>A titled table on the customer's quotation, with a subtotal when the layout has one.</summary>
public sealed record CustomerDocumentSection(string Title, IReadOnlyList<CustomerDocumentRow> Rows, decimal? Subtotal = null);

/// <summary>
/// Builds the tables of the customer's quotation in one of the <see cref="QuotationLayout"/>s, so the PDF and the
/// quotation page show the same content. No cost prices or BV.
/// </summary>
public static class CustomerDocument
{
    private const string OtherWasteStreams = "Øvrige fraktioner";

    /// <summary>The Danish name of a layout, for choosing it.</summary>
    public static string LayoutName(QuotationLayout layout) => layout switch
    {
        QuotationLayout.PerFraction => "Pr. fraktion med containere og tømninger",
        QuotationLayout.ByWasteStream => "Samlet pr. affaldsstrøm",
        QuotationLayout.Sections => "Fraktioner, materiel og transport hver for sig",
        _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "Unknown quotation layout."),
    };

    /// <summary>A Danish description of how often the containers are emptied.</summary>
    public static string PickupText(PickupFrequency pickup) => pickup switch
    {
        PickupFrequency.OnDemand => "Tømning efter tilkald",
        PickupFrequency.TwiceWeekly => "Fast tømning 2 gange om ugen",
        PickupFrequency.Weekly => "Fast tømning hver uge",
        PickupFrequency.EveryOtherWeek => "Fast tømning hver 14. dag",
        PickupFrequency.EveryFourWeeks => "Fast tømning hver 4. uge",
        _ => throw new ArgumentOutOfRangeException(nameof(pickup), pickup, "Unknown pickup frequency."),
    };

    public static IReadOnlyList<CustomerDocumentSection> Build(Quotation quotation, QuotationLayout layout)
    {
        ArgumentNullException.ThrowIfNull(quotation);

        return layout switch
        {
            QuotationLayout.PerFraction => PerFraction(quotation),
            QuotationLayout.ByWasteStream => ByWasteStream(quotation),
            QuotationLayout.Sections => Sections(quotation),
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "Unknown quotation layout."),
        };
    }

    /// <summary>Each fraction with its containers (and where they stand) and their emptyings right below it.</summary>
    private static List<CustomerDocumentSection> PerFraction(Quotation quotation) =>
    [
        .. quotation.Fractions.Select(fraction =>
        {
            List<CustomerDocumentRow> rows = [FractionRow(fraction)];
            if (fraction.Container is { } container)
            {
                rows.Add(ContainerRow(container, Placement(container)));
            }

            if (fraction.Transport is { } transport)
            {
                rows.Add(TransportRow(transport, TransportNote(fraction)));
            }

            return new CustomerDocumentSection(fraction.Description, rows, rows.Sum(r => r.Amount));
        }),
    ];

    /// <summary>
    /// Fractions grouped by waste stream; the containers summed per size and the emptyings per service, so a
    /// quotation with many lines stays short.
    /// </summary>
    private static List<CustomerDocumentSection> ByWasteStream(Quotation quotation) =>
    [
        .. quotation.Fractions
            .GroupBy(f => f.WasteStream)
            .OrderBy(g => g.Key?.Number ?? int.MaxValue)
            .Select(group =>
            {
                List<CustomerDocumentRow> rows = [.. group.Select(FractionRow)];
                rows.AddRange(group
                    .Where(f => f.Container is not null)
                    .GroupBy(f => (f.Container!.ItemNumber, f.Container.Description))
                    .Select(g => Summed(
                        CustomerDocumentRowKind.Container,
                        g.Key.ItemNumber,
                        g.Key.Description,
                        JoinedOrNull(g.Select(f => f.Container!.Placement), "Placering: "),
                        [.. g.Select(f => ContainerRow(f.Container!, null))])));
                rows.AddRange(group
                    .Where(f => f.Transport is not null)
                    .GroupBy(f => (f.Transport!.ItemNumber, f.Transport.Description))
                    .Select(g => Summed(
                        CustomerDocumentRowKind.Transport,
                        g.Key.ItemNumber,
                        g.Key.Description,
                        JoinedOrNull(g.Select(f => PickupText(f.Pickup)), string.Empty),
                        [.. g.Select(f => TransportRow(f.Transport!, null))])));
                return new CustomerDocumentSection(group.Key?.Name ?? OtherWasteStreams, rows, rows.Sum(r => r.Amount));
            }),
    ];

    /// <summary>One table each for fractions, containers and transport, as in the workbook's price appendix.</summary>
    private static List<CustomerDocumentSection> Sections(Quotation quotation)
    {
        List<CustomerDocumentSection> sections =
            [new("Affaldsfraktioner og mængder", [.. quotation.Fractions.Select(FractionRow)])];

        var containers = quotation.Fractions
            .Where(f => f.Container is not null)
            .Select(f => ContainerRow(f.Container!, JoinedOrNull([$"Til {f.Description}", Placement(f.Container!) ?? string.Empty], string.Empty)))
            .ToList();
        if (containers.Count > 0)
        {
            sections.Add(new("Materiel", containers));
        }

        var transports = quotation.Fractions
            .Where(f => f.Transport is not null)
            .Select(f => TransportRow(f.Transport!, $"Til {f.Description} · {TransportNote(f)}"))
            .ToList();
        if (transports.Count > 0)
        {
            sections.Add(new("Transport", transports));
        }

        return sections;
    }

    private static CustomerDocumentRow FractionRow(QuotedFraction fraction) => new(
        CustomerDocumentRowKind.Fraction,
        fraction.ItemNumber,
        fraction.Description,
        fraction.Delivery == DeliveryMethod.CustomerDelivers ? "I leverer selv til Stena" : null,
        fraction.AnnualVolumeKg,
        "kg",
        fraction.CustomerPricePerKg,
        "kr./kg",
        fraction.ToFractionLine().Revenue);

    private static CustomerDocumentRow ContainerRow(QuotedContainer container, string? note) => new(
        CustomerDocumentRowKind.Container,
        container.ItemNumber,
        container.Description,
        note,
        container.Count,
        "stk.",
        container.CustomerRentPerMonth,
        "kr./stk./md.",
        container.ToContainerLine().AnnualRent);

    private static CustomerDocumentRow TransportRow(QuotedTransport transport, string? note) => new(
        CustomerDocumentRowKind.Transport,
        transport.ItemNumber,
        transport.Description,
        note,
        transport.TripsPerYear,
        "kørsler",
        transport.CustomerPricePerTrip,
        "kr./kørsel",
        transport.ToTransportLine().Revenue);

    /// <summary>Several rows of the same item as one: quantities and amounts summed, the price only if it is the same.</summary>
    private static CustomerDocumentRow Summed(
        CustomerDocumentRowKind kind, string itemNumber, string text, string? note, IReadOnlyList<CustomerDocumentRow> rows) =>
        rows[0] with
        {
            Kind = kind,
            ItemNumber = itemNumber,
            Text = text,
            Note = note,
            Quantity = rows.Sum(r => r.Quantity),
            UnitPrice = rows.Select(r => r.UnitPrice).Distinct().Count() == 1 ? rows[0].UnitPrice : null,
            Amount = rows.Sum(r => r.Amount),
        };

    private static string? Placement(QuotedContainer container) =>
        string.IsNullOrWhiteSpace(container.Placement) ? null : $"Placering: {container.Placement}";

    private static string TransportNote(QuotedFraction fraction) =>
        fraction.ExternalReceiver is { } receiver
            ? $"{PickupText(fraction.Pickup)} · køres til {receiver.Name}"
            : PickupText(fraction.Pickup);

    private static string? JoinedOrNull(IEnumerable<string> parts, string prefix)
    {
        var distinct = parts.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList();
        return distinct.Count == 0 ? null : prefix + string.Join(" · ", distinct);
    }
}
