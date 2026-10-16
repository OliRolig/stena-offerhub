using Microsoft.Extensions.DependencyInjection;
using OfferHub.Application.Quotations;

namespace OfferHub.Infrastructure.QuestPdf;

public static class DependencyInjection
{
    /// <summary>Renders the customer quotation as a PDF with QuestPDF, in Stena Recycling's design.</summary>
    public static IServiceCollection AddQuestPdfQuotationDocuments(this IServiceCollection services)
    {
        services.AddSingleton<IQuotationPdfRenderer, QuestPdfQuotationRenderer>();
        return services;
    }
}
