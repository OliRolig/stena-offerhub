namespace OfferHub.Domain.Quotations;

/// <summary>
/// A rented container on a quotation ("Containere" section of the calculation workbook).
/// </summary>
/// <remarks>
/// Prices follow the workbook's sign convention: rent the customer pays Stena is negative,
/// and so is Stena's own cost.
/// </remarks>
/// <param name="Description">Container description.</param>
/// <param name="Count">Number of containers.</param>
/// <param name="CustomerRentPerMonth">Monthly rent per container charged to the customer.</param>
/// <param name="CostPerMonth">Stena's cost/terminal price per container per month.</param>
public sealed record ContainerLine(
    string Description,
    decimal Count,
    decimal CustomerRentPerMonth,
    decimal CostPerMonth)
{
    private const int MonthsPerYear = 12;

    /// <summary>Workbook column "Leje pr. år samlet": rent × count × 12.</summary>
    public decimal AnnualRent => CustomerRentPerMonth * Count * MonthsPerYear;

    /// <summary>Workbook column "Fortjeneste": (cost × 12 × count) − annual rent.</summary>
    public decimal Profit => (CostPerMonth * MonthsPerYear * Count) - AnnualRent;
}
