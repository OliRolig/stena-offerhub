using Microsoft.Extensions.DependencyInjection;
using OfferHub.Application.Quotations;

namespace OfferHub.Infrastructure.FileSystem;

public static class DependencyInjection
{
    /// <summary>
    /// Saves quotations as JSON files with their customer PDFs in <paramref name="folder"/>, which is created if missing.
    /// </summary>
    public static IServiceCollection AddFileSystemQuotations(this IServiceCollection services, string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        services.AddSingleton<IQuotationRepository>(_ => new JsonFileQuotationRepository(folder));
        services.AddSingleton<IQuotationPdfStore>(_ => new FolderQuotationPdfStore(folder));
        return services;
    }
}
