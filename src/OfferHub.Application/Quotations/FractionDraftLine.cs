using OfferHub.Domain.Containers;
using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;
using OfferHub.Domain.Sites;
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

    /// <summary>The waste stream of the selected fraction, from the price list; null until a price is found.</summary>
    public WasteStream? WasteStream { get; private set; }

    public decimal AnnualVolumeKg { get; set; }

    public decimal CustomerPricePerKg { get; set; }

    /// <summary>Stena's terminal or branch price from the price list.</summary>
    public decimal CostPricePerKg { get; set; }

    /// <summary>Customer price suggested by the price list, or null if it has none for the segment.</summary>
    public decimal? SuggestedCustomerPricePerKg { get; private set; }

    /// <summary>The price list version the prices come from, or null if no price was found.</summary>
    public Guid? PriceListVersionId { get; private set; }

    /// <summary>The number of the price list the prices come from, or null if no price was found.</summary>
    public int? PriceListNumber { get; private set; }

    /// <summary>True when an item is selected but the price list has no price for it.</summary>
    public bool IsPriceMissing { get; private set; }

    /// <summary>The material is received at a branch and moved to a different terminal.</summary>
    public bool IsMovedBetweenSites { get; set; }

    /// <summary>Internal transport price per ton between branch and terminal, if known.</summary>
    public decimal? InternalTransportPricePerTon { get; set; }

    /// <summary>How the fraction gets to Stena; Stena collects unless the customer delivers in a special case.</summary>
    public DeliveryMethod Delivery { get; private set; } = DeliveryMethod.StenaCollects;

    /// <summary>How often the fraction's containers are emptied: on a fixed plan or on demand.</summary>
    public PickupFrequency Pickup { get; set; } = PickupFrequency.OnDemand;

    /// <summary>Bulk density used for the container suggestion; pre-filled from a guideline key figure, can be edited.</summary>
    public decimal? DensityKgPerLiter { get; set; }

    /// <summary>The key figure found for the fraction, or null if there is none.</summary>
    public DensityKeyFigure? DensityKeyFigure { get; private set; }

    /// <summary>True when the density in use is the key figure (not one entered by the sales representative).</summary>
    public bool IsDensityFromKeyFigure =>
        DensityKeyFigure is { } figure && DensityKgPerLiter == figure.KgPerLiter;

    /// <summary>The largest containers there is room for at the customer; limits the container suggestions.</summary>
    public ContainerSizeClass LargestContainerSize { get; set; } = ContainerSizeClass.Maxi;

    /// <summary>The containers placed at the customer for this fraction.</summary>
    public ContainerDraftLine Container { get; } = new();

    /// <summary>The transport of this fraction to the receiving branch or external receiver.</summary>
    public TransportDraftLine Transport { get; } = new();

    /// <summary>Code of the branch receiving the fraction; the nearest branch by default. Null for an external receiver.</summary>
    public string? ReceivingBranchCode { get; private set; }

    /// <summary>The external receiver the fraction is driven to instead of a branch, or null.</summary>
    public ExternalReceiver? ExternalReceiver { get; private set; }

    public bool IsPriceAdjusted =>
        SuggestedCustomerPricePerKg is { } suggested && CustomerPricePerKg != suggested;

    public bool HasFraction => !string.IsNullOrWhiteSpace(ItemNumber);

    /// <summary>Name shown in the overview and line header: the fraction and its item number.</summary>
    public string DisplayName => HasFraction ? $"{Description} ({ItemNumber})" : "Ny fraktion";

    /// <summary>True when Stena collects but no transport has been chosen yet.</summary>
    public bool IsTransportMissing => Delivery == DeliveryMethod.StenaCollects && !Transport.IsSelected;

    /// <summary>
    /// A line is complete when it has a fraction with a price and a volume, and its transport is chosen unless the
    /// customer delivers; shown in the overview, so many lines can be checked at a glance.
    /// </summary>
    public bool IsComplete => HasFraction && !IsPriceMissing && AnnualVolumeKg > 0 && !IsTransportMissing;

    /// <summary>True when the transport takes part in the calculation: Stena collects and a transport item is chosen.</summary>
    public bool HasTransport => Delivery == DeliveryMethod.StenaCollects && Transport.IsSelected;

    /// <summary>
    /// Applies prices from the price list. A manually adjusted customer price is kept.
    /// </summary>
    public void ApplyPrice(PriceLookupResult? price)
    {
        if (price is null)
        {
            SuggestedCustomerPricePerKg = null;
            PriceListVersionId = null;
            PriceListNumber = null;
            IsPriceMissing = true;
            return;
        }

        var keepAdjustedPrice = IsPriceAdjusted;
        Description = price.Description;
        WasteStream = price.WasteStream ?? WasteStream;
        WasteStreamNumber ??= price.WasteStream?.Number;
        CostPricePerKg = price.CostPricePerKg;
        SuggestedCustomerPricePerKg = price.CustomerPricePerKg;
        PriceListVersionId = price.PriceListVersionId;
        PriceListNumber = price.PriceListNumber;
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
        WasteStream = null;
        CustomerPricePerKg = 0m;
        CostPricePerKg = 0m;
        SuggestedCustomerPricePerKg = null;
        PriceListVersionId = null;
        PriceListNumber = null;
        IsPriceMissing = false;
        DensityKeyFigure = null;
        DensityKgPerLiter = null;
    }

    /// <summary>
    /// Finds the key figure for the selected fraction. Only a guideline figure is used straight away; an uncertain one
    /// is only offered (<see cref="UseDensityKeyFigure"/>), as the density of mixed fractions differs between customers.
    /// </summary>
    public void ApplyDensityKeyFigure()
    {
        DensityKeyFigure = DensityKeyFigures.Find(WasteStreamNumber, Description);
        DensityKgPerLiter = DensityKeyFigure is { IsGuideline: true } guideline ? guideline.KgPerLiter : null;
    }

    /// <summary>Uses the key figure as density, e.g. an uncertain one the sales representative accepts as a start.</summary>
    public void UseDensityKeyFigure()
    {
        if (DensityKeyFigure is { } figure)
        {
            DensityKgPerLiter = figure.KgPerLiter;
        }
    }

    /// <summary>
    /// Stena collects (default) or the customer delivers. A delivered fraction needs no transport, so its transport
    /// is removed; switching back to collection suggests the transport for the chosen container again.
    /// </summary>
    public void SetDelivery(DeliveryMethod delivery, IReadOnlyList<ContainerType> containerTypes, TransportTariff tariff, int? postalCode)
    {
        ArgumentNullException.ThrowIfNull(containerTypes);
        ArgumentNullException.ThrowIfNull(tariff);

        Delivery = delivery;
        if (delivery == DeliveryMethod.CustomerDelivers)
        {
            Transport.SelectCategory(null, tariff, postalCode);
            Transport.TripsPerYear = 0m;
        }
        else if (!Transport.IsSelected
            && containerTypes.FirstOrDefault(t => t.ItemNumber == Container.ItemNumber) is { } container
            && TransportAdvisor.Suggest(container, tariff) is { } transport)
        {
            Transport.ApplySuggestion(transport, tariff, postalCode);
        }
    }

    /// <summary>Sends the fraction to a Stena branch instead of an external receiver.</summary>
    internal void SendToBranch(string? branchCode)
    {
        ReceivingBranchCode = string.IsNullOrEmpty(branchCode) ? null : branchCode;
        ExternalReceiver = null;
    }

    /// <summary>Sends the fraction directly to an external receiver instead of a branch.</summary>
    internal void SendToExternalReceiver(ExternalReceiver receiver)
    {
        ReceivingBranchCode = null;
        ExternalReceiver = receiver;
    }

    /// <summary>
    /// Container setups for the fraction, cheapest per year (rent plus emptyings) first; empty until volume and
    /// density are known. Sizes without a standard emptying service are left out.
    /// </summary>
    /// <remarks>
    /// The emptying cost uses this line's distance and the pickup address' zone. While they are unknown, the
    /// cheapest variant of the service is used, so the comparison is an estimate (<see cref="IsEmptyingCostEstimated"/>).
    /// When the customer delivers, Stena empties nothing, so only the rent is compared.
    /// </remarks>
    public IReadOnlyList<ContainerSuggestion> SuggestContainers(
        IReadOnlyList<ContainerType> containers, TransportTariff tariff, int? postalCode)
    {
        ArgumentNullException.ThrowIfNull(containers);
        ArgumentNullException.ThrowIfNull(tariff);

        var roomFor = containers.Where(c => c.GetSizeClass() <= LargestContainerSize).ToList();
        return Delivery == DeliveryMethod.CustomerDelivers
            ? ContainerAdvisor.Rank(AnnualVolumeKg, DensityKgPerLiter, Pickup, roomFor)
            : ContainerAdvisor.Rank(AnnualVolumeKg, DensityKgPerLiter, Pickup, roomFor, EmptyingCost);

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
        if (Delivery == DeliveryMethod.StenaCollects)
        {
            // Every container is emptied at every emptying, as in the comparison.
            Transport.TripsPerYear = suggestion.EmptyingsPerYear * suggestion.Count;
        }
    }

    /// <summary>
    /// Selects the container and the vehicle that empties it (<see cref="TransportAdvisor"/>). Without a suggestion,
    /// an earlier automatic choice is removed, but a transport the sales representative chose is kept. When the
    /// customer delivers, no transport is chosen.
    /// </summary>
    public void SelectContainerType(ContainerType? type, TransportTariff tariff, int? postalCode)
    {
        ArgumentNullException.ThrowIfNull(tariff);

        Container.SelectType(type);
        if (Delivery == DeliveryMethod.CustomerDelivers)
        {
            return;
        }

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
        WasteStream = WasteStream,
        AnnualVolumeKg = AnnualVolumeKg,
        CustomerPricePerKg = CustomerPricePerKg,
        CostPricePerKg = CostPricePerKg,
        SuggestedCustomerPricePerKg = SuggestedCustomerPricePerKg,
        PriceListVersionId = PriceListVersionId,
        PriceListNumber = PriceListNumber,
        IsMovedBetweenSites = IsMovedBetweenSites,
        InternalTransportPricePerTon = IsMovedBetweenSites ? InternalTransportPricePerTon : null,
        Delivery = Delivery,
        ReceivingBranchCode = ReceivingBranchCode,
        ExternalReceiver = ExternalReceiver is { } receiver ? new QuotedReceiver(receiver.Name, receiver.Address) : null,
        Pickup = Pickup,
        Container = Container.IsSelected ? Container.ToQuotedContainer() : null,
        Transport = HasTransport ? Transport.ToQuotedTransport() : null,
    };

    internal FractionCostLine ToFractionCostLine() =>
        IsMovedBetweenSites
            ? new FractionCostLine(AnnualVolumeKg, BranchSite, TerminalSite, InternalTransportPricePerTon)
            : new FractionCostLine(AnnualVolumeKg, null, null, null);
}
