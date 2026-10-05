using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Quotations;

/// <summary>
/// What a sales representative knows when looking up the price of a fraction for a quotation.
/// </summary>
/// <param name="AssignedPriceListNumbers">Price lists on the customer; may be empty for a new customer.</param>
/// <param name="ItemNumber">Fraction item number.</param>
/// <param name="Segment">Customer segment.</param>
/// <param name="Basis">Whether to use Stena's terminal or branch price.</param>
/// <param name="QuotationDate">Date of the quotation; decides which price version applies.</param>
public sealed record PriceLookupRequest(
    IReadOnlyCollection<int> AssignedPriceListNumbers,
    string ItemNumber,
    CustomerSegment Segment,
    CalculationBasis Basis,
    DateOnly QuotationDate);
