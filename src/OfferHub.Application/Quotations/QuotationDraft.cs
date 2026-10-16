using OfferHub.Application.Maps;
using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;
using OfferHub.Domain.Sites;
using OfferHub.Domain.Transport;

namespace OfferHub.Application.Quotations;

/// <summary>
/// A quotation being prepared by a sales representative, before it is saved or sent.
/// </summary>
public sealed class QuotationDraft
{
    private List<BranchDistance> _branchDistances = [];

    public string CustomerName { get; set; } = string.Empty;

    public string CvrNumber { get; set; } = string.Empty;

    /// <summary>The address the fractions are picked up from; typed by hand or chosen from the map service.</summary>
    public string PickupAddress { get; set; } = string.Empty;

    /// <summary>Postal code of the pickup address, used for zone-priced transport.</summary>
    public int? PickupPostalCode { get; private set; }

    /// <summary>Distances from the pickup address to every branch, nearest first; empty until an address is chosen.</summary>
    public IReadOnlyList<BranchDistance> BranchDistances => _branchDistances;

    public BranchDistance? NearestBranch => _branchDistances.Count > 0 ? _branchDistances[0] : null;

    public CustomerSegment Segment { get; set; } = CustomerSegment.C;

    public CalculationBasis Basis { get; set; } = CalculationBasis.TerminalPrice;

    public DateOnly QuotationDate { get; set; }

    /// <summary>The sales representative preparing the quotation; shown on the quotation.</summary>
    public string PreparedBy { get; set; } = string.Empty;

    /// <summary>Comments, conditions and assumptions shown to the customer.</summary>
    public string Comments { get; set; } = string.Empty;

    /// <summary>Id of the saved quotation, or null until the draft is saved the first time.</summary>
    public Guid? QuotationId { get; private set; }

    /// <summary>Number of the saved quotation, or null until the draft is saved the first time.</summary>
    public int? QuotationNumber { get; private set; }

    /// <summary>A quotation can be saved once it has a customer name and at least one fraction with an item.</summary>
    public bool CanBeSaved =>
        !string.IsNullOrWhiteSpace(CustomerName) && Fractions.Any(f => !string.IsNullOrWhiteSpace(f.ItemNumber));

    /// <summary>Price lists on the customer. Empty means the default price list applies.</summary>
    public List<int> AssignedPriceListNumbers { get; } = [];

    /// <summary>Fraction lines; each holds its own containers and transport.</summary>
    public List<FractionDraftLine> Fractions { get; } = [];

    public int ApplicablePriceListNumber =>
        PriceListRules.SelectApplicablePriceList(AssignedPriceListNumbers);

    /// <summary>Adds an empty fraction line that is sent to the nearest branch.</summary>
    public FractionDraftLine AddFraction()
    {
        var line = new FractionDraftLine();
        if (NearestBranch is { } nearest)
        {
            line.ReceivingBranchCode = nearest.Branch.Code;
            line.Transport.DistanceKm = nearest.DistanceKm;
        }

        Fractions.Add(line);
        return line;
    }

    /// <summary>
    /// Sets the pickup address chosen from the map service. Every fraction is sent to the nearest branch, with the
    /// distance and zone of the new address; the sales representative can change both afterwards.
    /// </summary>
    public void SetPickupAddress(ResolvedAddress address, IReadOnlyList<BranchDistance> branchDistances, TransportTariff tariff)
    {
        ArgumentNullException.ThrowIfNull(address);
        ArgumentNullException.ThrowIfNull(branchDistances);
        ArgumentNullException.ThrowIfNull(tariff);

        PickupAddress = address.FormattedAddress;
        PickupPostalCode = address.PostalCode;
        _branchDistances = [.. branchDistances.OrderBy(d => d.DistanceKm)];

        foreach (var line in Fractions)
        {
            line.ReceivingBranchCode = NearestBranch?.Branch.Code;
            line.Transport.DistanceKm = NearestBranch?.DistanceKm;
            line.Transport.ApplyPostalCode(PickupPostalCode, tariff);
        }
    }

    /// <summary>
    /// Sends the fraction to another branch. The distance is taken from <see cref="BranchDistances"/> when known;
    /// otherwise the current distance is kept for the sales representative to correct.
    /// </summary>
    public void SelectReceivingBranch(FractionDraftLine line, string? branchCode, TransportTariff tariff)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(tariff);

        line.ReceivingBranchCode = string.IsNullOrEmpty(branchCode) ? null : branchCode;
        if (_branchDistances.FirstOrDefault(d => d.Branch.Code == branchCode) is { } distance)
        {
            line.Transport.DistanceKm = distance.DistanceKm;
        }

        line.Transport.ApplyTariff(tariff);
    }

    /// <summary>Only fraction lines with a selected item take part in the calculation, with their containers and transport.</summary>
    public QuotationLines ToQuotationLines()
    {
        var fractions = Fractions.Where(f => !string.IsNullOrWhiteSpace(f.ItemNumber)).ToList();
        return new QuotationLines
        {
            Fractions = [.. fractions.Select(f => f.ToFractionLine())],
            Transports = [.. fractions.Where(f => f.Transport.IsSelected).Select(f => f.Transport.ToTransportLine())],
            Containers = [.. fractions.Where(f => f.Container.IsSelected).Select(f => f.Container.ToContainerLine())],
            FractionCosts = [.. fractions.Select(f => f.ToFractionCostLine())],
        };
    }

    public BvResult Calculate() => BvCalculator.Calculate(ToQuotationLines());

    /// <summary>A snapshot of the draft as a saved quotation; only fraction lines with a selected item are included.</summary>
    internal Quotation ToQuotation(Guid id, int number, DateTimeOffset savedAt) => new()
    {
        Id = id,
        Number = number,
        SavedAt = savedAt,
        QuotationDate = QuotationDate,
        Customer = new QuotationCustomer(CustomerName.Trim(), CvrNumber.Trim(), PickupAddress.Trim(), PickupPostalCode),
        PreparedBy = PreparedBy.Trim(),
        Comments = Comments.Trim(),
        Segment = Segment,
        Basis = Basis,
        Fractions = [.. Fractions.Where(f => !string.IsNullOrWhiteSpace(f.ItemNumber)).Select(f => f.ToQuotedFraction())],
        Result = Calculate(),
    };

    /// <summary>Remembers the saved quotation, so saving again replaces it instead of creating a new one.</summary>
    internal void MarkSaved(Quotation quotation)
    {
        QuotationId = quotation.Id;
        QuotationNumber = quotation.Number;
    }
}
