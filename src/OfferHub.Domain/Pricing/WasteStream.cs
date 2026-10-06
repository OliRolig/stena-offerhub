namespace OfferHub.Domain.Pricing;

/// <summary>
/// A group of fractions, e.g. iron or hazardous waste. The sales representative first picks the waste stream,
/// then the fraction within it, as in the quotation workbook.
/// </summary>
/// <param name="Number">Stena's waste stream number (WS_1 to WS_15).</param>
/// <param name="Name">Danish display name.</param>
public sealed record WasteStream(int Number, string Name);
