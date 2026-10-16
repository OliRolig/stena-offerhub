# Architecture

OfferHub uses a layered architecture in the style of Clean Architecture / Onion Architecture:
all dependencies point inward towards the domain.

## Planned solution structure

```
src/
├─ OfferHub.Domain/                   # entities, value objects, BV calculation; no dependencies
├─ OfferHub.Application/              # use cases + ports (repository interfaces)
│  ├─ Pricing/                        # Pricing Administrator use cases
│  └─ Quotations/                     # Sales Representative use cases
├─ OfferHub.Infrastructure.InMemory/  # in-memory repositories with sample data
├─ OfferHub.Infrastructure.FileSystem/ # saved quotations as JSON files and their PDFs (IQuotationRepository, IQuotationPdfStore)
├─ OfferHub.Infrastructure.QuestPdf/  # customer quotation PDF in Stena's design (IQuotationPdfRenderer)
├─ OfferHub.Infrastructure.Adressevaelger/   # address search (IAddressSearch), free
├─ OfferHub.Infrastructure.OpenRouteService/ # driving distances (IRouteDistanceService), free
├─ OfferHub.Infrastructure.GoogleMaps/       # both ports, paid alternative
└─ OfferHub.Web/                      # Blazor Web App (Interactive Server), composition root
tests/
├─ OfferHub.Domain.Tests/             # xUnit
└─ OfferHub.Application.Tests/        # xUnit
```

```mermaid
flowchart LR
    Web[OfferHub.Web] --> App[OfferHub.Application]
    Web --> InMem[Infrastructure.InMemory]
    InMem --> App
    Files[Infrastructure.FileSystem] --> App
    Web --> Files
    Pdf[Infrastructure.QuestPdf] --> App
    Web --> Pdf
    Adr[Infrastructure.Adressevaelger] --> App
    Ors[Infrastructure.OpenRouteService] --> App
    Maps[Infrastructure.GoogleMaps] --> App
    Web --> Adr
    Web --> Ors
    Web --> Maps
    Excel[Infrastructure.Excel<br/>later] -.-> App
    Sqlite[Infrastructure.Sqlite<br/>later] -.-> App
    App --> Domain[OfferHub.Domain]
```

## Rationale

| Requirement | How the architecture addresses it |
|---|---|
| Data source not decided (mock / Excel / database) | Application defines repository interfaces (ports). Each data source is a separate Infrastructure project (adapter). The choice is made in one place: DI registration in `Program.cs`, driven by configuration. Domain and Application are untouched when a new source is added. |
| Pricing maintenance separated from quotation creation | Separate use-case areas (`Pricing/`, `Quotations/`) and separate UI pages per actor. |
| Prices can be updated without changing quotation functionality | Quotation logic depends only on `IPriceListRepository`, never on how prices are stored or maintained. |
| Quotation linked to the price version it was made on | `PriceListVersion` is immutable; a saved `Quotation` is a snapshot that stores `PriceListVersionId` per fraction, the prices used and the BV result. |
| Calculation in at most 2 seconds | BV calculation is pure in-memory domain logic without I/O, and is covered by unit tests. |
| Tablet use (could) | Responsive Blazor UI with Bootstrap. |

## UI choice

Blazor Web App with Interactive Server rendering was chosen over ASP.NET Core MVC and Blazor
WebAssembly: the core interaction (adjusting prices and seeing BV1/BV2/BV3 update immediately) needs
interactivity, which Blazor provides in C# without JavaScript, and Interactive Server avoids a
separate API project. The trade-off is that it requires a stable network connection.
