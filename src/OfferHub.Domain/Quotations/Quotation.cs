using OfferHub.Domain.Pricing;

namespace OfferHub.Domain.Quotations;

/// <summary>
/// A saved quotation: a snapshot of the customer, the lines and the prices when it was saved, so it can be printed
/// and traced later even after the price lists have changed.
/// </summary>
/// <remarks>Prices follow the workbook's sign convention: negative = the customer pays Stena.</remarks>
public sealed record Quotation
{
    public required Guid Id { get; init; }

    /// <summary>Quotation number shown to the customer, e.g. "Tilbud nr. 12".</summary>
    public required int Number { get; init; }

    public required DateTimeOffset SavedAt { get; init; }

    public required DateOnly QuotationDate { get; init; }

    public required QuotationCustomer Customer { get; init; }

    /// <summary>The sales representative who prepared the quotation.</summary>
    public string PreparedBy { get; init; } = string.Empty;

    /// <summary>Comments, conditions and assumptions shown to the customer.</summary>
    public string Comments { get; init; } = string.Empty;

    public required CustomerSegment Segment { get; init; }

    public required CalculationBasis Basis { get; init; }

    public IReadOnlyList<QuotedFraction> Fractions { get; init; } = [];

    /// <summary>BV1/BV2/BV3 as calculated when the quotation was saved.</summary>
    public required BvResult Result { get; init; }

    /// <summary>The calculation lines, e.g. to recalculate BV.</summary>
    public QuotationLines ToQuotationLines() => new()
    {
        Fractions = [.. Fractions.Select(f => f.ToFractionLine())],
        Transports = [.. Fractions.Select(f => f.Transport).OfType<QuotedTransport>().Select(t => t.ToTransportLine())],
        Containers = [.. Fractions.Select(f => f.Container).OfType<QuotedContainer>().Select(c => c.ToContainerLine())],
        FractionCosts = [.. Fractions.Select(f => f.ToFractionCostLine())],
    };

    /// <summary>
    /// The customer's expected net amount per year for fractions, container rent and transport; negative = the
    /// customer pays Stena.
    /// </summary>
    public decimal CalculateCustomerAmountPerYear()
    {
        var lines = ToQuotationLines();
        return lines.Fractions.Sum(f => f.Revenue)
            + lines.Containers.Sum(c => c.AnnualRent)
            + lines.Transports.Sum(t => t.Revenue);
    }
}

/// <summary>The customer a quotation is made for.</summary>
public sealed record QuotationCustomer(string Name, string CvrNumber, string PickupAddress, int? PickupPostalCode);

/// <summary>A fraction on a saved quotation, with its containers and transport.</summary>
public sealed record QuotedFraction
{
    private const string BranchSite = "Branch";
    private const string TerminalSite = "Terminal";

    public required string ItemNumber { get; init; }

    public required string Description { get; init; }

    public required decimal AnnualVolumeKg { get; init; }

    public required decimal CustomerPricePerKg { get; init; }

    /// <summary>Stena's terminal or branch price.</summary>
    public required decimal CostPricePerKg { get; init; }

    /// <summary>The price list's customer price; differs from <see cref="CustomerPricePerKg"/> when adjusted.</summary>
    public decimal? SuggestedCustomerPricePerKg { get; init; }

    /// <summary>The price list version the prices came from.</summary>
    public Guid? PriceListVersionId { get; init; }

    public bool IsMovedBetweenSites { get; init; }

    public decimal? InternalTransportPricePerTon { get; init; }

    public string? ReceivingBranchCode { get; init; }

    public QuotedContainer? Container { get; init; }

    public QuotedTransport? Transport { get; init; }

    public bool IsPriceAdjusted =>
        SuggestedCustomerPricePerKg is { } suggested && CustomerPricePerKg != suggested;

    public FractionLine ToFractionLine() =>
        new(Description, AnnualVolumeKg, CustomerPricePerKg, CostPricePerKg);

    public FractionCostLine ToFractionCostLine() =>
        IsMovedBetweenSites
            ? new FractionCostLine(AnnualVolumeKg, BranchSite, TerminalSite, InternalTransportPricePerTon)
            : new FractionCostLine(AnnualVolumeKg, null, null, null);
}

/// <summary>The containers of a fraction on a saved quotation.</summary>
public sealed record QuotedContainer(
    string ItemNumber,
    string Description,
    decimal Count,
    decimal CustomerRentPerMonth,
    decimal CostPerMonth)
{
    public ContainerLine ToContainerLine() =>
        new(Description, Count, CustomerRentPerMonth, CostPerMonth);
}

/// <summary>The transport of a fraction on a saved quotation.</summary>
public sealed record QuotedTransport(
    string ItemNumber,
    string Description,
    decimal TripsPerYear,
    decimal CustomerPricePerTrip,
    decimal CostPricePerTrip,
    decimal? SuggestedCustomerPricePerTrip,
    decimal? DistanceKm)
{
    public bool IsPriceAdjusted =>
        SuggestedCustomerPricePerTrip is { } suggested && CustomerPricePerTrip != suggested;

    public TransportLine ToTransportLine() =>
        new(Description, TripsPerYear, CustomerPricePerTrip, CostPricePerTrip);
}
