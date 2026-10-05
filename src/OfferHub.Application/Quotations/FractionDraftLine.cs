using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>
/// A fraction line being edited on a quotation. Prices are pre-filled from the price list
/// but the sales representative can adjust the customer price.
/// </summary>
public sealed class FractionDraftLine
{
    private const string BranchSite = "Branch";
    private const string TerminalSite = "Terminal";

    public string ItemNumber { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal AnnualVolumeKg { get; set; }

    public decimal CustomerPricePerKg { get; set; }

    /// <summary>Stena's terminal or branch price from the price list.</summary>
    public decimal CostPricePerKg { get; set; }

    /// <summary>Customer price suggested by the price list, or null if it has none for the segment.</summary>
    public decimal? SuggestedCustomerPricePerKg { get; private set; }

    /// <summary>The price list version the prices come from, or null if no price was found.</summary>
    public Guid? PriceListVersionId { get; private set; }

    /// <summary>True when an item is selected but the price list has no price for it.</summary>
    public bool IsPriceMissing { get; private set; }

    /// <summary>The material is received at a branch and moved to a different terminal.</summary>
    public bool IsMovedBetweenSites { get; set; }

    /// <summary>Internal transport price per ton between branch and terminal, if known.</summary>
    public decimal? InternalTransportPricePerTon { get; set; }

    public bool IsPriceAdjusted =>
        SuggestedCustomerPricePerKg is { } suggested && CustomerPricePerKg != suggested;

    /// <summary>
    /// Applies prices from the price list. A manually adjusted customer price is kept.
    /// </summary>
    public void ApplyPrice(PriceLookupResult? price)
    {
        if (price is null)
        {
            SuggestedCustomerPricePerKg = null;
            PriceListVersionId = null;
            IsPriceMissing = true;
            return;
        }

        var keepAdjustedPrice = IsPriceAdjusted;
        Description = price.Description;
        CostPricePerKg = price.CostPricePerKg;
        SuggestedCustomerPricePerKg = price.CustomerPricePerKg;
        PriceListVersionId = price.PriceListVersionId;
        IsPriceMissing = false;
        if (!keepAdjustedPrice && price.CustomerPricePerKg is { } suggested)
        {
            CustomerPricePerKg = suggested;
        }
    }

    /// <summary>Sets the customer price back to the price list's suggestion.</summary>
    public void ResetToSuggestedPrice()
    {
        if (SuggestedCustomerPricePerKg is { } suggested)
        {
            CustomerPricePerKg = suggested;
        }
    }

    internal FractionLine ToFractionLine() =>
        new(Description, AnnualVolumeKg, CustomerPricePerKg, CostPricePerKg);

    internal FractionCostLine ToFractionCostLine() =>
        IsMovedBetweenSites
            ? new FractionCostLine(AnnualVolumeKg, BranchSite, TerminalSite, InternalTransportPricePerTon)
            : new FractionCostLine(AnnualVolumeKg, null, null, null);
}
