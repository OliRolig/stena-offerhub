namespace OfferHub.Domain.Quotations;

/// <summary>
/// A fee or processing charge on a quotation ("Gebyrer og oparbejdning" section of the calculation workbook).
/// </summary>
/// <remarks>
/// Unlike the other lines, the workbook enters fees as positive amounts paid by the customer,
/// and the whole fee counts as profit.
/// </remarks>
/// <param name="Description">Fee description.</param>
/// <param name="Quantity">Volume or count the fee applies to.</param>
/// <param name="CustomerPrice">Fee per unit.</param>
public sealed record FeeLine(
    string Description,
    decimal Quantity,
    decimal CustomerPrice)
{
    /// <summary>Workbook column "Omsætning": price × quantity.</summary>
    public decimal Revenue => CustomerPrice * Quantity;

    /// <summary>Workbook column "Fortjeneste": equal to the revenue.</summary>
    public decimal Profit => Revenue;
}
