using System.Collections.ObjectModel;

namespace OfferHub.Domain.Pricing;

/// <summary>
/// The prices of one fraction in a price list version: Stena's cost prices and the customer price per segment.
/// </summary>
/// <remarks>
/// Prices follow the quotation workbook's sign convention: positive when Stena pays the customer for the material,
/// negative when the customer pays Stena to take it.
/// </remarks>
public sealed class FractionPrice
{
    public FractionPrice(
        string itemNumber,
        string description,
        decimal terminalPricePerKg,
        decimal branchPricePerKg,
        IReadOnlyDictionary<CustomerSegment, decimal> customerPricesPerKg,
        WasteStream? wasteStream = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(customerPricesPerKg);

        ItemNumber = itemNumber;
        Description = description;
        TerminalPricePerKg = terminalPricePerKg;
        BranchPricePerKg = branchPricePerKg;
        CustomerPricesPerKg = new ReadOnlyDictionary<CustomerSegment, decimal>(
            new Dictionary<CustomerSegment, decimal>(customerPricesPerKg));
        WasteStream = wasteStream;
    }

    public string ItemNumber { get; }

    public string Description { get; }

    /// <summary>The waste stream the fraction belongs to, or null if unknown.</summary>
    public WasteStream? WasteStream { get; }

    /// <summary>Stena's price per kg when the material ends up at a terminal; includes production costs.</summary>
    public decimal TerminalPricePerKg { get; }

    /// <summary>Stena's price per kg when the material ends up at a branch.</summary>
    public decimal BranchPricePerKg { get; }

    /// <summary>Customer price per kg for each segment. A price list may leave out segments.</summary>
    public IReadOnlyDictionary<CustomerSegment, decimal> CustomerPricesPerKg { get; }

    /// <summary>Returns the customer price for the segment, or null if the price list has none.</summary>
    public decimal? GetCustomerPricePerKg(CustomerSegment segment) =>
        CustomerPricesPerKg.TryGetValue(segment, out var price) ? price : null;

    public decimal GetCostPricePerKg(CalculationBasis basis) => basis switch
    {
        CalculationBasis.TerminalPrice => TerminalPricePerKg,
        CalculationBasis.BranchPrice => BranchPricePerKg,
        _ => throw new ArgumentOutOfRangeException(nameof(basis), basis, "Unknown calculation basis."),
    };
}
