using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>
/// A container line being edited on a quotation. Prices follow the workbook: negative = the customer pays.
/// </summary>
public sealed class ContainerDraftLine
{
    public string Description { get; set; } = string.Empty;

    public decimal Count { get; set; } = 1;

    public decimal CustomerRentPerMonth { get; set; }

    public decimal CostPerMonth { get; set; }

    internal ContainerLine ToContainerLine() =>
        new(Description, Count, CustomerRentPerMonth, CostPerMonth);
}
