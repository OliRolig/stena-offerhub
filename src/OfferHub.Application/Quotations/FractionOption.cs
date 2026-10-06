using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Quotations;

/// <summary>A fraction that can be selected on a quotation line.</summary>
public sealed record FractionOption(string ItemNumber, string Description, WasteStream? WasteStream = null);
