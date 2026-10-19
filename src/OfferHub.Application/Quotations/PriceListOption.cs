namespace OfferHub.Application.Quotations;

/// <summary>A price list that can be assigned to a customer.</summary>
/// <param name="Number">Price list number, e.g. 15000.</param>
/// <param name="Name">Display name.</param>
/// <param name="FractionCount">Number of fractions on the newest version, to tell lists apart.</param>
public sealed record PriceListOption(int Number, string Name, int FractionCount = 0);
