using OfferHub.Domain.Containers;
using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>
/// A quotation being prepared by a sales representative, before it is saved or sent.
/// </summary>
public sealed class QuotationDraft
{
    public string CustomerName { get; set; } = string.Empty;

    public string CvrNumber { get; set; } = string.Empty;

    public CustomerSegment Segment { get; set; } = CustomerSegment.C;

    public CalculationBasis Basis { get; set; } = CalculationBasis.TerminalPrice;

    public DateOnly QuotationDate { get; set; }

    /// <summary>Price lists on the customer. Empty means the default price list applies.</summary>
    public List<int> AssignedPriceListNumbers { get; } = [];

    public List<FractionDraftLine> Fractions { get; } = [];

    public List<TransportDraftLine> Transports { get; } = [];

    public List<ContainerDraftLine> Containers { get; } = [];

    /// <summary>
    /// Adds the fraction's container suggestion as a container line and a transport line for the emptyings.
    /// Stena's rental cost is filled in; customer prices are left for the sales representative.
    /// Returns false if there is no suggestion yet.
    /// </summary>
    public bool AddContainerSuggestion(FractionDraftLine fraction, IReadOnlyList<ContainerType> containers)
    {
        ArgumentNullException.ThrowIfNull(fraction);

        if (fraction.SuggestContainers(containers) is not { } suggestion)
        {
            return false;
        }

        var container = suggestion.Container;
        Containers.Add(new ContainerDraftLine
        {
            Description = $"{container.Name} – {fraction.Description} ({container.ItemNumber})",
            Count = suggestion.Count,
            CostPerMonth = container.CostPerMonth,
        });
        Transports.Add(new TransportDraftLine
        {
            Description = $"Tømning {container.Name} – {fraction.Description}",
            TripsPerYear = suggestion.EmptyingsPerYear,
        });
        return true;
    }

    public int ApplicablePriceListNumber =>
        PriceListRules.SelectApplicablePriceList(AssignedPriceListNumbers);

    /// <summary>Only fraction lines with a selected item take part in the calculation.</summary>
    public QuotationLines ToQuotationLines()
    {
        var fractions = Fractions.Where(f => !string.IsNullOrWhiteSpace(f.ItemNumber)).ToList();
        return new QuotationLines
        {
            Fractions = [.. fractions.Select(f => f.ToFractionLine())],
            Transports = [.. Transports.Select(t => t.ToTransportLine())],
            Containers = [.. Containers.Select(c => c.ToContainerLine())],
            FractionCosts = [.. fractions.Select(f => f.ToFractionCostLine())],
        };
    }

    public BvResult Calculate() => BvCalculator.Calculate(ToQuotationLines());
}
