# CLAUDE.md

Context for Claude Code. Shared by both developers, so keep it accurate and short.

## Project

Stena OfferHub: a proof-of-concept quotation tool for Stena Recycling Denmark (bachelor project),
replacing an Excel-based flow. C# / .NET 10, UI in Blazor Web App (Interactive Server).

Actors: **Sales Representative** (creates quotations, sees BV1/BV2/BV3, adjusts prices, generates PDF)
and **Pricing Administrator** (maintains price lists and price versions; history is kept).

Out of scope: integration with ERP/CRM/NAV.

## Status

Only the repository setup exists. Projects under `src/` and `tests/` are not created yet.
Planned structure: see `docs/architecture.md`.

## Architecture rules

- Dependencies point inward: `Web -> Application -> Domain`, `Infrastructure.* -> Application -> Domain`.
- `OfferHub.Domain` has **no** project or package dependencies.
- `OfferHub.Application` defines repository interfaces (ports), e.g. `IPriceListRepository`,
  `IQuotationRepository`. It never references Infrastructure or Web.
- Each data source is its own project: `OfferHub.Infrastructure.InMemory` (now),
  `OfferHub.Infrastructure.Excel` (ClosedXML) or `OfferHub.Infrastructure.Sqlite` (EF Core) later.
- The data source is selected in **one place only**: DI registration in `OfferHub.Web/Program.cs`,
  driven by the `DataSource` setting in `appsettings.json`.
- Pricing maintenance (`Application/Pricing`) is separate from quotation creation (`Application/Quotations`).
- `PriceListVersion` is immutable; a price change creates a new version. A `Quotation` stores the
  `PriceListVersionId` it was calculated on.
- BV calculation is pure domain logic (no I/O); it must stay well under the 2-second requirement.
- UI must be usable on a tablet (responsive layout, touch-friendly controls).

## Confidentiality

Only fictitious data in the repository. Never commit real prices, margins, customers or Excel files
from Stena. Spreadsheets/CSV are git-ignored except in `samples/` (fictitious only).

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
