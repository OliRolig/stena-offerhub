using OfferHub.Application.Quotations;
using OfferHub.Domain.Containers;
using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;
using OfferHub.Domain.Transport;

namespace OfferHub.Application.Tests.Quotations;

public class QuotationArchiveTests
{
    private const string Hauler = "Ophaler FV byt/tøm";

    private static readonly DateTimeOffset _now = new(2026, 10, 16, 9, 30, 0, TimeSpan.Zero);

    private static readonly TransportTariff _tariff = new(
        [new("834110", "Ophaler FV byt/tøm - 10 Km", TransportCategory.HaulerAndCrane, Hauler, 10, null, -900m, -1_000m)],
        []);

    private static QuotationArchive CreateArchive(FakeQuotationRepository repository, FakePdfStore? pdfStore = null) =>
        new(repository, new FakePdfRenderer(), pdfStore ?? new FakePdfStore(), new FixedTimeProvider(_now));

    private static QuotationDraft CreateDraft(string customerName = "Kunde A/S")
    {
        var draft = new QuotationDraft
        {
            CustomerName = customerName,
            CvrNumber = "12345678",
            QuotationDate = new DateOnly(2026, 10, 16),
            Segment = CustomerSegment.B,
            PreparedBy = "Sælger",
            Comments = "Opstart 1. november.",
        };
        var line = draft.AddFraction();
        line.ItemNumber = "F-1";
        line.Description = "Pap";
        line.AnnualVolumeKg = 20_000m;
        line.CustomerPricePerKg = 1m;
        line.CostPricePerKg = 1.5m;
        line.Container.SelectType(new ContainerType("844800", "28 m3 maxicontainer", 28_000m, 3, -600m));
        line.Container.CustomerRentPerMonth = -620m;
        line.Transport.SelectCategory(TransportCategory.HaulerAndCrane, _tariff, postalCode: null);
        line.Transport.DistanceKm = 10m;
        line.Transport.SelectService(Hauler, _tariff);
        line.Transport.TripsPerYear = 4m;
        return draft;
    }

    [Fact]
    public async Task SaveAsync_NewDraft_SavesSnapshotWithFirstNumber()
    {
        var repository = new FakeQuotationRepository();
        var draft = CreateDraft();

        var quotation = (await CreateArchive(repository).SaveAsync(draft)).Quotation;

        Assert.Equal(1, quotation.Number);
        Assert.Equal(_now, quotation.SavedAt);
        Assert.Equal("Kunde A/S", quotation.Customer.Name);
        Assert.Equal(CustomerSegment.B, quotation.Segment);
        Assert.Equal("Opstart 1. november.", quotation.Comments);
        var fraction = Assert.Single(quotation.Fractions);
        Assert.Equal("844800", fraction.Container?.ItemNumber);
        Assert.Equal("834110", fraction.Transport?.ItemNumber);
        Assert.Equal(draft.Calculate(), quotation.Result);
        Assert.Same(quotation, await repository.GetAsync(quotation.Id));
    }

    [Fact]
    public async Task SaveAsync_NewDraft_SnapshotRecalculatesToSavedResult()
    {
        var quotation = (await CreateArchive(new FakeQuotationRepository()).SaveAsync(CreateDraft())).Quotation;

        Assert.Equal(quotation.Result, Domain.Quotations.BvCalculator.Calculate(quotation.ToQuotationLines()));
    }

    [Fact]
    public async Task SaveAsync_SameDraftTwice_ReplacesTheSavedQuotation()
    {
        var repository = new FakeQuotationRepository();
        var archive = CreateArchive(repository);
        var draft = CreateDraft();
        var first = (await archive.SaveAsync(draft)).Quotation;

        draft.Fractions[0].CustomerPricePerKg = 0.9m;
        var second = (await archive.SaveAsync(draft)).Quotation;

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.Number, second.Number);
        Assert.Single(await repository.GetAllAsync());
        Assert.Equal(0.9m, second.Fractions[0].CustomerPricePerKg);
    }

    [Fact]
    public async Task SaveAsync_OtherQuotationsSaved_UsesNextNumber()
    {
        var archive = CreateArchive(new FakeQuotationRepository());
        await archive.SaveAsync(CreateDraft("Første"));
        await archive.SaveAsync(CreateDraft("Anden"));

        var third = await archive.SaveAsync(CreateDraft("Tredje"));

        Assert.Equal(3, third.Quotation.Number);
    }

    [Fact]
    public async Task SaveAsync_FractionLineWithoutItem_LeavesLineOut()
    {
        var draft = CreateDraft();
        draft.AddFraction();

        var quotation = (await CreateArchive(new FakeQuotationRepository()).SaveAsync(draft)).Quotation;

        Assert.Single(quotation.Fractions);
    }

    [Fact]
    public async Task SaveAsync_NewDraft_SavesCustomerPdf()
    {
        var pdfStore = new FakePdfStore();

        var result = await CreateArchive(new FakeQuotationRepository(), pdfStore).SaveAsync(CreateDraft());

        Assert.True(result.IsPdfSaved);
        Assert.Equal("Tilbud 1.pdf", result.PdfLocation);
        Assert.True(pdfStore.Pdfs.ContainsKey(result.Quotation.Id));
    }

    [Fact]
    public async Task SaveAsync_PdfFileLocked_SavesQuotationWithoutPdf()
    {
        var repository = new FakeQuotationRepository();
        var pdfStore = new FakePdfStore { FailWith = new IOException("The file is open in another program.") };

        var result = await CreateArchive(repository, pdfStore).SaveAsync(CreateDraft());

        Assert.False(result.IsPdfSaved);
        Assert.Null(result.PdfLocation);
        Assert.NotNull(await repository.GetAsync(result.Quotation.Id));
    }

    [Fact]
    public async Task SaveAsync_DraftWithoutCustomerName_Throws()
    {
        var repository = new FakeQuotationRepository();
        var draft = CreateDraft(customerName: " ");

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateArchive(repository).SaveAsync(draft));
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task GetAllAsync_SeveralQuotations_ReturnsNewestNumberFirst()
    {
        var archive = CreateArchive(new FakeQuotationRepository());
        await archive.SaveAsync(CreateDraft("Første"));
        await archive.SaveAsync(CreateDraft("Anden"));

        var all = await archive.GetAllAsync();

        Assert.Equal([2, 1], all.Select(q => q.Number));
    }

    [Fact]
    public async Task SaveAsync_UserGroupDetails_AreKeptOnTheQuotation()
    {
        var draft = CreateDraft();
        draft.AssignedPriceListNumbers.AddRange([9657, 33]);
        draft.Layout = QuotationLayout.ByWasteStream;
        var line = draft.Fractions[0];
        line.Container.Placement = " Bygning AA, port 1 ";
        line.Pickup = PickupFrequency.Weekly;

        var quotation = (await CreateArchive(new FakeQuotationRepository()).SaveAsync(draft)).Quotation;

        Assert.Equal([33, 9657], quotation.PriceListNumbers);
        Assert.Equal(QuotationLayout.ByWasteStream, quotation.Layout);
        var fraction = Assert.Single(quotation.Fractions);
        Assert.Equal("Bygning AA, port 1", fraction.Container?.Placement);
        Assert.Equal(PickupFrequency.Weekly, fraction.Pickup);
        Assert.Equal(DeliveryMethod.StenaCollects, fraction.Delivery);
    }

    [Fact]
    public async Task SaveAsync_CustomerDelivers_SavesFractionWithoutTransport()
    {
        var draft = CreateDraft();
        draft.Fractions[0].SetDelivery(DeliveryMethod.CustomerDelivers, [], _tariff, postalCode: null);

        var quotation = (await CreateArchive(new FakeQuotationRepository()).SaveAsync(draft)).Quotation;

        var fraction = Assert.Single(quotation.Fractions);
        Assert.Equal(DeliveryMethod.CustomerDelivers, fraction.Delivery);
        Assert.Null(fraction.Transport);
    }
}
