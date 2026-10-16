using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;

namespace OfferHub.Infrastructure.FileSystem.Tests;

public sealed class JsonFileQuotationRepositoryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "offerhub-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static Quotation CreateQuotation(int number = 1, string customerName = "Kunde A/S") => new()
    {
        Id = Guid.NewGuid(),
        Number = number,
        SavedAt = new DateTimeOffset(2026, 10, 16, 9, 30, 0, TimeSpan.Zero),
        QuotationDate = new DateOnly(2026, 10, 16),
        Customer = new QuotationCustomer(customerName, "12345678", "Torvet 1, 8500 Grenaa", 8500),
        PreparedBy = "Sælger",
        Comments = "Opstart 1. november.\nMængder er kundens skøn.",
        Segment = CustomerSegment.B,
        Basis = CalculationBasis.BranchPrice,
        Fractions =
        [
            new QuotedFraction
            {
                ItemNumber = "F-1",
                Description = "Pap og papir",
                AnnualVolumeKg = 20_000m,
                CustomerPricePerKg = -0.25m,
                CostPricePerKg = 0.1m,
                SuggestedCustomerPricePerKg = -0.2m,
                PriceListVersionId = Guid.NewGuid(),
                IsMovedBetweenSites = true,
                InternalTransportPricePerTon = 40m,
                ReceivingBranchCode = "GRE",
                Container = new QuotedContainer("844800", "28 m³ maxicontainer", 2m, -620m, -600m),
                Transport = new QuotedTransport("834110", "Ophaler FV byt/tøm - 10 Km", 4m, -1_000m, -900m, -1_000m, 9.4m),
            },
        ],
        Result = new BvResult(20m, 12_345.67m, 1m, 2m, 3m),
    };

    [Fact]
    public async Task SaveAsync_Quotation_CanBeReadBackUnchanged()
    {
        var repository = new JsonFileQuotationRepository(_folder);
        var quotation = CreateQuotation();

        await repository.SaveAsync(quotation);
        var read = await new JsonFileQuotationRepository(_folder).GetAsync(quotation.Id);

        Assert.NotNull(read);
        Assert.Equal(quotation with { Fractions = [] }, read with { Fractions = [] });
        Assert.Equal(quotation.Fractions[0], Assert.Single(read.Fractions));
    }

    [Fact]
    public async Task SaveAsync_Quotation_WritesNumberedFile()
    {
        var repository = new JsonFileQuotationRepository(_folder);

        await repository.SaveAsync(CreateQuotation(number: 12));

        Assert.True(File.Exists(Path.Combine(_folder, "Tilbud 0012.json")));
    }

    [Fact]
    public async Task SaveAsync_SameQuotationAgain_ReplacesFile()
    {
        var repository = new JsonFileQuotationRepository(_folder);
        var quotation = CreateQuotation();
        await repository.SaveAsync(quotation);

        await repository.SaveAsync(quotation with { Comments = "Ny bemærkning" });

        var all = await repository.GetAllAsync();
        Assert.Equal("Ny bemærkning", Assert.Single(all).Comments);
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task GetAllAsync_BrokenFileInFolder_SkipsIt()
    {
        var repository = new JsonFileQuotationRepository(_folder);
        await repository.SaveAsync(CreateQuotation(number: 1));
        await File.WriteAllTextAsync(Path.Combine(_folder, "Tilbud 0002.json"), "{ not json");

        var all = await repository.GetAllAsync();

        Assert.Equal(1, Assert.Single(all).Number);
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNull()
    {
        var repository = new JsonFileQuotationRepository(_folder);

        Assert.Null(await repository.GetAsync(Guid.NewGuid()));
    }
}
