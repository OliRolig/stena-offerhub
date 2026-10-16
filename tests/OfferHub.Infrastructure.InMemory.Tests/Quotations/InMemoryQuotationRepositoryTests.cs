using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;
using OfferHub.Infrastructure.InMemory.Quotations;

namespace OfferHub.Infrastructure.InMemory.Tests.Quotations;

public class InMemoryQuotationRepositoryTests
{
    private static Quotation CreateQuotation(int number) => new()
    {
        Id = Guid.NewGuid(),
        Number = number,
        SavedAt = DateTimeOffset.UnixEpoch,
        QuotationDate = new DateOnly(2026, 10, 16),
        Customer = new QuotationCustomer("Kunde A/S", string.Empty, string.Empty, null),
        Segment = CustomerSegment.C,
        Basis = CalculationBasis.TerminalPrice,
        Result = new BvResult(0m, 0m, 0m, 0m, 0m),
    };

    [Fact]
    public async Task SaveAsync_SameIdTwice_KeepsLatest()
    {
        var repository = new InMemoryQuotationRepository();
        var quotation = CreateQuotation(1);
        await repository.SaveAsync(quotation);

        await repository.SaveAsync(quotation with { Comments = "Rettet" });

        Assert.Equal("Rettet", (await repository.GetAsync(quotation.Id))?.Comments);
        Assert.Single(await repository.GetAllAsync());
    }

    [Fact]
    public async Task GetAllAsync_SeveralQuotations_OrdersByNumber()
    {
        var repository = new InMemoryQuotationRepository();
        await repository.SaveAsync(CreateQuotation(2));
        await repository.SaveAsync(CreateQuotation(1));

        var all = await repository.GetAllAsync();

        Assert.Equal([1, 2], all.Select(q => q.Number));
    }
}
