# Stena OfferHub

Proof-of-concept quotation tool for Stena Recycling Denmark, developed as a bachelor project
(Global Business Engineering, software). OfferHub replaces an Excel-based quotation flow.

> **Data:** The prototype uses real Stena data (e.g. the fraction catalogue) to stay close to reality,
> so the GitHub repository must stay **private**. Stena's Excel workbooks and customer quotations are
> not committed; keep them locally in the git-ignored `tidligere tilbud/` folder.

## Actors

- **Sales Representative** registers a customer and waste fractions with expected volumes, retrieves
  current prices, calculates a quotation (including transport and containers), reviews BV1/BV2/BV3,
  adjusts prices manually and generates a customer-facing quotation (PDF).
- **Pricing Administrator** maintains price lists and price versions. Historical versions are kept.

## Status

Working so far (see [CLAUDE.md](CLAUDE.md) for details):

- BV1/BV2/BV3 calculation copied from the Excel workbook, and a versioned price list model.
- Quotation page `/quotations/new`: customer and pickup address, and fraction lines where each fraction is
  completed in one place: fraction, volume and price, **container** and **transport**.
- Address search with the nearest branch and driving distance, container suggestion and automatic transport
  item numbers (described below).
- Saving quotations (`/quotations`): each save also writes the customer PDF in Stena Recycling's design (logo, Stena
  blue), ready to e-mail; it can be downloaded again from the quotation. Saved quotations cannot be edited yet.
- From the user group meeting (21.10.2026): several price lists per customer with the price list number on every
  price, an overview of the fraction lines grouped by waste stream, adding several fractions at once, "Stena henter"
  as the default delivery, placement and emptying (fixed or on demand) per container, external receivers, only the
  container sizes in use (240/660/1100 L), only reliable bulk densities pre-filled, and three quotation formats to
  compare (see below).
- Not yet: editing saved quotations, fees, price list maintenance UI.

## Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download) (version pinned in `global.json`)
- [Git](https://git-scm.com/)
- [VS Code](https://code.visualstudio.com/) with the recommended extensions (VS Code prompts you
  when the folder is opened)

## Getting started

```bash
git clone https://github.com/<owner>/stena-offerhub.git
cd stena-offerhub
dotnet --version        # should match global.json
dotnet build            # build the solution
dotnet test             # run all tests
dotnet watch --project src/OfferHub.Web   # run the web app with hot reload
```

Open `http://localhost:5163/quotations/new`. In VS Code: `Ctrl+Shift+B` builds, the `test` task runs the
tests, and `F5` starts the web app. Saved quotations and their PDFs go to `src/OfferHub.Web/saved-quotations/`
(git-ignored; set by `Quotations` in `appsettings.json`, `InMemory` keeps them in memory only).

### Run from a folder (without VS Code)

To demo or use OfferHub without the .NET CLI, publish it to a folder with a launcher:

```powershell
./scripts/local/publish-local.ps1 -Destination "$HOME\Desktop\BPR\Tilbud"
```

The folder then holds `Start OfferHub.cmd` (starts OfferHub on `http://localhost:5180` and opens the browser),
`app\` (the published app) and `Gemte tilbud\` (saved quotations: `Tilbud 0001.json` and the PDF for the
customer, `Tilbud 0001 - <customer>.pdf`). Run the script again
after pulling changes; close the OfferHub window first. Saved quotations are never touched by the script.
The launcher runs in the Development environment, so address search and your user secrets (OpenRouteService key)
work as with `dotnet watch`. Add `-SelfContained` to bundle the .NET runtime (no .NET install needed).

### Send to testers (zip)

```powershell
./scripts/local/publish-local.ps1 -Destination "$HOME\Desktop\OfferHub test" -ZipPath "$HOME\Desktop\OfferHub.zip"
```

The zip (about 60 MB) is self-contained, holds `Vejledning.txt` (a short Danish guide) and leaves out saved
quotations. Testers unzip it and double-click `Start OfferHub.cmd`; they need 64-bit Windows, nothing else.
Your user secrets are not included, so distances are estimated unless you pass `-OpenRouteServiceApiKey <key>`,
which is readable by anyone with the zip: use a separate key for testers and revoke it afterwards.
The zip contains Stena's real prices; only share it with people Stena has approved.

### Map services (optional, free)

Address search works out of the box in Development. Real driving distances need a free OpenRouteService key;
without it, distances are estimated (see [Address, nearest branch and distance](#1-address-nearest-branch-and-distance)).

Which services are used is set under `Maps` in `appsettings.json`:

| Setting | Default | Alternatives |
|---|---|---|
| `Maps:AddressSearch` | `Adressevaelger` (Klimadatastyrelsen, free) | `GoogleMaps`, `None` |
| `Maps:Routes` | `OpenRouteService` (OpenStreetMap, free plan) | `GoogleMaps`, `None` |

Keys are stored as **user secrets** (outside the repository, never in `appsettings.json`):

```bash
# Adressevælger token from dataforsyningen.dk.
# Development uses Klimadatastyrelsen's public demo token (appsettings.Development.json); use your own for anything else.
dotnet user-secrets set "Adressevaelger:Token" "<token>" --project src/OfferHub.Web

# OpenRouteService key from openrouteservice.org (free, no payment card, 500 matrix requests per day).
dotnet user-secrets set "OpenRouteService:ApiKey" "<key>" --project src/OfferHub.Web

# Only if GoogleMaps is selected (needs Places API (New) and Routes API, and a billing account).
dotnet user-secrets set "GoogleMaps:ApiKey" "<key>" --project src/OfferHub.Web
```

Restart the app after setting a key. If a service fails, the error is logged and the page carries on by hand.

## How the quotation page works

A fraction line is completed top to bottom: **fraction → container → transport**. Everything that is filled in
automatically can be changed by the sales representative, and BV1/BV2/BV3 update on every change.

### 1. Address, nearest branch and distance

```mermaid
flowchart LR
    A[Sales rep types address] --> B[Adressevælger: suggestions]
    B --> C[Chosen address:<br/>position + postal code]
    C --> D[OpenRouteService: driving distance<br/>to all 17 branches in one request]
    D --> E[Nearest branch is pre-selected<br/>on every fraction, with its km]
    C --> F[Postal code gives the<br/>transport zone]
```

1. **Address search.** While the sales representative types, [Adressevælger](https://confluence.kds.dk/pages/viewpage.action?pageId=234782998)
   (Klimadatastyrelsen's official address register, the free replacement for DAWA) suggests Danish addresses.
   Type the postal code or town for the best matches, e.g. "Torvet 1, 8500".
2. **Position.** The chosen address is looked up for its postal code and position. Adressevælger returns the
   position in UTM zone 32 (EPSG:25832); `GeoPoint.FromUtm` converts it to latitude/longitude. The conversion
   is tested against PROJ.
3. **Distance to the branches.** One OpenRouteService matrix request gives the one-way driving distance from
   the customer to each of Stena's 17 Danish branches (`SampleBranches`, positions from stenarecycling.com).
4. **Nearest branch.** Every fraction is sent to the nearest branch by default. The branch list on the fraction
   is sorted by distance and shows the km; choosing another branch uses that branch's distance. The km field
   can always be corrected by hand.
5. **Without a route service** (no key, or the request fails), the distance is estimated as the straight-line
   distance × 1.3 and marked *"anslået"*. Without address search, the address and the km are typed by hand.

The distance and the zone pick the transport item number:

- **Distance bands** ("Ophaler og kran"): the smallest band that covers the distance, e.g. 37 km gives
  834140 *"Ophaler FV byt/tøm - 40 Km"*. Beyond the last band, the last band is used.
- **Zones** ("Komprimatorbil", "Liftbil"): the zone of the pickup postal code, from the workbook sheets
  "Zoner k-bil" and "Zoner liftbiler", e.g. 8500 is zone 2 for compactor trucks.

### 2. Container suggestion: which container is best

`ContainerAdvisor` compares every container size and suggests the one with the **lowest total cost per year:
rent + emptyings**. Emptyings are included because they usually cost much more than the rent: a small container
is cheap to rent but needs many trips, a large one needs few trips but costs more to rent and may stand half
empty.

**Input:** yearly weight (kg), bulk density (kg/L), emptying (on demand or fixed), and "Plads til" (the largest
container there is room for at the customer).

**For each container size:**

1. **Yearly volume** = yearly weight ÷ density.
2. **Usable volume** = 80 % of the capacity (containers are never filled completely).
3. **Emptyings and number of containers:**
   - *On demand* ("efter bestilling"): one container, emptied when full.
     Emptyings per year = yearly volume ÷ usable volume, rounded up.
   - *Fixed* (2×/week, weekly, every 14 days, every 4 weeks): emptyings are fixed (104, 52, 26, 13). Number of
     containers = volume per emptying ÷ usable volume, rounded up.
4. **Is it allowed?** A size is left out if:
   - it is larger than "Plads til" allows (mini / midi / maxi),
   - more units are needed than make sense at one customer (6 mini, 3 midi/maxi),
   - on demand, it would be full more than 26 times a year (more often than every other week),
   - a full container would weigh more than its limit,
   - there is no standard emptying service for it (4.5 and 8 m³ midicontainers).
5. **Price per emptying:** the vehicle that empties the size (see the table below), priced from the transport
   tariff with the fraction's distance and the address' zone. Until the address is known, the cheapest variant
   is used and the page says the emptying price is estimated.
6. **Total per year** = rent per month × 12 × containers + emptyings × containers × price per emptying.

The sizes are sorted by total cost. The **three cheapest are shown** with their calculation; the cheapest is
marked *"Anbefalet"*. **"Brug"** selects the container, the number of containers, the vehicle and the trips
per year. If no size is allowed, the closest one is shown with a warning (choose fixed emptying or more room).

**Worked example** (cardboard, 500 kg a year, on demand, customer in 8500 Grenaa, 4.2 km from Stena Grenaa;
estimated prices):

| Container | Emptyings/year | Rent/year | Emptyings/year (kr.) | Total/year |
|---|---|---|---|---|
| **1 × 1100 L mini** | 19 (16,667 L ÷ 880 L) | 55.50 × 12 = 666 | 19 × 110 = 2,090 | **2,756** ✔ |
| 1 × 6 m³ midi | 4 | 262.55 × 12 = 3,151 | 4 × 400 = 1,600 | 4,751 |
| 1 × 28 m³ maxi | 1 | 369.52 × 12 = 4,434 | 1 × 775 = 775 | 5,209 |

**Which vehicle empties which container** (`TransportAdvisor`, our reading of the catalogue):

| Container | Vehicle | Service |
|---|---|---|
| 240 / 660 / 1100 L mini, 6 / 10 / 12 / 16 m³ midi | Komprimatorbil | "Tømning [size] mini-/midicontainer" of the same size |
| Other minicontainers (120 / 400 / 770 L) | Liftbil | "Transport 1. enhed liftbil" |
| Maxicontainers (15-39 m³) | Ophaler og kran | "Ophaler FV byt/tøm" |
| 4.5 and 8 m³ midi | – | No standard emptying item, so no suggestion |

Choosing a container (by hand or with "Brug") also selects the vehicle and service under *Kørsel*. A transport
the sales representative chose by hand is not overwritten.

### 3. Where the data and prices come from

| Data | Source | Real or estimated |
|---|---|---|
| Fraction catalogue (718 item numbers, waste streams) | Workbook sheet "Opdatering 05.24" → `FractionCatalogue` | Real |
| Fraction prices | Stena's export "Priser og prislister" (12.10.26) → `StenaPrices.csv` → `StenaPriceLists` | Real; every price list in the export (about 1,100). The sales rep adds the customer's lists; each fraction gets its price from the first list (lowest number) that has it, otherwise from list 15000. **Assumption:** terminal price = list 4, branch price = list 6, same price for segments A-D |
| Container sizes and Stena's monthly rent | "Kapacitet_og_enhed_opdateret" → `SampleContainerTypes` | Real; minicontainers only 240, 660 and 1100 L (the sizes in use, user group 21.10.2026) |
| External receivers | `SampleExternalReceivers` | **Empty** until Stena sends its list of receivers and which items go where; until then the receiver and its address are typed on the fraction line |
| Container weight limits | `SampleContainerTypes` | **Assumption:** mini 0.4 kg/L (EN 840), maxi 10 t, midi none |
| Transport item numbers, distance bands | Workbook sheet "Opdatering 05.24" → `TransportCatalogue` | Real |
| Transport zones per postal code | Workbook sheets "Zoner k-bil" and "Zoner liftbiler" → `PostalCodeZones` | Real |
| Transport prices per trip | `SampleTransportTariff` | **Estimated**, fitted to the workbook example (10 km = 900, 60 km crane = 1,800); customer price = cost + 10 % |
| Branches and positions | stenarecycling.com ("Find filial") → `SampleBranches` | Real; the mapping to the workbook's branch codes is partly our assumption |
| Bulk densities | Stena's study "Undersøgelse af nøgletal for enkelte fraktioner" → `DensityKeyFigures` | Real, but see the warning below |
| Addresses and driving distances | Adressevælger, OpenRouteService (live) | Real |

All prices follow the workbook's sign convention: negative = the customer pays Stena. Estimated prices are
replaced by plugging in Stena's real price lists and tariff behind the same repository interfaces; nothing in
the calculation changes.

### ⚠️ Bulk density must be checked and corrected

The container suggestion is only as good as the **bulk density (vægtfylde)**. Yearly volume = weight ÷ density,
so a density that is half of the real one gives twice the volume and a much too large container.

- Key figures exist **only for paper/cardboard, plastic and ØVA** (waste streams 4, 5 and 7). They come from a
  study of **household waste from apartment blocks** (2022), not from industrial customers. Industrial cardboard
  (baled, flattened or loose) can weigh very differently.
- **Metals, hazardous waste, electronics and batteries have no key figure**: the sales representative must
  enter a density, otherwise there is no suggestion.
- The user group (21.10.2026) found the figures usable only for uniform fractions. So only **corrugated cardboard,
  newspapers and office paper** (not baled or shredded) are pre-filled, as *"vejledende"*. For the other fractions
  the figure is shown as *"usikkert"* and is only used when the sales representative clicks "Brug … som
  udgangspunkt".
- The field can always be changed, and the suggestion says which density it is based on.

**To do with Stena:** collect realistic densities per fraction for industrial customers (and confirm the weight
limits and the vehicle rules above), so the suggestions can be trusted without manual correction.

### 4. Quotation formats

The user group asked for two or three formats of the customer's quotation to compare (21.10.2026). The sales
representative picks one under *"Til kunden"*; on a saved quotation all three can be viewed and downloaded as PDF
(`/quotations/{id}?layout=…`, `/quotations/{id}/pdf?layout=…`). `CustomerDocument` builds the tables, so the
page and the PDF always show the same.

| Format | Content | For |
|---|---|---|
| Pr. fraktion | Each fraction, then its containers (with placement) and emptyings (fixed or on demand), with a subtotal | Anne's suggestion: fraction first |
| Samlet pr. affaldsstrøm | Fractions per waste stream; containers summed per size and emptyings per service | Long quotations (about 30 lines) on few pages |
| Fraktioner, materiel og transport hver for sig | One table each, as in the workbook's price appendix | The format used until now (and for older saved quotations) |

## Folder structure

```
stena-offerhub/
├─ src/                 # production code (Domain, Application, Infrastructure.*, Web)
├─ tests/               # xUnit test projects, one per production project
├─ docs/                # architecture, git workflow, diagrams for the report
│  └─ diagrams/         # use case, domain model, activity diagrams (Mermaid)
├─ samples/             # sample data files (.xlsx/.csv allowed here)
├─ scripts/local/       # publish OfferHub to a local folder with a launcher
├─ .vscode/             # shared editor tasks, launch config and extension recommendations
├─ global.json          # pinned .NET SDK version
├─ Directory.Build.props    # shared build settings (nullable, warnings as errors)
├─ Directory.Packages.props # central NuGet package versions
├─ .editorconfig        # shared code style
├─ .gitattributes       # consistent line endings across OSes
└─ CLAUDE.md            # project context for Claude Code
```

The data sources are separate projects behind ports in `OfferHub.Application`, selected in `Program.cs`:
`Infrastructure.InMemory` (sample data), `Infrastructure.FileSystem` (saved quotations and PDFs),
`Infrastructure.QuestPdf` (customer PDF), `Infrastructure.Adressevaelger` (address search),
`Infrastructure.OpenRouteService` (driving distances) and `Infrastructure.GoogleMaps` (paid alternative for both).
See [docs/architecture.md](docs/architecture.md).

## Contributing

See [docs/git-workflow.md](docs/git-workflow.md) for branching, commit conventions and pull requests.
