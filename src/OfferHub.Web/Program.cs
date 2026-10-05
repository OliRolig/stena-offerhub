using OfferHub.Application;
using OfferHub.Infrastructure.InMemory;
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
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
