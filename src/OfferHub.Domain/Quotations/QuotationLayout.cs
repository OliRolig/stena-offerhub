namespace OfferHub.Domain.Quotations;

/// <summary>
/// Formats for the customer's quotation. The user group (21.10.2026) found the current price appendix hard for
/// customers to read and asked for two or three alternatives to compare.
/// </summary>
public enum QuotationLayout
{
    /// <summary>
    /// Each fraction first, with its containers (and where they stand) and their emptyings right below it, as Anne
    /// Sørensen suggested.
    /// </summary>
    PerFraction,

    /// <summary>
    /// Fractions summed per waste stream, with the containers summed per size and the emptyings per service, so a
    /// quotation with some 30 lines stays short.
    /// </summary>
    ByWasteStream,

    /// <summary>One table each for fractions, containers and transport, as in the workbook's price appendix.</summary>
    Sections,
}
