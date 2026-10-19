using System.Globalization;
using OfferHub.Application.Quotations;
using OfferHub.Domain.Quotations;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace OfferHub.Infrastructure.QuestPdf;

/// <summary>
/// Renders the quotation the customer receives as an A4 PDF in Stena Recycling's design: logo, Stena blue and the
/// sections and links of the "Tilbud til kunden" sheet in Stena's quotation workbook.
/// </summary>
/// <remarks>
/// Amounts follow the workbook's sign convention (negative = the customer pays). The customer sees the amount without
/// sign and who pays it ("I betaler" / "Stena betaler"), as on the quotation page.
/// </remarks>
public sealed class QuestPdfQuotationRenderer : IQuotationPdfRenderer
{
    // The blue of Stena Recycling's logo.
    private const string StenaBlue = "#007DC5";
    private const string StenaBlueTint = "#EAF4FB";
    private const string Ink = "#1F2A33";
    private const string Muted = "#5F6B76";
    private const string Rule = "#D5DEE5";
    private const string White = "#FFFFFF";

    // The links on the workbook's "Tilbud til kunden" sheet.
    private const string TermsUrl =
        "https://www.stenarecycling.com/contentassets/3cc5a1bb403a4a7fb63ce69aa9aee6ef/generelle-samhandelsbetingelser-19-08-2025.pdf";
    private const string ContainersUrl = "https://www.stenarecycling.com/da/hvad-vi-tilbyder/miljostationer/containere-og-lad/";

    private static readonly CultureInfo _danish = CultureInfo.GetCultureInfo("da-DK");
    private static readonly byte[] _logo = LoadLogo();

    static QuestPdfQuotationRenderer()
    {
        // QuestPDF's Community license is free for individuals and for companies below USD 1M in yearly revenue, which
        // covers this student prototype. Production use at Stena needs a commercial QuestPDF license.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Render(Quotation quotation)
    {
        ArgumentNullException.ThrowIfNull(quotation);

        return Document
            .Create(document => document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginHorizontal(42);
                page.MarginTop(34);
                page.MarginBottom(26);
                page.DefaultTextStyle(style => style.FontFamily(Fonts.Lato).FontSize(9.5f).FontColor(Ink));

                page.Header().Element(c => ComposeHeader(c, quotation));
                page.Content().Element(c => ComposeContent(c, quotation));
                page.Footer().Element(c => ComposeFooter(c, quotation));
            }))
            .WithMetadata(new DocumentMetadata
            {
                Title = $"Tilbud {quotation.Number} – {quotation.Customer.Name}",
                Author = "Stena Recycling",
                Creator = "Stena OfferHub",
            })
            .GeneratePdf();
    }

    private static void ComposeHeader(IContainer container, Quotation quotation)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.ConstantItem(140).Height(51).AlignMiddle().Image(_logo).FitArea();
                row.RelativeItem().AlignRight().AlignMiddle().Column(title =>
                {
                    title.Item().AlignRight().Text("Tilbud").FontSize(22).Bold().FontColor(StenaBlue);
                    title.Item().AlignRight().Text($"Nr. {quotation.Number} · {Date(quotation.QuotationDate)}").FontColor(Muted);
                });
            });
            column.Item().PaddingTop(12).LineHorizontal(2).LineColor(StenaBlue);
        });
    }

    private static void ComposeContent(IContainer container, Quotation quotation)
    {
        // Containers and emptyings are indented under their fraction when the layout groups them.
        var isGrouped = quotation.Layout != QuotationLayout.Sections;

        container.PaddingTop(18).PaddingBottom(10).Column(column =>
        {
            column.Spacing(20);
            column.Item().Element(c => ComposeParties(c, quotation));

            foreach (var section in CustomerDocument.Build(quotation, quotation.Layout))
            {
                column.Item().Element(c => ComposeTable(
                    c,
                    section.Title,
                    [new("Varenr.", 1.1f), new("Ydelse", 3.4f), new("Mængde pr. år", 1.5f, true), new("Pris", 1.7f, true), new("Beløb pr. år", 1.5f, true)],
                    section.Rows.Select(row => new TableCell[]
                    {
                        new(row.ItemNumber),
                        new(row.Text, row.Note, IsSubRow: isGrouped && row.Kind != CustomerDocumentRowKind.Fraction, IsStrong: isGrouped && row.Kind == CustomerDocumentRowKind.Fraction),
                        new($"{Number(row.Quantity, 0)} {row.QuantityUnit}"),
                        row.UnitPrice is { } price
                            ? new($"{Price(price)} {row.PriceUnit}", Payer(price))
                            : new("Flere priser"),
                        new(Kroner(row.Amount), Payer(row.Amount)),
                    }),
                    section.Subtotal));
            }

            column.Item().Element(c => ComposeTotal(c, quotation.CalculateCustomerAmountPerYear()));

            if (!string.IsNullOrWhiteSpace(quotation.Comments))
            {
                column.Item().ShowEntire().Column(comments =>
                {
                    comments.Item().Element(c => SectionTitle(c, "Bemærkninger"));
                    comments.Item().Text(quotation.Comments).LineHeight(1.35f);
                });
            }

            column.Item().Element(ComposeTerms);
        });
    }

    private static void ComposeParties(IContainer container, Quotation quotation)
    {
        container.Row(row =>
        {
            row.Spacing(14);

            row.RelativeItem(3).Element(InfoBox).Column(customer =>
            {
                customer.Spacing(2);
                customer.Item().PaddingBottom(4).Element(c => Label(c, "Kunde"));
                customer.Item().Text(quotation.Customer.Name).FontSize(11).SemiBold();
                if (!string.IsNullOrWhiteSpace(quotation.Customer.CvrNumber))
                {
                    customer.Item().Text($"CVR-nr. {quotation.Customer.CvrNumber}");
                }

                if (!string.IsNullOrWhiteSpace(quotation.Customer.PickupAddress))
                {
                    customer.Item().Text($"Afhentningsadresse: {quotation.Customer.PickupAddress}");
                }
            });

            row.RelativeItem(2).Element(InfoBox).Column(details =>
            {
                details.Spacing(2);
                details.Item().PaddingBottom(4).Element(c => Label(c, "Tilbud"));
                Fact(details, "Tilbudsnr.", quotation.Number.ToString(_danish));
                Fact(details, "Dato", Date(quotation.QuotationDate));
                if (!string.IsNullOrWhiteSpace(quotation.PreparedBy))
                {
                    Fact(details, "Udarbejdet af", quotation.PreparedBy);
                }
            });
        });

        static void Fact(ColumnDescriptor column, string label, string value) =>
            column.Item().Row(row =>
            {
                row.RelativeItem().Text(label).FontColor(Muted);
                row.AutoItem().Text(value).SemiBold();
            });
    }

    private static void ComposeTable(IContainer container, string title, TableColumn[] columns, IEnumerable<TableCell[]> rows, decimal? subtotal = null)
    {
        // A title is never left alone at the bottom of a page: it moves to the next page with the first rows.
        container.EnsureSpace(110).Column(column =>
        {
            column.Item().Element(c => SectionTitle(c, title));
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(definition =>
                {
                    foreach (var tableColumn in columns)
                    {
                        definition.RelativeColumn(tableColumn.Width);
                    }
                });

                table.Header(header =>
                {
                    foreach (var tableColumn in columns)
                    {
                        header.Cell().Background(StenaBlue).PaddingVertical(5).PaddingHorizontal(6)
                            .Element(c => tableColumn.IsNumeric ? c.AlignRight() : c.AlignLeft())
                            .Text(tableColumn.Header).FontSize(8).SemiBold().FontColor(White);
                    }
                });

                var rowIndex = 0;
                foreach (var row in rows)
                {
                    var background = rowIndex++ % 2 == 1 ? StenaBlueTint : White;
                    for (var i = 0; i < columns.Length; i++)
                    {
                        var cell = row[i];
                        var isNumeric = columns[i].IsNumeric;
                        table.Cell().Background(background).BorderBottom(0.5f).BorderColor(Rule)
                            .PaddingVertical(5).PaddingHorizontal(6)
                            .PaddingLeft(cell.IsSubRow ? 12 : 0)
                            .Column(stack =>
                            {
                                var text = stack.Item().Element(c => isNumeric ? c.AlignRight() : c.AlignLeft()).Text(cell.Text);
                                if (cell.IsStrong)
                                {
                                    text.SemiBold();
                                }

                                if (cell.Note is { } note)
                                {
                                    stack.Item().Element(c => isNumeric ? c.AlignRight() : c.AlignLeft())
                                        .Text(note).FontSize(7.5f).FontColor(Muted);
                                }
                            });
                    }
                }

                if (subtotal is { } amount)
                {
                    table.Cell().ColumnSpan((uint)columns.Length - 1).BorderTop(1).BorderColor(StenaBlue)
                        .PaddingVertical(5).PaddingHorizontal(6).AlignRight().Text("I alt pr. år").SemiBold();
                    table.Cell().BorderTop(1).BorderColor(StenaBlue).PaddingVertical(5).PaddingHorizontal(6).AlignRight()
                        .Column(stack =>
                        {
                            stack.Item().AlignRight().Text(Kroner(amount)).SemiBold();
                            if (Payer(amount) is { } payer)
                            {
                                stack.Item().AlignRight().Text(payer).FontSize(7.5f).FontColor(Muted);
                            }
                        });
                }
            });
        });
    }

    private static void ComposeTotal(IContainer container, decimal total)
    {
        container.ShowEntire().AlignRight().Width(270).Background(StenaBlueTint).BorderLeft(3).BorderColor(StenaBlue)
            .PaddingVertical(10).PaddingHorizontal(12).Row(row =>
            {
                row.RelativeItem().AlignMiddle().Column(label =>
                {
                    label.Item().Text("Forventet samlet pr. år").SemiBold();
                    label.Item().Text("Ud fra de forventede mængder og kørsler").FontSize(7.5f).FontColor(Muted);
                });
                row.AutoItem().AlignMiddle().Column(amount =>
                {
                    amount.Item().AlignRight().Text(Kroner(total)).FontSize(15).Bold().FontColor(StenaBlue);
                    if (Payer(total) is { } payer)
                    {
                        amount.Item().AlignRight().Text(payer).FontSize(7.5f).FontColor(Muted);
                    }
                });
            });
    }

    private static void ComposeTerms(IContainer container)
    {
        container.ShowEntire().Column(column =>
        {
            column.Spacing(3);
            column.Item().Element(c => SectionTitle(c, "Betingelser og links"));
            column.Item().Text(text =>
            {
                text.Hyperlink("Generelle samhandelsbetingelser – Stena Recycling", TermsUrl).FontColor(StenaBlue).Underline();
            });
            column.Item().Text(text =>
            {
                text.Hyperlink("Lej containere og lad til affaldshåndtering – Stena Recycling", ContainersUrl).FontColor(StenaBlue).Underline();
            });
            column.Item().PaddingTop(6).Text(
                "Priserne gælder på tilbudsdatoen. \"I betaler\" betyder, at beløbet betales til Stena Recycling; "
                + "\"Stena betaler\" betyder, at Stena Recycling afregner beløbet til jer.")
                .FontSize(8).FontColor(Muted);
        });
    }

    private static void ComposeFooter(IContainer container, Quotation quotation)
    {
        container.BorderTop(0.5f).BorderColor(Rule).PaddingTop(6).Row(row =>
        {
            row.RelativeItem().Text($"Stena Recycling · Tilbud nr. {quotation.Number} · {quotation.Customer.Name}")
                .FontSize(7.5f).FontColor(Muted);
            row.AutoItem().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(7.5f).FontColor(Muted));
                text.Span("Side ");
                text.CurrentPageNumber();
                text.Span(" af ");
                text.TotalPages();
            });
        });
    }

    private static IContainer InfoBox(IContainer container) =>
        container.Background(StenaBlueTint).BorderLeft(3).BorderColor(StenaBlue).PaddingVertical(10).PaddingHorizontal(12);

    private static void Label(IContainer container, string text) =>
        container.Text(text.ToUpper(_danish)).FontSize(7.5f).Bold().FontColor(StenaBlue).LetterSpacing(0.08f);

    private static void SectionTitle(IContainer container, string title) =>
        container.PaddingBottom(6).Text(title.ToUpper(_danish)).FontSize(9).Bold().FontColor(StenaBlue).LetterSpacing(0.06f);

    /// <summary>Who pays the amount, from the customer's point of view; null for zero.</summary>
    private static string? Payer(decimal amount) => amount switch
    {
        < 0 => "I betaler",
        > 0 => "Stena betaler",
        _ => null,
    };

    private static string Kroner(decimal amount) => $"{Number(Math.Abs(amount), 0)} kr.";

    private static string Number(decimal value, int decimals) => value.ToString($"N{decimals}", _danish);

    /// <summary>A unit price without sign, with up to three decimals: kilo prices on the price lists have three.</summary>
    private static string Price(decimal value) => Math.Abs(value).ToString("#,##0.00#", _danish);

    private static string Date(DateOnly date) => date.ToString("dd.MM.yyyy", _danish);

    private static byte[] LoadLogo()
    {
        using var stream = typeof(QuestPdfQuotationRenderer).Assembly.GetManifestResourceStream("StenaRecyclingLogo.png")
            ?? throw new InvalidOperationException("The Stena Recycling logo is missing from the assembly.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private sealed record TableColumn(string Header, float Width, bool IsNumeric = false);

    private sealed record TableCell(string Text, string? Note = null, bool IsSubRow = false, bool IsStrong = false);
}
