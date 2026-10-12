namespace OfferHub.Domain.Sites;

/// <summary>A Stena Recycling branch that receives fractions from customers.</summary>
/// <param name="Code">Short code as used in the workbook, e.g. "GRE".</param>
/// <param name="Name">Display name, e.g. "Stena Grenaa".</param>
/// <param name="Address">Street address.</param>
/// <param name="Location">Position of the site.</param>
public sealed record Branch(string Code, string Name, string Address, GeoPoint Location);
