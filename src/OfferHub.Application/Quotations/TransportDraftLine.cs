using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>
/// A transport line being edited on a quotation. Prices follow the workbook: negative = the customer pays.
/// </summary>
public sealed class TransportDraftLine
{
    public string Description { get; set; } = string.Empty;

    public decimal TripsPerYear { get; set; }

    public decimal CustomerPricePerTrip { get; set; }

    public decimal CostPricePerTrip { get; set; }

    internal TransportLine ToTransportLine() =>
        new(Description, TripsPerYear, CustomerPricePerTrip, CostPricePerTrip);
}
