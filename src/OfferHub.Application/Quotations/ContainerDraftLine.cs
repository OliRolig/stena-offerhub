using OfferHub.Domain.Containers;
using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>
/// The containers of one fraction on a quotation. Prices follow the workbook: negative = the customer pays.
/// </summary>
public sealed class ContainerDraftLine
{
    /// <summary>The rented container's item number, or empty for no container (e.g. the customer's own).</summary>
    public string ItemNumber { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public decimal Count { get; set; } = 1;

    public decimal CustomerRentPerMonth { get; set; }

    /// <summary>Stena's rental cost per container per month.</summary>
    public decimal CostPerMonth { get; private set; }

    /// <summary>
    /// Where the containers stand at the customer, e.g. "Bygning AA, ved port 1". Needed when the containers are
    /// delivered and the customer is set up, so it is kept per fraction and not in a general comment.
    /// </summary>
    public string Placement { get; set; } = string.Empty;

    public bool IsSelected => !string.IsNullOrEmpty(ItemNumber);

    /// <summary>Selects a container size and fills in Stena's rental cost; null removes the container.</summary>
    public void SelectType(ContainerType? type)
    {
        ItemNumber = type?.ItemNumber ?? string.Empty;
        Description = type?.Name ?? string.Empty;
        CostPerMonth = type?.CostPerMonth ?? 0m;
    }

    internal ContainerLine ToContainerLine() =>
        new(Description, Count, CustomerRentPerMonth, CostPerMonth);

    internal QuotedContainer ToQuotedContainer() =>
        new(ItemNumber, Description, Count, CustomerRentPerMonth, CostPerMonth, Placement.Trim());
}
