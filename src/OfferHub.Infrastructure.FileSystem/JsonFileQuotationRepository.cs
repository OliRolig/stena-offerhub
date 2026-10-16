using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using OfferHub.Application.Quotations;
using OfferHub.Domain.Quotations;

namespace OfferHub.Infrastructure.FileSystem;

/// <summary>
/// Saves each quotation as a JSON file ("Tilbud 0012.json") in a folder, so quotations survive a restart and can be
/// copied or backed up with the folder.
/// </summary>
/// <remarks>
/// Files are read on every call: the prototype has few quotations, and files copied into the folder show up at once.
/// Files that cannot be read are skipped, so one broken file does not hide the others.
/// </remarks>
public sealed class JsonFileQuotationRepository : IQuotationRepository
{
    private const string FilePattern = "Tilbud *.json";

    private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        // Readable Danish letters; the files are never embedded in HTML.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        // Calculated properties such as IsPriceAdjusted are left out of the files.
        IgnoreReadOnlyProperties = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _folder;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public JsonFileQuotationRepository(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        _folder = Path.GetFullPath(folder);
        Directory.CreateDirectory(_folder);
    }

    public async Task<Quotation?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await GetAllAsync(cancellationToken)).FirstOrDefault(q => q.Id == id);

    public async Task<IReadOnlyList<Quotation>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var quotations = new List<Quotation>();
        foreach (var file in Directory.EnumerateFiles(_folder, FilePattern))
        {
            if (await ReadAsync(file, cancellationToken) is { } quotation)
            {
                quotations.Add(quotation);
            }
        }

        return [.. quotations.OrderBy(q => q.Number)];
    }

    public async Task SaveAsync(Quotation quotation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(quotation);

        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            // Written to a temporary file first, so a crash never leaves a half-written quotation.
            var path = Path.Combine(_folder, FileName(quotation.Number));
            var temporaryPath = path + ".tmp";
            try
            {
                await using (var stream = File.Create(temporaryPath))
                {
                    await JsonSerializer.SerializeAsync(stream, quotation, _options, cancellationToken);
                }

                File.Move(temporaryPath, path, overwrite: true);
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }
        finally
        {
            _writeLock.Release();
        }
    }

    internal static string FileName(int number) => $"{QuotationFileNames.Prefix(number)}.json";

    private static async Task<Quotation?> ReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<Quotation>(stream, _options, cancellationToken);
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
