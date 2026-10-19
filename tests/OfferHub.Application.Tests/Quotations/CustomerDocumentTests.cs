using OfferHub.Application.Quotations;
using OfferHub.Domain.Containers;
using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Tests.Quotations;

public class CustomerDocumentTests
{
    private static readonly WasteStream _paper = new(4, "Pap og papir");
    private static readonly WasteStream _iron = new(1, "Jern");

    private static QuotedFraction Fraction(string itemNumber, WasteStream stream, string placement = "") => new()
    {
        ItemNumber = itemNumber,
        Description = $"Fraktion {itemNumber}",
        WasteStream = stream,
        AnnualVolumeKg = 10_000m,
        CustomerPricePerKg = 0.5m,
        CostPricePerKg = 0.6m,
        Pickup = PickupFrequency.Weekly,
        Container = new QuotedContainer("840585", "660 L minicontainer", 2m, -70m, -66.54m, placement),
        Transport = new QuotedTransport("832340", "Tømning 660L minicontainer - Zone 1", 104m, -80m, -70m, -80m, null),
    };

    private static Quotation CreateQuotation(params QuotedFraction[] fractions) => new()
    {
        Id = Guid.NewGuid(),
        Number = 1,
        SavedAt = DateTimeOffset.UnixEpoch,
        QuotationDate = new DateOnly(2026, 10, 23),
        Customer = new QuotationCustomer("Kunde A/S", "", "", null),
        Segment = CustomerSegment.A,
        Basis = CalculationBasis.TerminalPrice,
        Fractions = fractions,
        Result = new BvResult(0m, 0m, 0m, 0m, 0m),
    };

    [Fact]
    public void Build_PerFraction_FractionFollowedByItsContainerAndEmptyings()
    {
        var quotation = CreateQuotation(Fraction("436041", _paper, "Bygning AA"), Fraction("113210", _iron));

        var sections = CustomerDocument.Build(quotation, QuotationLayout.PerFraction);

        Assert.Equal(2, sections.Count);
        var first = sections[0];
        Assert.Equal(
            [CustomerDocumentRowKind.Fraction, CustomerDocumentRowKind.Container, CustomerDocumentRowKind.Transport],
            first.Rows.Select(r => r.Kind));
        Assert.Equal("Placering: Bygning AA", first.Rows[1].Note);
        Assert.Equal("Fast tømning hver uge", first.Rows[2].Note);
        Assert.Equal(first.Rows.Sum(r => r.Amount), first.Subtotal);
    }

    [Fact]
    public void Build_ByWasteStream_SumsContainersAndEmptyingsPerStream()
    {
        var quotation = CreateQuotation(
            Fraction("436041", _paper, "Bygning AA"),
            Fraction("434010", _paper, "Bygning AB"),
            Fraction("113210", _iron));

        var sections = CustomerDocument.Build(quotation, QuotationLayout.ByWasteStream);

        Assert.Equal(["Jern", "Pap og papir"], sections.Select(s => s.Title));
        var paper = sections[1];
        Assert.Equal(2, paper.Rows.Count(r => r.Kind == CustomerDocumentRowKind.Fraction));
        var containers = Assert.Single(paper.Rows, r => r.Kind == CustomerDocumentRowKind.Container);
        Assert.Equal(4m, containers.Quantity);
        Assert.Equal(-70m, containers.UnitPrice);
        Assert.Equal("Placering: Bygning AA · Bygning AB", containers.Note);
        var emptyings = Assert.Single(paper.Rows, r => r.Kind == CustomerDocumentRowKind.Transport);
        Assert.Equal(208m, emptyings.Quantity);
        Assert.Equal(-80m * 208m, emptyings.Amount);
    }

    [Fact]
    public void Build_ByWasteStreamDifferentPrices_LeavesOutUnitPrice()
    {
        var expensive = Fraction("434010", _paper) with
        {
            Container = new QuotedContainer("840585", "660 L minicontainer", 1m, -90m, -66.54m),
        };

        var sections = CustomerDocument.Build(CreateQuotation(Fraction("436041", _paper), expensive), QuotationLayout.ByWasteStream);

        Assert.Null(Assert.Single(sections[0].Rows, r => r.Kind == CustomerDocumentRowKind.Container).UnitPrice);
    }

    [Fact]
    public void Build_Sections_OneTableEachForFractionsContainersAndTransport()
    {
        var quotation = CreateQuotation(Fraction("436041", _paper), Fraction("113210", _iron) with { Container = null, Transport = null });

        var sections = CustomerDocument.Build(quotation, QuotationLayout.Sections);

        Assert.Equal(["Affaldsfraktioner og mængder", "Materiel", "Transport"], sections.Select(s => s.Title));
        Assert.Equal(2, sections[0].Rows.Count);
        Assert.Single(sections[1].Rows);
        Assert.All(sections, s => Assert.Null(s.Subtotal));
    }

    [Fact]
    public void Build_CustomerDeliversAndExternalReceiver_ShownInNotes()
    {
        var delivered = Fraction("436041", _paper) with { Delivery = DeliveryMethod.CustomerDelivers, Transport = null };
        var external = Fraction("113210", _iron) with { ExternalReceiver = new QuotedReceiver("Modtager A/S", "Vej 1, 4000 Roskilde") };

        var sections = CustomerDocument.Build(CreateQuotation(delivered, external), QuotationLayout.PerFraction);

        Assert.Equal("I leverer selv til Stena", sections[0].Rows[0].Note);
        Assert.DoesNotContain(sections[0].Rows, r => r.Kind == CustomerDocumentRowKind.Transport);
        Assert.Equal("Fast tømning hver uge · køres til Modtager A/S", sections[1].Rows[2].Note);
    }

    [Theory]
    [InlineData(QuotationLayout.PerFraction)]
    [InlineData(QuotationLayout.ByWasteStream)]
    [InlineData(QuotationLayout.Sections)]
    public void Build_AnyLayout_RowsAddUpToCustomerAmount(QuotationLayout layout)
    {
        var quotation = CreateQuotation(Fraction("436041", _paper), Fraction("434010", _paper), Fraction("113210", _iron));

        var sections = CustomerDocument.Build(quotation, layout);

        Assert.Equal(quotation.CalculateCustomerAmountPerYear(), sections.SelectMany(s => s.Rows).Sum(r => r.Amount));
    }
}
