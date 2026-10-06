using OfferHub.Domain.Containers;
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

    /// <summary>The waste stream chosen before the fraction, which narrows the list of fractions.</summary>
    public int? WasteStreamNumber { get; set; }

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

    /// <summary>How often the fraction's containers are emptied.</summary>
    public PickupFrequency Pickup { get; set; } = PickupFrequency.OnDemand;

    /// <summary>Bulk density used for the container suggestion; pre-filled from a key figure, can be edited.</summary>
    public decimal? DensityKgPerLiter { get; set; }

    /// <summary>The key figure the density was pre-filled from, or null if there is none for the fraction.</summary>
    public DensityKeyFigure? DensityKeyFigure { get; private set; }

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

    /// <summary>
    /// Removes the selected fraction and its prices, e.g. when another waste stream is chosen.
    /// Volume and site settings are kept.
    /// </summary>
    public void ClearFraction()
    {
        ItemNumber = string.Empty;
        Description = string.Empty;
        CustomerPricePerKg = 0m;
        CostPricePerKg = 0m;
        SuggestedCustomerPricePerKg = null;
        PriceListVersionId = null;
        IsPriceMissing = false;
        DensityKeyFigure = null;
        DensityKgPerLiter = null;
    }

    /// <summary>Pre-fills the bulk density from the key figures for the selected fraction.</summary>
    public void ApplyDensityKeyFigure()
    {
        DensityKeyFigure = DensityKeyFigures.Find(WasteStreamNumber, Description);
        DensityKgPerLiter = DensityKeyFigure?.KgPerLiter;
    }

    /// <summary>Suggests containers from volume, density and pickup frequency; null until both are known.</summary>
    public ContainerSuggestion? SuggestContainers(IReadOnlyList<ContainerType> containers) =>
        ContainerAdvisor.Suggest(AnnualVolumeKg, DensityKgPerLiter, Pickup, containers);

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
