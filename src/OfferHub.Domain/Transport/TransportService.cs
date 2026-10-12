namespace OfferHub.Domain.Transport;

/// <summary>
/// A transport item number from Stena's catalogue, e.g. 834140 "Ophaler FV byt/tøm - 40 Km".
/// </summary>
/// <remarks>
/// Many services come in variants that differ only by distance band or zone. The variants share
/// <see cref="ServiceName"/>, so the sales representative picks the service and the variant follows from
/// the customer's address. Prices follow the workbook: negative = the customer pays Stena.
/// </remarks>
/// <param name="ItemNumber">Transport item number.</param>
/// <param name="Description">Description as in the catalogue.</param>
/// <param name="Category">Transport category.</param>
/// <param name="ServiceName">The service without distance band or zone, e.g. "Ophaler FV byt/tøm".</param>
/// <param name="DistanceKm">Upper limit of the distance band in km, or null if the price does not depend on distance.</param>
/// <param name="Zone">Postal-code zone, or null if the price does not depend on the zone.</param>
/// <param name="CostPricePerTrip">Stena's cost per trip.</param>
/// <param name="CustomerPricePerTrip">Suggested customer price per trip.</param>
public sealed record TransportService(
    string ItemNumber,
    string Description,
    TransportCategory Category,
    string ServiceName,
    int? DistanceKm,
    int? Zone,
    decimal CostPricePerTrip,
    decimal CustomerPricePerTrip);
