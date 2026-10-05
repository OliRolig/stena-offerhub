namespace OfferHub.Domain.Quotations;

/// <summary>
/// A waste fraction on a quotation ("Fraktioner" section of the calculation workbook).
/// </summary>
/// <remarks>
/// Prices follow the workbook's sign convention: positive when Stena pays the customer for the material,
/// negative when the customer pays Stena to take it.
/// </remarks>
/// <param name="Description">Fraction description.</param>
/// <param name="AnnualVolumeKg">Expected volume per year in kg.</param>
/// <param name="CustomerPricePerKg">Price agreed with the customer per kg.</param>
/// <param name="TerminalPricePerKg">Stena's terminal (or branch) price per kg; includes production costs.</param>
public sealed record FractionLine(
    string Description,
    decimal AnnualVolumeKg,
    decimal CustomerPricePerKg,
    decimal TerminalPricePerKg)
{
    /// <summary>Workbook column "Omsætning": customer price × volume.</summary>
    public decimal Revenue => CustomerPricePerKg * AnnualVolumeKg;

    /// <summary>Workbook column "BV1": (terminal price × volume) − revenue.</summary>
    public decimal Bv1 => (TerminalPricePerKg * AnnualVolumeKg) - Revenue;
}
