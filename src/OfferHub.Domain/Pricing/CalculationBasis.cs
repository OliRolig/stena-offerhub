namespace OfferHub.Domain.Pricing;

/// <summary>
/// Which of Stena's cost prices a quotation is calculated on ("Beregningsgrundlag" in the quotation workbook).
/// </summary>
public enum CalculationBasis
{
    /// <summary>The material ends up at a terminal ("Terminalpris").</summary>
    TerminalPrice,

    /// <summary>The material ends up at a branch ("Filialpris").</summary>
    BranchPrice,
}
