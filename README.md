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

Repository setup only. The .NET solution and projects have not been created yet; see
[docs/architecture.md](docs/architecture.md) for the planned structure.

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
```

Once the projects exist:

```bash
dotnet build            # build the solution
dotnet test             # run all tests
dotnet watch --project src/OfferHub.Web   # run the web app with hot reload
```

In VS Code: `Ctrl+Shift+B` builds, the `test` task runs the tests, and `F5` starts the web app.

## Folder structure

```
stena-offerhub/
├─ src/                 # production code (Domain, Application, Infrastructure.*, Web)
├─ tests/               # xUnit test projects
├─ docs/                # architecture, git workflow, diagrams for the report
│  └─ diagrams/         # use case, domain model, activity diagrams (Mermaid)
├─ samples/             # sample data files (.xlsx/.csv allowed here)
├─ .vscode/             # shared editor tasks, launch config and extension recommendations
├─ global.json          # pinned .NET SDK version
├─ Directory.Build.props    # shared build settings (nullable, warnings as errors)
├─ Directory.Packages.props # central NuGet package versions
├─ .editorconfig        # shared code style
├─ .gitattributes       # consistent line endings across OSes
└─ CLAUDE.md            # project context for Claude Code
```

## Contributing

See [docs/git-workflow.md](docs/git-workflow.md) for branching, commit conventions and pull requests.
