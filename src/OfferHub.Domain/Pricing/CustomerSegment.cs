namespace OfferHub.Domain.Pricing;

/// <summary>
/// Customer segment that decides which price level a sales representative may give.
/// A is the most profitable customer (highest BV3), D the smallest.
/// </summary>
public enum CustomerSegment
{
    A,
    B,
    C,
    D,
}
