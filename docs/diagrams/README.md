# Diagrams

UML diagrams for the report, written in PlantUML so they are versioned as text next to the code.
Exported PNGs go to `out/`; commit them so the diagrams can be viewed on GitHub and linked from
`docs/architecture.md`.

| File | Diagram |
|---|---|
| `01_use_case_diagram.puml` | Use case diagram |
| `02_activity_create_quotation.puml` | Activity diagram, UC1 |
| `03_activity_maintain_pricing.puml` | Activity diagram, UC4 |
| `04_ssd_create_quotation.puml` | System sequence diagram, UC1 |
| `05_domain_model.puml` | Domain model |
| `style.iuml` | Shared colours and fonts, included by every diagram |

## Setup (once)

1. Install the **PlantUML** extension (`jebbs.plantuml`). VS Code suggests it when the repo is opened.
2. Install **Java** 17+, e.g. `winget install EclipseAdoptium.Temurin.21.JRE` (Mac: `brew install temurin`).
3. Install **Graphviz** (used by use case and class diagrams): `winget install Graphviz.Graphviz`
   (Mac: `brew install graphviz`).
4. Restart VS Code.

The extension settings live in the root `.vscode/settings.json`.

## Usage

- **Live preview:** open a `.puml` file and press `Alt+D` (Mac: `Option+D`).
- **Export PNG:** right-click in the file and choose *Export Current Diagram*. The image is written to `out/`.
- **Change colours/fonts for all diagrams:** edit `style.iuml`.
- **Smaller images:** lower `skinparam dpi 200` in `style.iuml` (e.g. to 150).

## Quick syntax

- Use case: `actor "Name" as A`, `usecase "UC6\nName" as UC6`, `A -- UC6`, `UC7 .> UC1 : <<extend>>`
- Domain model: `class Name { attribute }`, `A "1" -- "0..*" B : label >`, composition `*--`
- Activity: `|Swimlane|`, `:Action;`, `if (Question?) then (yes) ... else (no) ... endif`
- Sequence: `A -> B : message()`, reply `B --> A : reply`, `loop`, `opt`, `alt ... else ... end`

Documentation: https://plantuml.com
