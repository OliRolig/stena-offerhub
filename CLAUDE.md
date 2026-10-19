# CLAUDE.md

Context for Claude Code. Shared by both developers, so keep it accurate and short.

## Project

Stena OfferHub: a proof-of-concept quotation tool for Stena Recycling Denmark (bachelor project),
replacing an Excel-based flow. C# / .NET 10, UI in Blazor Web App (Interactive Server).

Actors: **Sales Representative** (creates quotations, sees BV1/BV2/BV3, adjusts prices, generates PDF)
and **Pricing Administrator** (maintains price lists and price versions; history is kept).

Out of scope: integration with ERP/CRM/NAV.

## Status

Solution skeleton exists (structure: see `docs/architecture.md`). Implemented so far:

- BV calculation in `OfferHub.Domain/Quotations` (`BvCalculator`).
- Price list model in `OfferHub.Domain/Pricing`, use cases `PriceListAdministration` (Pricing Administrator)
  and `PriceLookup` (Sales Representative), and an in-memory repository with sample data.
- Fraction catalogue: Stena's 718 real fractions (item number, description, waste stream) in
  `Infrastructure.InMemory/Pricing/FractionCatalogue.cs`, generated from the workbook's "Opdatering 05.24" sheet.
  Prices are real: `StenaPriceLists` reads the embedded `Pricing/StenaPrices.csv`, the latest "Afhentet pris" per
  price list and item number from Stena's export "Priser og prislister - Data trukket d. 12.10.26" (in the git-ignored
  `Dokumenter/`; department rows and per-piece rows left out), and publishes every list in it (about 1,100).
  The sales rep adds the customer's price lists; each fraction is priced from the first of them that has it
  (`PriceListRules.InPriorityOrder`), and the price list number is shown and saved per fraction.
  Assumptions (confirm with Stena): terminal price = list 4, branch price = list 6, same customer price for A-D.
  Transport and container rent are not on price lists yet (the export's per-piece rows were left out).
- On a fraction line the sales representative picks the waste stream first, then the fraction (as in Excel).
- Container suggestion (`Domain/Containers/ContainerAdvisor`): from yearly kg, bulk density and pickup frequency
  (on demand or fixed). Densities come from Stena's study "Undersøgelse af nøgletal for enkelte fraktioner"
  (`DensityKeyFigures`, only paper/cardboard, plastic and ØVA); other fractions need a density entered by hand.
  Only guideline figures (corrugated cardboard, newspapers, office paper; not baled/shredded) are pre-filled; the
  others are "uncertain" and only offered (user group 21.10.2026). Assumptions: containers are planned 80 % full; on demand a container should be full at most every other week.
  Container sizes and Stena's monthly rental cost come from `IContainerTypeRepository`
  (`Infrastructure.InMemory/Containers/SampleContainerTypes`, curated from "Kapacitet_og_enhed_opdateret";
  minicontainers only 240/660/1100 L, the sizes in use).
  Setups are ranked on yearly rent + emptyings (trip price from the tariff for the line's distance/zone; cheapest
  variant while unknown); sizes without an emptying service are left out, and the top 3 are shown. Weight limits
  are assumptions (mini 0.4 kg/L per EN 840, maxi 10 t, midi none). The sales rep limits sizes by room at the
  customer ("Plads til"). Size class is set per container: Stena's 16 m³ midi is larger than its 15 m³ maxi.
- Quotation page `/quotations/new` (`NewQuotation.razor`): customer with pickup address, and fraction lines
  that each hold their own container and transport (wish from Stena, Oct 2026), prices pre-filled
  (adjustable), live BV1/BV2/BV3. State lives in `Application/Quotations/QuotationDraft`; the page only binds
  to it. Fields "Udarbejdet af" and "Bemærkninger og betingelser" go on the customer quotation.
  From the user group (21.10.2026): lines are named "fraction (item no.)", foldable, and listed in an overview
  grouped by waste stream (left on wide screens); several fractions of a waste stream can be added at once.
  Delivery per fraction: "Stena henter" (default) or "Kunden leverer selv" (no transport). Per container:
  placement at the customer and emptying (fixed or on demand). The fraction goes to a branch or an external
  receiver (`IExternalReceiverRepository`, empty until Stena's list arrives; typed by hand meanwhile, distance
  from `BranchFinder.FindDistanceAsync`).
- Quotation formats (`Domain/Quotations/QuotationLayout`, built by `Application/Quotations/CustomerDocument` for both
  the page and the PDF): per fraction, by waste stream (summed), or sections (the old format; default for older
  files). Chosen on the draft, saved on the quotation; `?layout=` previews/downloads the others.
- Saved quotations: `Application/Quotations/QuotationArchive` saves a draft as a `Domain/Quotations/Quotation`
  snapshot (prices, `PriceListVersionId` per fraction and BV as saved; numbered 1, 2, ...; saving the same draft
  again replaces it), then the customer PDF. Ports `IQuotationRepository`, `IQuotationPdfStore` and
  `IQuotationPdfRenderer`. `Infrastructure.FileSystem` writes `Tilbud 0001.json` and `Tilbud 0001 - <customer>.pdf`
  per quotation (`Quotations:Storage` = `Folder`, `Quotations:Folder`); `InMemory` keeps them in memory. A locked PDF
  (open in a viewer) does not stop the save; the page warns. Pages: `/quotations` (list), `/quotations/{id}` (customer
  view, also printable) and `/quotations/{id}/pdf` (download). Saved quotations cannot be edited or reopened yet.
- Customer PDF (`Infrastructure.QuestPdf/QuestPdfQuotationRenderer`): Stena Recycling's logo (from the quotation
  workbook) and logo blue `#007DC5`, sections and links as on the workbook's "Tilbud til kunden" sheet; no cost
  prices or BV. QuestPDF Community license: fine for this student prototype, production at Stena needs a paid license.
- Local run from a folder: `scripts/local/publish-local.ps1 -Destination <folder>` publishes to `<folder>\app` and
  copies `Start OfferHub.cmd`, which saves quotations in `<folder>\Gemte tilbud`. `-ZipPath <zip>` also makes a
  self-contained zip for testers (with `Vejledning.txt`, without saved quotations).
- Transport (`Domain/Transport/TransportTariff`): category → service as in the workbook; the item number
  follows from the distance band ("- 40 Km") or the postal-code zone ("Zoner liftbiler"/"Zoner k-bil").
  Catalogue and zones are generated from the workbook; prices in `SampleTransportTariff` are estimates.
- Branches (`Infrastructure.InMemory/Sites/SampleBranches`, from stenarecycling.com). Two ports in
  `Application/Maps`: `IAddressSearch` and `IRouteDistanceService`, chosen by `Maps:*` in `appsettings.json`
  (keys in user secrets). Defaults are free: `Infrastructure.Adressevaelger` (Klimadatastyrelsen; replaces DAWA,
  which closed in 2026; positions come in EPSG:25832 and are converted by `GeoPoint.FromUtm`) and
  `Infrastructure.OpenRouteService`. `Infrastructure.GoogleMaps` is the paid alternative. Without a route
  service `BranchFinder` estimates distances (straight line x 1.3).
  Assumption: distance bands use the one-way distance from the pickup address to the receiving branch.
- UI text is Danish (end users are Danish sales representatives); code stays English.

## Price list rules

- A `PriceList` has a number and immutable, dated `PriceListVersion`s; a new version cannot be back-dated.
  The version valid on the quotation date applies.
- Each fraction has a terminal and a branch cost price and a customer price per segment (A-D).
- A customer can have several price lists: the **lowest number** wins. No price list means 15000 (safety
  default); 15 is the small-customer list. (Assumption from the interview with Stena; confirm if in doubt.)
  Per fraction, the lists are searched lowest number first and the first one with the fraction applies; 15000 is
  always searched last (`PriceListRules.InPriorityOrder`).
- Not modelled yet: east/west terminal prices, index-based ("Skarp pris") prices, segment from BV3.

## BV calculation

`BvCalculator` deliberately copies the formulas of the current Excel quotation workbook
("Kalkulationsskema" sheet), including its quirks, so results match Excel one-to-one:

- BV1 = fraction BV1 + |fees| + internal transport
- BV2 = fraction BV1 + |fees| + transport profit + container profit (internal transport **not** included)
- BV3 = BV2 + handling costs (hardcoded -0.08 DKK/kg when branch differs from terminal)
- Sign convention as in the workbook: negative = the customer pays Stena; fees are entered as positive.

Do not "fix" these formulas without agreement from Stena; cell references are noted in code comments.

## Architecture rules

- Dependencies point inward: `Web -> Application -> Domain`, `Infrastructure.* -> Application -> Domain`.
- `OfferHub.Domain` has **no** project or package dependencies.
- `OfferHub.Application` defines repository interfaces (ports), e.g. `IPriceListRepository`,
  `IQuotationRepository`. It never references Infrastructure or Web.
- Each data source is its own project: `OfferHub.Infrastructure.InMemory` (now), `OfferHub.Infrastructure.FileSystem`
  (saved quotations), `OfferHub.Infrastructure.Excel` (ClosedXML) or `OfferHub.Infrastructure.Sqlite` (EF Core) later.
- The data source is selected in **one place only**: DI registration in `OfferHub.Web/Program.cs`,
  driven by `DataSource` (price data) and `Quotations:Storage` (saved quotations) in `appsettings.json`.
- Pricing maintenance (`Application/Pricing`) is separate from quotation creation (`Application/Quotations`).
- `PriceListVersion` is immutable; a price change creates a new version. A `Quotation` stores, per fraction, the
  `PriceListVersionId` it was calculated on.
- BV calculation is pure domain logic (no I/O); it must stay well under the 2-second requirement.
- UI must be usable on a tablet (responsive layout, touch-friendly controls).

## Data

The prototype should be close to reality, so real Stena data (fraction catalogue, prices) may be used in code.
The GitHub repository must therefore stay private. Stena's workbooks and customer quotations are not committed:
they live locally in the git-ignored `tidligere tilbud/` folder (e.g. the current quotation workbook).
Quotations saved while developing land in the git-ignored `src/OfferHub.Web/saved-quotations/`.

## Code style

- All code, comments, commit messages and docs in English.
- Follow `.editorconfig`: file-scoped namespaces, `_camelCase` private fields, `I` prefix for interfaces,
  `Async` suffix for async methods, braces always.
- Nullable reference types are on; warnings are errors.
- Use `decimal` for money and quantities. Currency is DKK.
- Tests: xUnit, one test project per production project, test names `Method_Scenario_ExpectedResult`.

## Git

- `main` is always working. Work on `feature/OH-<id>-short-description` branches, merge via PR
  reviewed by the other developer.
- Conventional Commits: `feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `chore:`.
- Details: `docs/git-workflow.md`.

## Commands

```bash
dotnet build                               # build
dotnet test                                # run tests
dotnet watch --project src/OfferHub.Web    # run the web app
dotnet format                              # apply code style
```
