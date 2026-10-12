namespace OfferHub.Domain.Transport;

/// <summary>
/// A range of Danish postal codes that share transport zones (workbook sheets "Zoner liftbiler" and "Zoner k-bil").
/// </summary>
/// <param name="FromPostalCode">First postal code in the range.</param>
/// <param name="ToPostalCode">Last postal code in the range.</param>
/// <param name="LiftTruckZone">Zone for lift trucks, or null if the workbook has none.</param>
/// <param name="CompactorTruckZone">Zone for compactor trucks, or null if the workbook has none.</param>
public sealed record PostalCodeZoneRange(int FromPostalCode, int ToPostalCode, int? LiftTruckZone, int? CompactorTruckZone);
