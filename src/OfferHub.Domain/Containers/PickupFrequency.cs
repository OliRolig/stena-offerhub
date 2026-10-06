namespace OfferHub.Domain.Containers;

/// <summary>How often the containers are emptied.</summary>
public enum PickupFrequency
{
    /// <summary>The customer orders an emptying when the container is full.</summary>
    OnDemand,
    TwiceWeekly,
    Weekly,
    EveryOtherWeek,
    EveryFourWeeks,
}

public static class PickupFrequencyExtensions
{
    /// <summary>Emptyings per year for a fixed frequency, or null when emptied on demand.</summary>
    public static int? EmptyingsPerYear(this PickupFrequency frequency) => frequency switch
    {
        PickupFrequency.OnDemand => null,
        PickupFrequency.TwiceWeekly => 104,
        PickupFrequency.Weekly => 52,
        PickupFrequency.EveryOtherWeek => 26,
        PickupFrequency.EveryFourWeeks => 13,
        _ => throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "Unknown pickup frequency."),
    };
}
