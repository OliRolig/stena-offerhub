using System.Globalization;
using System.Text.RegularExpressions;
using OfferHub.Domain.Containers;

namespace OfferHub.Domain.Transport;

/// <summary>The transport suggested for a container, and why.</summary>
/// <param name="Category">Suggested transport category (vehicle type).</param>
/// <param name="ServiceName">Suggested service in the category.</param>
/// <param name="Reason">Danish explanation shown to the sales representative.</param>
public sealed record TransportSuggestion(TransportCategory Category, string ServiceName, string Reason);

/// <summary>
/// Suggests the vehicle and service that empties a container type, so it does not have to be looked up.
/// </summary>
/// <remarks>
/// Rules (our assumption from the catalogue; confirm with Stena):
/// <list type="bullet">
/// <item>Maxicontainers are exchanged or emptied by a hook-lift truck: "Ophaler FV byt/tøm".</item>
/// <item>Mini- and midicontainers with an emptying item of the same size are emptied by a compactor truck,
/// e.g. "Tømning 660L minicontainer".</item>
/// <item>Other minicontainers are collected by a lift truck: "Transport 1. enhed liftbil".</item>
/// <item>Other midicontainers (4.5 and 8 m³) have no standard emptying item, so nothing is suggested.</item>
/// </list>
/// </remarks>
public static partial class TransportAdvisor
{
    public const string HaulerService = "Ophaler FV byt/tøm";
    public const string LiftTruckService = "Transport 1. enhed liftbil";

    private const decimal LitersPerCubicMeter = 1_000m;

    public static TransportSuggestion? Suggest(ContainerType container, TransportTariff tariff)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(tariff);

        if (container.GetSizeClass() == ContainerSizeClass.Maxi)
        {
            return Offered(tariff, TransportCategory.HaulerAndCrane, HaulerService,
                "maxicontainere byttes/tømmes af ophaler");
        }

        var emptying = tariff.GetServiceNames(TransportCategory.CompactorTruck)
            .FirstOrDefault(name => EmptyingCapacityLiters(name) == container.CapacityLiters);
        if (emptying is not null)
        {
            return new TransportSuggestion(TransportCategory.CompactorTruck, emptying,
                $"{container.Name} tømmes af komprimatorbil");
        }

        return container.GetSizeClass() == ContainerSizeClass.Mini
            ? Offered(tariff, TransportCategory.LiftTruck, LiftTruckService,
                "komprimatorbilen har ingen tømning af denne størrelse, så den hentes med liftbil")
            : null;
    }

    private static TransportSuggestion? Offered(TransportTariff tariff, TransportCategory category, string service, string reason) =>
        tariff.GetServiceNames(category).Contains(service) ? new TransportSuggestion(category, service, reason) : null;

    /// <summary>The container size in a plain emptying service name, e.g. 6000 for "Tømning 6m3 midicontainer".</summary>
    private static decimal? EmptyingCapacityLiters(string serviceName)
    {
        var match = EmptyingServicePattern().Match(serviceName);
        if (!match.Success)
        {
            return null;
        }

        var size = decimal.Parse(match.Groups["size"].Value, CultureInfo.InvariantCulture);
        return match.Groups["unit"].Value == "m3" ? size * LitersPerCubicMeter : size;
    }

    // Only the plain emptying items: not "efterf. enh." (following unit) or the "Folie" variants.
    [GeneratedRegex(@"^Tømning (?<size>\d+)(?<unit>L|m3) (mini|midi)container$")]
    private static partial Regex EmptyingServicePattern();
}
