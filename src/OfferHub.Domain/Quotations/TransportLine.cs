namespace OfferHub.Domain.Quotations;

/// <summary>
/// A transport service on a quotation ("Transport" section of the calculation workbook).
/// </summary>
/// <remarks>
/// Prices follow the workbook's sign convention: an amount the customer pays Stena is negative,
/// and so is the cost Stena pays the hauler.
/// </remarks>
/// <param name="Description">Transport description, e.g. vehicle type and distance.</param>
/// <param name="TripsPerYear">Number of transports per year.</param>
/// <param name="CustomerPricePerTrip">Price charged to the customer per transport.</param>
/// <param name="CostPricePerTrip">Stena's cost/terminal price per transport.</param>
public sealed record TransportLine(
    string Description,
    decimal TripsPerYear,
    decimal CustomerPricePerTrip,
    decimal CostPricePerTrip)
{
    /// <summary>Workbook column "Omsætning": customer price × trips.</summary>
    public decimal Revenue => CustomerPricePerTrip * TripsPerYear;

    /// <summary>Workbook column "Fortjeneste": (cost price × trips) − revenue.</summary>
    public decimal Profit => (CostPricePerTrip * TripsPerYear) - Revenue;
}
