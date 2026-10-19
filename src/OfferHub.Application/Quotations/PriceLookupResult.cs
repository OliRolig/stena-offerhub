using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Quotations;

/// <summary>
/// The prices to pre-fill on a quotation line, and the price version they come from.
/// </summary>
/// <param name="PriceListNumber">The price list that applied.</param>
/// <param name="PriceListVersionId">Version to store on the quotation for traceability.</param>
/// <param name="ValidFrom">First date of the version.</param>
/// <param name="ItemNumber">Fraction item number.</param>
/// <param name="Description">Fraction description.</param>
/// <param name="CustomerPricePerKg">Customer price for the segment, or null if the price list has none.</param>
/// <param name="CostPricePerKg">Stena's terminal or branch price per kg.</param>
/// <param name="WasteStream">The waste stream the fraction belongs to, or null if unknown.</param>
public sealed record PriceLookupResult(
    int PriceListNumber,
    Guid PriceListVersionId,
    DateOnly ValidFrom,
    string ItemNumber,
    string Description,
    decimal? CustomerPricePerKg,
    decimal CostPricePerKg,
    WasteStream? WasteStream = null);
