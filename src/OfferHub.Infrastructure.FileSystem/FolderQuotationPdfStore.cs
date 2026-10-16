using OfferHub.Application.Quotations;
using OfferHub.Domain.Quotations;

namespace OfferHub.Infrastructure.FileSystem;

/// <summary>
/// Saves the customer PDF next to the quotation's JSON file, e.g. "Tilbud 0012 - Kunde ApS.pdf", ready to attach to
/// an e-mail.
/// </summary>
public sealed class FolderQuotationPdfStore : IQuotationPdfStore
{
    private readonly string _folder;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public FolderQuotationPdfStore(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        _folder = Path.GetFullPath(folder);
        Directory.CreateDirectory(_folder);
    }

    public async Task<string?> SaveAsync(Quotation quotation, byte[] pdf, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(quotation);
        ArgumentNullException.ThrowIfNull(pdf);

        var path = Path.Combine(_folder, QuotationFileNames.Pdf(quotation));
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            var temporaryPath = path + ".tmp";
            try
            {
                await File.WriteAllBytesAsync(temporaryPath, pdf, cancellationToken);
                File.Move(temporaryPath, path, overwrite: true);
            }
            finally
            {
                File.Delete(temporaryPath);
            }

            DeleteEarlierPdfs(quotation.Number, keep: path);
            return path;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>Removes the quotation's PDFs under an earlier customer name, so only the current one can be sent.</summary>
    private void DeleteEarlierPdfs(int number, string keep)
    {
        var prefix = QuotationFileNames.Prefix(number);
        var earlier = Directory.EnumerateFiles(_folder, $"{prefix}*.pdf")
            .Where(file => !string.Equals(file, keep, StringComparison.OrdinalIgnoreCase))
            .Where(file => Path.GetFileName(file) is var name && (name == $"{prefix}.pdf" || name.StartsWith($"{prefix} - ", StringComparison.Ordinal)));
        foreach (var file in earlier)
        {
            try
            {
                File.Delete(file);
            }
            catch (IOException)
            {
                // Open in a viewer; it is replaced the next time the quotation is saved.
            }
        }
    }
}
