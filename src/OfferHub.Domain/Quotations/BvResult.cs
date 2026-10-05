namespace OfferHub.Domain.Quotations;

/// <summary>
/// Result of a BV calculation ("Resultat af beregning" in the calculation workbook). Amounts are DKK per year.
/// </summary>
/// <param name="TotalVolumeTons">Total fraction volume in tons.</param>
/// <param name="NumericRevenue">Sum of absolute revenues ("Numerisk omsætning").</param>
/// <param name="Bv1">Gross value 1 ("BV1 samlet").</param>
/// <param name="Bv2">Gross value 2 ("BV2 (Lime)").</param>
/// <param name="Bv3">Gross value 3 ("BV3 (Lime)").</param>
public sealed record BvResult(
    decimal TotalVolumeTons,
    decimal NumericRevenue,
    decimal Bv1,
    decimal Bv2,
    decimal Bv3)
{
    /// <summary>BV1 per ton; null when there is no volume (the workbook shows #DIV/0!).</summary>
    public decimal? Bv1PerTon => PerTon(Bv1);

    /// <summary>BV2 per ton; null when there is no volume.</summary>
    public decimal? Bv2PerTon => PerTon(Bv2);

    /// <summary>BV3 per ton; null when there is no volume.</summary>
    public decimal? Bv3PerTon => PerTon(Bv3);

    private decimal? PerTon(decimal value) => TotalVolumeTons == 0m ? null : value / TotalVolumeTons;
}
