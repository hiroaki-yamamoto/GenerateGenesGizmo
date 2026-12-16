---
id: spec
title: Detailed Specification Document
---

# Overview

This document defines the detailed technical specification for the
`GenerateGenesGizmo` RimWorld mod (Biotech DLC required), derived from
[req.md](./req.md).

The mod adds two Gizmos to any building capable of storing genepacks—including
vanilla and modded gene banks and gene assemblers—allowing players to generate
arbitrary genepacks into the building or clear all stored genepacks.

## Target Environment

| Item              | Value                       |
| ----------------- | --------------------------- |
| Game Version      | RimWorld 1.7 (Biotech DLC)  |
| Target Framework  | `net10.0`                   |
| RimWorld Ref Pkg  | `Krafs.Rimworld.Ref` 1.7.5028 |
| Patching Library  | `Lib.Harmony` 3.0.0-rc.11   |
| C# Nullability    | Enabled                     |
| Implicit Usings   | Enabled                     |

# Architecture and Design Principles

## Capability-Based Building Detection

Buildings eligible for the Gizmos must **not** be identified by `defName`,
label, or concrete class name. Instead, eligibility is determined purely by
whether the building possesses genepack storage capability (specifically
`CompGenepackContainer` or equivalent component interface).

This guarantees automatic compatibility with modded gene banks, modded gene
assemblers, and any custom building that stores genepacks.

## Component Overview

```mermaid
flowchart TD
  B["Target Building (CompGenepackContainer)"] --> P["Harmony Postfix Patch"]
  P --> G1["Create Gizmo (Command_Action)"]
  P --> G2["Clear Gizmo (Command_Action)"]
  G1 --> W["Dialog_GenerateGenes (Window)"]
  W --> S["GenepackListState (Filter, Sort, Select)"]
  W --> T["Vanilla Genepack Tooltip Renderer"]
  W --> SP["GenepackSpawnerService"]
  SP --> B
  G2 --> C["Confirmation Dialog"]
  C --> CL["Clear Stored Genepacks"]
  CL --> B
```

## Module Responsibilities

| Component                | Responsibility                                 |
| ------------------------ | ---------------------------------------------- |
| `ModEntry` / Harmony     | Registers Harmony patches at startup.          |
| `GizmoPatch`             | Appends Create and Clear Gizmos to buildings.  |
| `IGenepackContainer`     | Abstracts capacity, storage, and clear ops.    |
| `GenepackListState`      | Pure logic for filtering, sorting, selection.  |
| `Dialog_GenerateGenes`   | Renders window UI and dispatches user actions. |
| `GenepackSpawnerService` | Creates, stores, or scatters genepacks.        |
| `ClearIconRenderer`      | Draws composite icon for the Clear Gizmo.      |

## Thread Safety and Performance

- RimWorld UI, map, and `Thing` mutations execute on the main game thread.
- `GenepackListState` keeps filtering, sorting, and selection calculations
  isolated from RimWorld rendering and safe against re-entrant queries.
- Gene catalog data is read from `DefDatabase<GeneDef>.AllDefsListForReading`
  without copying the full database repeatedly.
- Filtered and sorted view lists are recomputed **only** when the search query,
  sort column, or sort direction changes (dirty-flag caching), avoiding
  per-frame allocations inside `DoWindowContents`.

# Gizmo Specifications

Both Gizmos appear when selecting any building that provides genepack storage
capability.

## Create Button (`Create genepacks`)

| Property | Specification                                        |
| -------- | ---------------------------------------------------- |
| Label    | `Create genepacks` (localized key)                   |
| Icon     | Custom resource: `Generate genes`                    |
| Visible  | When building has genepack storage capability        |
| Action   | Opens `Dialog_GenerateGenes` linked to the building  |

## Clear Button (`Clear Gene Packs`)

| Property | Specification                                              |
| -------- | ---------------------------------------------------------- |
| Label    | `Clear Gene Packs` (localized key)                         |
| Icon     | Vanilla genepack icon with scaled-down Cancel icon overlay |
| Overlay  | Cancel icon positioned in the upper-right corner           |
| Visible  | When building has genepack storage capability              |
| Action   | Opens confirmation dialog (see below)                      |

### Clear Confirmation Dialog

- Prompt message: `"Are you sure you want to delete all genepacks?"`
- **OK button**: Deletes all genepacks currently stored in the linked building
  and closes the dialog.
- **Cancel button**: Closes the dialog without modifying stored genepacks.

# Selection Window Specification

The selection window (`Dialog_GenerateGenes`) inherits from `Verse.Window`.

## Window Chrome and Controls

- Includes the standard `"X"` close button (`doCloseX = true`).
- Contains the following UI components:
  1. Keyword search filter text input.
  2. Scrollable genepack list table with column headers.
  3. **Generate** button.
  4. **Cancel** button.

## Keyword Search Filter

- Matches against the displayed genepack/gene name (case-insensitive substring
  match).
- Clearing the search box restores the full gene list.
- Changing the search query updates the visible rows without discarding
  already-checked selections that are temporarily hidden by the filter.

## Table Columns and Interactions

| Column               | Sortable | Header Action                      |
| -------------------- | -------- | ---------------------------------- |
| Name                 | Yes      | Cycles sort state for Name         |
| Complexity           | Yes      | Cycles sort state for Complexity   |
| Metabolic Efficiency | Yes      | Cycles sort state for Metabolism   |
| Selection Checkbox   | No       | Toggles select-all / deselect-all  |

### Sorting Behavior

Clicking the **Name**, **Complexity**, or **Metabolic Efficiency** header
cycles the sort state strictly in the following order:

```mermaid
stateDiagram-v2
  [*] --> None
  None --> Ascending: Click header
  Ascending --> Descending: Click header
  Descending --> None: Click header
```

- Clicking a **different** sortable header switches the active sort column to
  the clicked column in `Ascending` state.
- The active sort column and direction must be visually indicated in the
  header (e.g., ascending/descending arrow icon or indicator).
- When state is `None`, rows revert to the default catalog order.

### Header Checkbox (Select All / Deselect All)

- Clicking the selection column header toggles between selecting all and
  deselecting all.
- The current state must be visually indicated (checked, unchecked, or
  indeterminate/partial when only a subset is checked).
- When selecting all would exceed the building's remaining storage capacity
  (`max(0, StorageLimit - StoredCount)`), selection must stop at that remaining
  capacity and must not enable additional items beyond it.

### Row Checkbox Selection

- Multiple items may be checked simultaneously.
- Each row checkbox reflects whether that gene is currently selected.
- **Limit enforcement**: If checking an item would cause the selected count to
  exceed the building's remaining genepack storage capacity
  (`max(0, StorageLimit - StoredCount)`), the checkbox must not become enabled.

### Tooltip Behavior

- Hovering the mouse over any list item displays the same detailed tooltip
  used when inspecting genepacks during xenogene assembly in a vanilla gene
  assembler.
- Tooltips must display accurately while scrolling and must not remain stuck
  after moving the cursor away.

## Action Buttons

### Generate Button

- **Disabled condition (fail-safe)**: Disabled whenever the number of selected
  genepacks exceeds the building's remaining genepack storage capacity
  (`max(0, StorageLimit - StoredCount)`).
- **On click**:
  1. Instantiates the checked genepacks.
  2. Stores each spawned genepack inside the linked building.
  3. **Overflow fail-safe**: If any spawned genepacks exceed the building's
     remaining storage capacity, scatters the excess genepacks onto valid cells
     around the building (e.g., via `GenPlace.TryPlaceThing`).
  4. Closes the Window.

### Cancel Button and Close ("X") Button

- Closes the Window immediately without spawning, modifying, or deleting any
  genepacks.

# Data Models and State

## Sort State Types

```csharp
public enum SortColumn {
  None,
  Name,
  Complexity,
  MetabolicEfficiency,
}

public enum SortDirection {
  None,
  Ascending,
  Descending,
}
```

## Row Entry Model

| Field                | Type     | Description                          |
| -------------------- | -------- | ------------------------------------ |
| `GeneDef`            | `GeneDef`| Reference to the underlying gene def |
| `Label`              | `string` | Display name used for UI and search  |
| `Complexity`         | `int`    | Gene complexity (`biostatCpx`)       |
| `MetabolicEfficiency`| `int`    | Metabolic impact (`biostatMet`)      |

## Container Adapter Interface

To decouple UI and spawning logic from concrete RimWorld classes and support
unit testing, building interactions should go through a minimal adapter:

- `int StorageLimit { get; }` — Maximum genepacks allowed by the building.
- `int StoredCount { get; }` — Current number of stored genepacks.
- `int RemainingCapacity { get; }` — Available slots calculated as
  `Math.Max(0, StorageLimit - StoredCount)`.
- `bool TryStore( Thing genepack )` — Attempts to insert a genepack.
- `void ClearAll()` — Removes all stored genepacks from the building.

# Edge Cases and Fail-Safes

| Case                                  | Expected Behavior                    |
| ------------------------------------- | ------------------------------------ |
| Building destroyed while Window open  | Abort action safely; close Window.   |
| Remaining capacity == 0               | Block checking any items.            |
| Selection count == remaining capacity | Block checking additional items.     |
| Selection count > remaining capacity  | Disable the **Generate** button.     |
| Spawned count > remaining capacity    | Scatter excess around the building.  |
| Hidden selected items during search   | Keep selected; include in count.     |
| Clear clicked on empty building       | Still confirm; clearing is a no-op.  |
| Modded gene banks / gene assemblers   | Supported via capability detection.  |
| Cancel / "X" clicked                  | Close with zero side effects.        |

# Required Resources and Localization

## Textures

- `Generate genes` Gizmo icon (custom texture asset to be provided under
  `Textures/`).
- Clear Gizmo icon: composed from the vanilla genepack icon with a scaled-down
  vanilla Cancel icon rendered in the upper-right corner.

## Keyed Strings (English Default)

| Key (Suggested)                        | Default Text                          |
| -------------------------------------- | ------------------------------------- |
| `GGG_CreateGenepacks_Label`            | `Create genepacks`                    |
| `GGG_ClearGenepacks_Label`             | `Clear Gene Packs`                    |
| `GGG_ClearGenepacks_Confirm`           | `Are you sure you want to delete all genepacks?` |
| `GGG_Button_Generate`                  | `Generate`                            |
| `GGG_Button_Cancel`                    | `Cancel`                              |
| `GGG_Column_Name`                      | `Name`                                |
| `GGG_Column_Complexity`                | `Complexity`                          |
| `GGG_Column_MetabolicEfficiency`       | `Metabolic Efficiency`                |

# Verification and Testing Plan

## Unit Tests (Pure Logic)

- Keyword filtering matches case-insensitively and preserves hidden checks.
- Sort cycling follows `None -> Ascending -> Descending -> None` per column
  and resets to `Ascending` when switching columns.
- Selection guard prevents checking items past the building's remaining
  capacity (`max(0, StorageLimit - StoredCount)`).
- Fail-safe predicate disables Generate whenever selected count > remaining
  capacity.
- Select-all / deselect-all respects the remaining capacity.

## In-Game Verification (RimWorld 1.7 + Biotech)

1. Vanilla Gene Bank: Verify both Gizmos appear with correct icons.
2. Vanilla Gene Assembler: Verify both Gizmos appear and respect capacity.
3. Modded genepack container: Verify Gizmos appear without name-based checks.
4. Search, multi-column sort cycling, and visual indicators work as specified.
5. Row hover displays the same detailed tooltip as vanilla xenogene assembly.
6. Generate spawns selected genepacks inside the building and closes Window.
7. Overflow fail-safe scatters excess genepacks around the building cleanly.
8. Clear confirmation dialog deletes all genepacks on OK and does nothing on
   Cancel.
9. Cancel and `"X"` close buttons leave building contents unchanged.

# Design Decisions and Notes

> [!NOTE]
> The Window's selection limit is enforced against the building's **remaining**
> storage capacity (`max(0, StorageLimit - StoredCount)`). If stored genepacks
> already occupy some or all slots, only the remaining free slots may be
> selected in the Window. The spawn-time overflow fail-safe remains in place to
> scatter excess genepacks around the building if capacity changes before
> generation executes.
