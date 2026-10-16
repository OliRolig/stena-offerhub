using System.Text;
using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>File names for a quotation's documents, e.g. "Tilbud 0012 - Kunde ApS.pdf".</summary>
public static class QuotationFileNames
{
    private const int MaxCustomerNameLength = 60;

    /// <summary>The start every document of the quotation shares, e.g. "Tilbud 0012".</summary>
    public static string Prefix(int number) => $"Tilbud {number:0000}";

    public static string Pdf(Quotation quotation)
    {
        ArgumentNullException.ThrowIfNull(quotation);

        var customer = SafeFileNamePart(quotation.Customer.Name);
        return customer.Length == 0 ? $"{Prefix(quotation.Number)}.pdf" : $"{Prefix(quotation.Number)} - {customer}.pdf";
    }

    /// <summary>Removes characters that are not allowed in file names on Windows, so the name works everywhere.</summary>
    private static string SafeFileNamePart(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            builder.Append(char.IsControl(c) || @"\/:*?""<>|".Contains(c) ? ' ' : c);
        }

        var cleaned = string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.');
        return cleaned.Length <= MaxCustomerNameLength ? cleaned : cleaned[..MaxCustomerNameLength].TrimEnd();
    }
}
