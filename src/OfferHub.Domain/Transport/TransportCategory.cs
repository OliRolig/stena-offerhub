namespace OfferHub.Domain.Transport;

/// <summary>
/// Transport categories from the quotation workbook ("Transport" section column "Kategori" and the "Opslag" sheet).
/// </summary>
public enum TransportCategory
{
    /// <summary>"Komprimatorbil": emptying of mini- and midicontainers, priced per postal-code zone.</summary>
    CompactorTruck,

    /// <summary>"Liftbil": priced per postal-code zone.</summary>
    LiftTruck,

    /// <summary>"OBU.og.Sandfang": emptying of oil separators, sand traps and grease separators.</summary>
    SeparatorEmptying,

    /// <summary>"Ophaler.og.Kran": hook-lift and crane trucks, priced per distance band.</summary>
    HaulerAndCrane,
}
