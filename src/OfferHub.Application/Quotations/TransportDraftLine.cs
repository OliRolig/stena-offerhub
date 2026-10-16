using OfferHub.Domain.Quotations;
using OfferHub.Domain.Transport;

namespace OfferHub.Application.Quotations;

/// <summary>
/// The transport of one fraction on a quotation. The sales representative picks a category and a service; the item
/// number follows from the distance (distance bands) or the postal-code zone. Prices follow the workbook:
/// negative = the customer pays.
/// </summary>
public sealed class TransportDraftLine
{
    /// <summary>The transport category, or null for no transport (e.g. the customer delivers).</summary>
    public TransportCategory? Category { get; private set; }

    /// <summary>The service without distance band or zone, e.g. "Ophaler FV byt/tøm".</summary>
    public string ServiceName { get; private set; } = string.Empty;

    /// <summary>One-way distance to the receiving branch; picks the distance band.</summary>
    public decimal? DistanceKm { get; set; }

    /// <summary>Postal-code zone of the pickup address; picks the item for zone-priced services.</summary>
    public int? Zone { get; set; }

    public decimal TripsPerYear { get; set; }

    public decimal CustomerPricePerTrip { get; set; }

    public decimal CostPricePerTrip { get; private set; }

    /// <summary>The selected transport item number, or empty if the service is not chosen or cannot be priced yet.</summary>
    public string ItemNumber { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    /// <summary>The tariff's customer price for the selected item, or null if no item is selected.</summary>
    public decimal? SuggestedCustomerPricePerTrip { get; private set; }

    public bool IsSelected => !string.IsNullOrEmpty(ItemNumber);

    public bool IsPriceAdjusted =>
        SuggestedCustomerPricePerTrip is { } suggested && CustomerPricePerTrip != suggested;

    /// <summary>
    /// Why category and service were chosen automatically from the container, or null once the sales representative
    /// has chosen them.
    /// </summary>
    public string? SuggestionReason { get; private set; }

    /// <summary>Chooses another category; the service must then be chosen again.</summary>
    public void SelectCategory(TransportCategory? category, TransportTariff tariff, int? postalCode)
    {
        SetCategory(category, tariff, postalCode);
        SuggestionReason = null;
        ApplyTariff(tariff);
    }

    public void SelectService(string serviceName, TransportTariff tariff)
    {
        ServiceName = serviceName ?? string.Empty;
        SuggestionReason = null;
        ApplyTariff(tariff);
    }

    /// <summary>Uses the vehicle and service suggested for the container; trips per year are kept.</summary>
    public void ApplySuggestion(TransportSuggestion suggestion, TransportTariff tariff, int? postalCode)
    {
        ArgumentNullException.ThrowIfNull(suggestion);

        SetCategory(suggestion.Category, tariff, postalCode);
        ServiceName = suggestion.ServiceName;
        SuggestionReason = suggestion.Reason;
        ApplyTariff(tariff);
    }

    private void SetCategory(TransportCategory? category, TransportTariff tariff, int? postalCode)
    {
        ArgumentNullException.ThrowIfNull(tariff);

        Category = category;
        ServiceName = string.Empty;
        Zone = category is { } c && postalCode is { } code ? tariff.FindZone(c, code) : null;
    }

    /// <summary>Uses the pickup address' postal code for the zone, e.g. after the address changed.</summary>
    public void ApplyPostalCode(int? postalCode, TransportTariff tariff)
    {
        ArgumentNullException.ThrowIfNull(tariff);

        if (Category is { } category && postalCode is { } code)
        {
            Zone = tariff.FindZone(category, code);
        }

        ApplyTariff(tariff);
    }

    /// <summary>
    /// Picks the item number from service, distance and zone. When the item changes, the customer price is set to the
    /// tariff's price; when it stays the same, a manually adjusted customer price is kept.
    /// </summary>
    public void ApplyTariff(TransportTariff tariff)
    {
        ArgumentNullException.ThrowIfNull(tariff);

        var service = Category is { } category && ServiceName.Length > 0
            ? tariff.Select(category, ServiceName, DistanceKm, Zone)
            : null;
        if (service is null)
        {
            ItemNumber = string.Empty;
            Description = string.Empty;
            CostPricePerTrip = 0m;
            CustomerPricePerTrip = 0m;
            SuggestedCustomerPricePerTrip = null;
            return;
        }

        var keepAdjustedPrice = service.ItemNumber == ItemNumber && IsPriceAdjusted;
        ItemNumber = service.ItemNumber;
        Description = service.Description;
        CostPricePerTrip = service.CostPricePerTrip;
        SuggestedCustomerPricePerTrip = service.CustomerPricePerTrip;
        if (!keepAdjustedPrice)
        {
            CustomerPricePerTrip = service.CustomerPricePerTrip;
        }
    }

    public void ResetToSuggestedPrice()
    {
        if (SuggestedCustomerPricePerTrip is { } suggested)
        {
            CustomerPricePerTrip = suggested;
        }
    }

    internal TransportLine ToTransportLine() =>
        new(Description, TripsPerYear, CustomerPricePerTrip, CostPricePerTrip);

    internal QuotedTransport ToQuotedTransport() =>
        new(ItemNumber, Description, TripsPerYear, CustomerPricePerTrip, CostPricePerTrip, SuggestedCustomerPricePerTrip, DistanceKm);
}
