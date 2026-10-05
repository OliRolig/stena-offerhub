namespace OfferHub.Domain.Quotations;

/// <summary>
/// Internal costs for one fraction ("Omkostninger pr. fraktion" section of the calculation workbook).
/// </summary>
/// <remarks>
/// Internal transport and handling costs only apply when the material is received at a branch
/// that differs from the terminal where it ends up.
/// </remarks>
/// <param name="VolumeKg">Volume of the fraction in kg.</param>
/// <param name="BranchCode">Branch that receives the material, or null if none.</param>
/// <param name="TerminalCode">Terminal where the material ends up.</param>
/// <param name="InternalTransportPricePerTon">
/// Latest internal transport price per ton between branch and terminal, or null if no price is known
/// (the workbook then shows "Spørg filial", i.e. "ask the branch").
/// </param>
public sealed record FractionCostLine(
    decimal VolumeKg,
    string? BranchCode,
    string? TerminalCode,
    decimal? InternalTransportPricePerTon)
{
    /// <summary>Handling cost per kg, hardcoded in the workbook formula.</summary>
    public const decimal HandlingCostPerKgBetweenSites = -0.08m;

    private const decimal KgPerTon = 1000m;

    // Excel compares text case-insensitively and treats an empty cell as "".
    private bool IsSameSite =>
        string.Equals(BranchCode ?? string.Empty, TerminalCode ?? string.Empty, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Workbook column "Intern transport pr. kg.": 0 at the same site, otherwise −(price per ton / 1000).
    /// Null when the price is unknown.
    /// </summary>
    public decimal? InternalTransportPerKg => IsSameSite ? 0m : -InternalTransportPricePerTon / KgPerTon;

    /// <summary>Workbook column "Total IT": an unknown price counts as 0, as in the workbook's IFERROR.</summary>
    public decimal InternalTransportTotal => (InternalTransportPerKg ?? 0m) * VolumeKg;

    /// <summary>Workbook column "Håndteringsomkostninger".</summary>
    public decimal HandlingCostPerKg => IsSameSite ? 0m : HandlingCostPerKgBetweenSites;

    /// <summary>Workbook column "Total HO".</summary>
    public decimal HandlingCostTotal => HandlingCostPerKg * VolumeKg;
}
