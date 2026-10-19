using OfferHub.Application;
using OfferHub.Application.Maps;
using OfferHub.Application.Quotations;
using OfferHub.Domain.Quotations;
using OfferHub.Infrastructure.Adressevaelger;
using OfferHub.Infrastructure.FileSystem;
using OfferHub.Infrastructure.GoogleMaps;
using OfferHub.Infrastructure.InMemory;
using OfferHub.Infrastructure.OpenRouteService;
using OfferHub.Infrastructure.QuestPdf;
using OfferHub.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddApplication();

// The data source is selected here and nowhere else.
var dataSource = builder.Configuration["DataSource"];
switch (dataSource)
{
    case "InMemory":
        builder.Services.AddInMemoryInfrastructure();
        break;
    default:
        throw new InvalidOperationException($"Unknown DataSource '{dataSource}' in appsettings.json.");
}

// Saved quotations and their customer PDFs, selected by "Quotations:Storage". A relative folder is relative to the web
// project (content root); the local launcher (scripts/local) passes the folder it is started from.
builder.Services.AddQuestPdfQuotationDocuments();
var quotationStorage = builder.Configuration["Quotations:Storage"];
switch (quotationStorage)
{
    case "Folder":
        var folder = builder.Configuration["Quotations:Folder"];
        if (string.IsNullOrWhiteSpace(folder))
        {
            throw new InvalidOperationException("Quotations:Folder must be set when Quotations:Storage is 'Folder'.");
        }

        builder.Services.AddFileSystemQuotations(Path.Combine(builder.Environment.ContentRootPath, folder));
        break;
    case "InMemory":
        builder.Services.AddInMemoryQuotations();
        break;
    default:
        throw new InvalidOperationException($"Unknown Quotations:Storage '{quotationStorage}' in appsettings.json.");
}

// Address search and driving distances, selected by "Maps" in appsettings.json. Keys are kept outside the
// repository (user secrets, see README). Without a key the feature is off: the address is typed by hand, and
// distances are estimated from the straight line.
var addressSearch = builder.Configuration["Maps:AddressSearch"];
var addressSearchKey = addressSearch switch
{
    "Adressevaelger" => builder.Configuration["Adressevaelger:Token"],
    "GoogleMaps" => builder.Configuration["GoogleMaps:ApiKey"],
    "None" or null => null,
    _ => throw new InvalidOperationException($"Unknown Maps:AddressSearch '{addressSearch}' in appsettings.json."),
};
switch (addressSearch)
{
    case "Adressevaelger" when !string.IsNullOrWhiteSpace(addressSearchKey):
        builder.Services.AddAdressevaelger(addressSearchKey);
        break;
    case "GoogleMaps" when !string.IsNullOrWhiteSpace(addressSearchKey):
        builder.Services.AddGoogleMapsAddressSearch(addressSearchKey);
        break;
    default:
        builder.Services.AddSingleton<IAddressSearch, UnavailableAddressSearch>();
        break;
}

var routes = builder.Configuration["Maps:Routes"];
var routesKey = routes switch
{
    "OpenRouteService" => builder.Configuration["OpenRouteService:ApiKey"],
    "GoogleMaps" => builder.Configuration["GoogleMaps:ApiKey"],
    "None" or null => null,
    _ => throw new InvalidOperationException($"Unknown Maps:Routes '{routes}' in appsettings.json."),
};
switch (routes)
{
    case "OpenRouteService" when !string.IsNullOrWhiteSpace(routesKey):
        builder.Services.AddOpenRouteService(routesKey);
        break;
    case "GoogleMaps" when !string.IsNullOrWhiteSpace(routesKey):
        builder.Services.AddGoogleMapsRoutes(routesKey);
        break;
    default:
        builder.Services.AddSingleton<IRouteDistanceService, UnavailableRouteDistanceService>();
        break;
}

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
// The customer PDF of a saved quotation, rendered from the saved snapshot; "?layout=" renders another format, e.g. to
// compare the three formats.
app.MapGet("/quotations/{id:guid}/pdf", async (Guid id, string? layout, QuotationArchive archive, CancellationToken cancellationToken) =>
{
    if (await archive.GetAsync(id, cancellationToken) is not { } quotation)
    {
        return Results.NotFound();
    }

    if (Enum.TryParse<QuotationLayout>(layout, ignoreCase: true, out var chosen) && Enum.IsDefined(chosen))
    {
        quotation = quotation with { Layout = chosen };
    }

    return Results.File(archive.RenderPdf(quotation), "application/pdf", QuotationFileNames.Pdf(quotation));
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
