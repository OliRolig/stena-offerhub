namespace OfferHub.Domain.Quotations;

/// <summary>
/// All calculation lines of a quotation, grouped as in the calculation workbook.
/// </summary>
public sealed record QuotationLines
{
    public IReadOnlyList<FractionLine> Fractions { get; init; } = [];

    public IReadOnlyList<FeeLine> Fees { get; init; } = [];

    public IReadOnlyList<TransportLine> Transports { get; init; } = [];

    public IReadOnlyList<ContainerLine> Containers { get; init; } = [];

    public IReadOnlyList<FractionCostLine> FractionCosts { get; init; } = [];
}
