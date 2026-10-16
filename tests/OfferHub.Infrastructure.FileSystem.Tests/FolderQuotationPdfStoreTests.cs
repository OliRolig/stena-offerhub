using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;

namespace OfferHub.Infrastructure.FileSystem.Tests;

public sealed class FolderQuotationPdfStoreTests : IDisposable
{
    private static readonly byte[] _pdf = [.. "%PDF-1.7"u8];

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "offerhub-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static Quotation CreateQuotation(int number, string customerName) => new()
    {
        Id = Guid.NewGuid(),
        Number = number,
        SavedAt = DateTimeOffset.UnixEpoch,
        QuotationDate = new DateOnly(2026, 10, 16),
        Customer = new QuotationCustomer(customerName, string.Empty, string.Empty, null),
        Segment = CustomerSegment.C,
        Basis = CalculationBasis.TerminalPrice,
        Result = new BvResult(0m, 0m, 0m, 0m, 0m),
    };

    [Fact]
    public async Task SaveAsync_Quotation_WritesPdfNamedAfterNumberAndCustomer()
    {
        var store = new FolderQuotationPdfStore(_folder);

        var location = await store.SaveAsync(CreateQuotation(12, "Kunde ApS"), _pdf);

        Assert.Equal(Path.Combine(Path.GetFullPath(_folder), "Tilbud 0012 - Kunde ApS.pdf"), location);
        Assert.Equal(_pdf, await File.ReadAllBytesAsync(location!));
    }

    [Fact]
    public async Task SaveAsync_CustomerRenamed_ReplacesEarlierPdfOnly()
    {
        var store = new FolderQuotationPdfStore(_folder);
        var quotation = CreateQuotation(1, "Gammelt navn");
        await store.SaveAsync(quotation, _pdf);
        await store.SaveAsync(CreateQuotation(10, "Anden kunde"), _pdf);

        await store.SaveAsync(quotation with { Customer = quotation.Customer with { Name = "Nyt navn" } }, _pdf);

        var files = Directory.GetFiles(_folder).Select(Path.GetFileName).Order();
        Assert.Equal(["Tilbud 0001 - Nyt navn.pdf", "Tilbud 0010 - Anden kunde.pdf"], files);
    }
}
