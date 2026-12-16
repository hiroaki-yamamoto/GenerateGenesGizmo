# GenerateGenesGizmo

[![Test](https://github.com/hiroaki-yamamoto/GenerateGenesGizmo/actions/workflows/test.yml/badge.svg)](https://github.com/hiroaki-yamamoto/GenerateGenesGizmo/actions/workflows/test.yml)

> [!WARNING]
> **Cheat Mod Warning:** This is a cheat-style mod that lets you spawn any
> genepack on demand for free—bypassing gene extraction, traders, quests, and
> RNG. Using it in a normal playthrough can spoil the balance, progression,
> and enjoyment of RimWorld's Biotech gene system. It is best suited for
> sandbox playthroughs, testing, modpack debugging, or players who
> intentionally want instant access to genes.

**GenerateGenesGizmo** is a RimWorld mod (Biotech DLC required) that adds
Gizmo buttons to any spawned building capable of storing genepacks—such as
vanilla Gene Banks, Gene Assemblers, and compatible modded containers—so you
can generate arbitrary single-gene genepacks or clear all stored genepacks at
once.

## Requirements

- **RimWorld:** 1.7
- **DLC:** Biotech (`Ludeon.RimWorld.Biotech`)
- **Mod Dependency:** Harmony (`brrainz.harmony`)

## Load Order

Load mods in the following order:

1. Harmony (`brrainz.harmony`)
2. Core (`Ludeon.RimWorld`)
3. Biotech (`Ludeon.RimWorld.Biotech`)
4. GenerateGenesGizmo (`HiroakiYamamoto.GenerateGenesGizmo`)

## Features

- **Universal Container Support:** Works automatically on any spawned building
  that stores genepacks (`CompGenepackContainer`), including vanilla Gene
  Banks, Gene Assemblers, and modded genepack storage buildings.
- **Create Genepacks Window (`Create genepacks`):**
  - Lists all loaded genes from Biotech and installed mods, showing each
    gene's icon, name, **Complexity**, and **Metabolic Efficiency**.
  - **Detailed Tooltips:** Hover over any row to view the gene's full
    description.
  - **Keyword Search:** Filter genes by name in real time while preserving
    selections hidden by the filter.
  - **Column Sorting:** Click **Name**, **Complexity**, or **Metabolic
    Efficiency** headers to cycle ascending, descending, and default order.
  - **Click & Drag Selection:** Click rows to toggle selection, drag
    vertically across rows (with automatic edge scrolling) to select or
    deselect ranges, or click the header checkbox to select/deselect visible
    genes up to the remaining capacity.
  - **Capacity Guard:** Displays `Selected: X / Y remaining slots` and limits
    selections to available container slots. If capacity changes before
    generation, any excess spawned genepacks scatter near the building.
  - **Single-Gene Genepacks:** Generates one single-gene genepack per checked
    gene directly inside the building.
- **Clear Stored Genepacks (`Clear Gene Packs`):**
  - Displays a confirmation dialog before permanently deleting all genepacks
    currently stored in the selected building.
- **Localization:** Includes English and Japanese UI translations.

## How to Use

1. Build or select any spawned Gene Bank, Gene Assembler, or compatible
   modded genepack container on your map.
2. **To generate genepacks:**
   - Click the **Create genepacks** Gizmo button (the game pauses while the
     window is open).
   - Search, sort, and check the genes you want up to the building's remaining
     capacity.
   - Click **Generate** to place the single-gene genepacks into the building,
     or **Cancel** / **X** to close without making changes.
3. **To clear stored genepacks:**
   - Click the **Clear Gene Packs** Gizmo button.
   - Click **OK** in the confirmation prompt to permanently delete all
     genepacks stored in that building, or **Cancel** to abort.

> [!NOTE]
> Deleting genepacks with **Clear Gene Packs** permanently destroys them and
> cannot be undone.

## Installation

1. Subscribe to **Harmony** and place/enable **GenerateGenesGizmo** in your
   RimWorld `Mods/` directory.
2. Enable **Harmony**, **Core**, **Biotech**, and **GenerateGenesGizmo** in
   the in-game Mods menu in the order listed under [Load Order](#load-order).
3. Restart RimWorld when prompted.

## Compatibility

- Automatically detects any building using RimWorld's `CompGenepackContainer`
  and reads all loaded `GeneDef` entries, providing out-of-the-box support
  for modded genes and modded genepack storage buildings.

## Authors & License

- **Authors:** Hiroaki Yamamoto, Gemini
- **License:** MIT License (see [LICENSE.md](LICENSE.md))
