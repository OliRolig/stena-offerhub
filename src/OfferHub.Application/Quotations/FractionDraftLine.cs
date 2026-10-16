using OfferHub.Domain.Containers;
using OfferHub.Domain.Quotations;
using OfferHub.Domain.Transport;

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

    /// <summary>The largest containers there is room for at the customer; limits the container suggestions.</summary>
    public ContainerSizeClass LargestContainerSize { get; set; } = ContainerSizeClass.Maxi;

    /// <summary>The containers placed at the customer for this fraction.</summary>
    public ContainerDraftLine Container { get; } = new();

    /// <summary>The transport of this fraction to the receiving branch.</summary>
    public TransportDraftLine Transport { get; } = new();

    /// <summary>Code of the branch receiving the fraction; the nearest branch by default.</summary>
    public string? ReceivingBranchCode { get; set; }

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

    /// <summary>
    /// Container setups for the fraction, cheapest per year (rent plus emptyings) first; empty until volume and
    /// density are known. Sizes without a standard emptying service are left out.
    /// </summary>
    /// <remarks>
    /// The emptying cost uses this line's distance and the pickup address' zone. While they are unknown, the
    /// cheapest variant of the service is used, so the comparison is an estimate (<see cref="IsEmptyingCostEstimated"/>).
    /// </remarks>
    public IReadOnlyList<ContainerSuggestion> SuggestContainers(
        IReadOnlyList<ContainerType> containers, TransportTariff tariff, int? postalCode)
    {
        ArgumentNullException.ThrowIfNull(containers);
        ArgumentNullException.ThrowIfNull(tariff);

        var roomFor = containers.Where(c => c.GetSizeClass() <= LargestContainerSize).ToList();
        return ContainerAdvisor.Rank(AnnualVolumeKg, DensityKgPerLiter, Pickup, roomFor, EmptyingCost);

        decimal? EmptyingCost(ContainerType container)
        {
            if (TransportAdvisor.Suggest(container, tariff) is not { } transport)
            {
                return null;
            }

            var zone = postalCode is { } code ? tariff.FindZone(transport.Category, code) : null;
            var service = tariff.Select(transport.Category, transport.ServiceName, Transport.DistanceKm, zone)
                ?? tariff.GetVariants(transport.Category, transport.ServiceName).MinBy(v => Math.Abs(v.CostPricePerTrip));
            return service is null ? null : Math.Abs(service.CostPricePerTrip);
        }
    }

    /// <summary>True while the container comparison uses estimated emptying prices (no distance or postal code yet).</summary>
    public bool IsEmptyingCostEstimated(int? postalCode) => Transport.DistanceKm is null || postalCode is null;

    /// <summary>
    /// Uses a container suggestion: selects the container size, count and the vehicle that empties it, and sets the
    /// trips per year to the expected emptyings.
    /// </summary>
    public void ApplyContainerSuggestion(ContainerSuggestion suggestion, TransportTariff tariff, int? postalCode)
    {
        ArgumentNullException.ThrowIfNull(suggestion);

        SelectContainerType(suggestion.Container, tariff, postalCode);
        Container.Count = suggestion.Count;
        // Every container is emptied at every emptying, as in the comparison.
        Transport.TripsPerYear = suggestion.EmptyingsPerYear * suggestion.Count;
    }

    /// <summary>
    /// Selects the container and the vehicle that empties it (<see cref="TransportAdvisor"/>). Without a suggestion,
    /// an earlier automatic choice is removed, but a transport the sales representative chose is kept.
    /// </summary>
    public void SelectContainerType(ContainerType? type, TransportTariff tariff, int? postalCode)
    {
        ArgumentNullException.ThrowIfNull(tariff);

        Container.SelectType(type);
        if (type is not null && TransportAdvisor.Suggest(type, tariff) is { } transport)
        {
            Transport.ApplySuggestion(transport, tariff, postalCode);
        }
        else if (Transport.SuggestionReason is not null)
        {
            Transport.SelectCategory(null, tariff, postalCode);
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

    internal QuotedFraction ToQuotedFraction() => new()
    {
        ItemNumber = ItemNumber,
        Description = Description,
        AnnualVolumeKg = AnnualVolumeKg,
        CustomerPricePerKg = CustomerPricePerKg,
        CostPricePerKg = CostPricePerKg,
        SuggestedCustomerPricePerKg = SuggestedCustomerPricePerKg,
        PriceListVersionId = PriceListVersionId,
        IsMovedBetweenSites = IsMovedBetweenSites,
        InternalTransportPricePerTon = IsMovedBetweenSites ? InternalTransportPricePerTon : null,
        ReceivingBranchCode = ReceivingBranchCode,
        Container = Container.IsSelected ? Container.ToQuotedContainer() : null,
        Transport = Transport.IsSelected ? Transport.ToQuotedTransport() : null,
    };

    internal FractionCostLine ToFractionCostLine() =>
        IsMovedBetweenSites
            ? new FractionCostLine(AnnualVolumeKg, BranchSite, TerminalSite, InternalTransportPricePerTon)
            : new FractionCostLine(AnnualVolumeKg, null, null, null);
}
