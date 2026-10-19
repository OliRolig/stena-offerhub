using OfferHub.Domain.Sites;

namespace OfferHub.Infrastructure.InMemory.Sites;

/// <summary>
/// External receivers (not Stena branches) that fractions can be driven to, with the waste streams and items they take.
/// </summary>
/// <remarks>
/// Empty until Stena sends its list of receivers and which items go where (Rebecca Skjødt, user group 21.10.2026).
/// Until then the sales representative types the receiver and its address on the fraction line. Add entries here as
/// <c>new ExternalReceiver(name, address, location, wasteStreamNumbers, itemNumbers)</c>.
/// </remarks>
public static class SampleExternalReceivers
{
    public static IReadOnlyList<ExternalReceiver> Create() => [];
}
