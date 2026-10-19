namespace OfferHub.Application.Quotations;

/// <summary>
/// Fills quotation draft lines with prices from the applicable price list.
/// </summary>
public sealed class QuotationDraftPricing(PriceLookup priceLookup)
{
    /// <summary>Looks up and applies the price for one fraction line.</summary>
    public async Task ApplyPriceAsync(QuotationDraft draft, FractionDraftLine line, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(line);

        if (string.IsNullOrWhiteSpace(line.ItemNumber))
        {
            return;
        }

        var request = new PriceLookupRequest(
            draft.AssignedPriceListNumbers, line.ItemNumber, draft.Segment, draft.Basis, draft.QuotationDate);
        line.ApplyPrice(await priceLookup.FindPriceAsync(request, cancellationToken));
    }

    /// <summary>
    /// Adds a priced line for each fraction, with the guideline density for its container suggestion, e.g. when
    /// several fractions of a waste stream are chosen at once.
    /// </summary>
    public async Task<IReadOnlyList<FractionDraftLine>> AddFractionsAsync(
        QuotationDraft draft, IEnumerable<FractionOption> fractions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(fractions);

        var lines = draft.AddFractions(fractions);
        foreach (var line in lines)
        {
            await ApplyPriceAsync(draft, line, cancellationToken);
            line.ApplyDensityKeyFigure();
        }

        return lines;
    }

    /// <summary>
    /// Re-applies prices to all lines, e.g. after the segment, price lists or date changed.
    /// Manually adjusted customer prices are kept.
    /// </summary>
    public async Task RefreshPricesAsync(QuotationDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        foreach (var line in draft.Fractions)
        {
            await ApplyPriceAsync(draft, line, cancellationToken);
        }
    }
}
