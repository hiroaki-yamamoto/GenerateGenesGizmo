---
id: spec
title: Detailed Specification Document
---

# Overview

This document defines the detailed technical specification for the
`GenerateGenesGizmo` RimWorld mod (Biotech DLC required), derived from
[req.md](./req.md).

The mod adds two Gizmos to any spawned building capable of storing
genepacks—including vanilla and modded gene banks and gene assemblers—allowing
players to generate arbitrary single-gene genepacks into the building or clear
all stored genepacks.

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
`CompGenepackContainer` on a spawned `Building`).

This guarantees automatic compatibility with modded gene banks, modded gene
assemblers, and any custom building that stores genepacks.

## Component Overview

```mermaid
flowchart TD
  B["Target Building (CompGenepackContainer)"] --> P["GizmoPatch (Harmony)"]
  P --> G1["Create Gizmo (Command_Action)"]
  P --> G2["Clear Gizmo (Command_ClearGenepacks)"]
  G2 --> CR["ClearIconRenderer / ClearIconLayout"]
  G1 --> W["Dialog_GenerateGenes (Window)"]
  W --> DC["DragSelectionController / DragSelectionMath"]
  W --> TL["TableColumnLayout"]
  W --> S["GenepackListState (Filter, Sort, Select)"]
  W --> SP["GenepackSpawnerService / GenepackSpawnCoordinator"]
  SP --> AD["CompGenepackContainerAdapter (IGenepackContainer)"]
  AD --> B
  G2 --> C["Dialog_MessageBox (Destructive Confirm)"]
  C --> AD
```

## Module Responsibilities

| Component | Responsibility |
| --- | --- |
| `GenerateGenesGizmoMod` | Registers Harmony patches once at startup. |
| `GenerateGenesGizmoTextures` | Preloads Create, Cancel, and Genepack icons. |
| `GizmoPatch` | Postfix on `CompGetGizmosExtra` adding Gizmos. |
| `IGenepackContainer` | Abstracts validity, capacity, store, clear ops. |
| `CompGenepackContainerAdapter` | Thread-safe adapter for building storage. |
| `GenepackCatalogEntry` | Immutable pure row entry with cached texts. |
| `GenepackListState` | Thread-safe filter, sort, selection, drag logic. |
| `DragSelectionMath` | Pure row hit-test, clamp, and auto-scroll math. |
| `TableColumnLayout` | Pure table column horizontal layout helper. |
| `ClearIconLayout` | Pure upper-right overlay bounds calculation. |
| `ClearIconRenderer` | Renders scaled Cancel overlay onto Gizmo icon. |
| `Command_ClearGenepacks` | Custom Gizmo drawing composite Clear icon. |
| `DragSelectionController` | Drives IMGUI drag capture and auto-scrolling. |
| `Dialog_GenerateGenes` | Renders modal window and dispatches actions. |
| `GenepackSpawnCoordinator` | Pure store-or-scatter coordination logic. |
| `GenepackSpawnerService` | Builds catalog entries and spawns genepacks. |

## Thread Safety and Performance

- RimWorld UI, map, and `Thing` mutations execute on the main game thread.
- `GenerateGenesGizmoMod` guards `Harmony.PatchAll` with `Interlocked.Exchange`
  so patching is idempotent and thread-safe.
- `GenepackListState` synchronizes mutable state with `System.Threading.Lock`
  and uses dense `bool[]` selection storage for O(1) unhashed lookups:
  - Filtered and sorted views are recomputed **only** when the search query,
    sort column, or sort direction changes (dirty-flag caching) and exposed as
    an immutable cached snapshot (`IReadOnlyList<GenepackCatalogEntry>`),
    giving O(1), zero-allocation, thread-safe reads per IMGUI event.
  - Header tri-state (`GetHeaderSelectionState`) is dirty-flag cached for O(1)
    frame reads.
  - Contiguous drag updates (`UpdateDragSelection`) run in O(|delta|)
    incrementally when catalog orders are unique and capacity is unchanged,
    falling back to full snapshot replay if capacity changes mid-drag.
- `CompGenepackContainerAdapter` synchronizes `TryStore` (atomic capacity check
  and insertion) and `ClearAll` with `Lock`.
- `GenepackCatalogEntry` preformats `ComplexityText` and
  `MetabolicEfficiencyText` at construction time, avoiding per-frame string
  allocations during row rendering.
- `Dialog_GenerateGenes` virtualizes scrolling in O(visibleCount) using direct
  index bounds rather than scanning skipped rows.
- `GenepackSpawnerService` reads `DefDatabase<GeneDef>.AllDefsListForReading`
  without copying the database and streams genepack instantiation lazily.

# Gizmo Specifications

Both Gizmos appear when selecting any spawned `Building` that possesses a
`CompGenepackContainer` component.

## Create Button (`Create genepacks`)

| Property | Specification |
| --- | --- |
| Label | `Create genepacks` (`GGG_CreateGenepacks_Label`) |
| Description | Localized (`GGG_CreateGenepacks_Desc`) |
| Icon | Custom asset: `GenerateGenesGizmo/GenerateGenes` |
| Visible | Spawned `Building` with `CompGenepackContainer` |
| Action | Validates adapter and opens `Dialog_GenerateGenes` |

## Clear Button (`Clear Gene Packs`)

| Property | Specification |
| --- | --- |
| Class | `Command_ClearGenepacks` (`Command_Action` subclass) |
| Label | `Clear Gene Packs` (`GGG_ClearGenepacks_Label`) |
| Description | Localized (`GGG_ClearGenepacks_Desc`) |
| Base Icon | Vanilla `ThingDefOf.Genepack.uiIcon` (fallback `BadTex`) |
| Overlay | `UI/Designators/Cancel`, upper-right (scale `0.42`, inset `2px`) |
| Visible | Spawned `Building` with `CompGenepackContainer` |
| Action | Validates adapter and opens destructive confirmation dialog |

### Clear Confirmation Dialog

- Rendered via RimWorld `Dialog_MessageBox` with `buttonADestructive: true`.
- Prompt message: `"Are you sure you want to delete all genepacks?"`
  (`GGG_ClearGenepacks_Confirm`).
- **OK button** (`GGG_Button_OK`): Re-checks `adapter.IsValid`, deletes and
  destroys all genepacks currently stored in the linked building, and closes
  the dialog.
- **Cancel button** (`GGG_Button_Cancel`): Closes the dialog without modifying
  stored genepacks.

# Selection Window Specification

The selection window (`Dialog_GenerateGenes`) inherits from `Verse.Window`.

## Window Chrome and Controls

- `InitialSize`: `740 × 640`.
- `doCloseX = true`, `forcePause = true`, `absorbInputAroundWindow = true`,
  `closeOnClickedOutside = false`.
- Contains the following vertical sections:
  1. **Title row**: Left-aligned `"Create genepacks"` title (`GameFont.Medium`)
     and right-aligned live capacity counter
     (`"Selected: {0} / {1} remaining slots"`, colored
     `ColorLibrary.RedReadable` when selected count exceeds remaining capacity,
     otherwise `ColoredText.SubtleGrayColor`).
  2. **Keyword search filter**: `QuickSearchWidget` with `noResultsMatched`
     feedback and hover tooltip (`GGG_Search_Tooltip`).
  3. **Scrollable genepack list table**: Synchronized header and row column
     layout computed via `TableColumnLayout` using the exact scroll viewport
     content width (reserving `16px` only when a vertical scrollbar is shown).
  4. **Footer action buttons**: **Generate** and **Cancel** buttons aligned to
     the right.

## Keyword Search Filter

- Matches against the displayed gene label (case-insensitive ordinal substring
  match).
- Clearing the search box restores the full gene list.
- Changing the search query cancels any active drag selection and updates the
  visible rows without discarding already-checked selections that are
  temporarily hidden by the filter.

## Table Columns and Interactions

| Column | Width | Sortable | Header Action |
| --- | --- | --- | --- |
| Name (with gene icon) | Flexible (min `120px`) | Yes | Cycles Name sort |
| Complexity | `105px` | Yes | Cycles Complexity sort |
| Metabolic Efficiency | `155px` | Yes | Cycles Metabolism sort |
| Selection Checkbox | `44px` | No | Toggles select/deselect |

### Sorting Behavior

Clicking the **Name**, **Complexity**, or **Metabolic Efficiency** header
cancels any active drag selection and cycles the sort state strictly in the
following order:

```mermaid
stateDiagram-v2
  [*] --> None
  None --> Ascending: Click header
  Ascending --> Descending: Click header
  Descending --> None: Click header
```

- Clicking a **different** sortable header switches the active sort column to
  the clicked column in `Ascending` state.
- Active sort column and direction are visually indicated in the header using
  `TexButton.ReorderUp` (`Ascending`) or `TexButton.ReorderDown`
  (`Descending`).
- Tie-breaking is deterministic: equal primary keys break ties by `Label`
  (ascending, `OrdinalIgnoreCase`), then `CatalogOrder` (ascending).
- When state is `None`, rows revert to the default `DefDatabase<GeneDef>`
  catalog order.

### Header Checkbox (Select All / Deselect All)

- Tri-state visual indicator using `Widgets.CheckboxOffTex` (`Unchecked`),
  `Widgets.CheckboxPartialTex` (`Partial`), or `Widgets.CheckboxOnTex`
  (`Checked`), with tooltip `GGG_Header_SelectAll_Tooltip`:
  - `Unchecked`: total `SelectedCount == 0`.
  - `Checked`: `SelectedCount > 0`, visible count `> 0`, and all visible rows
    are selected.
  - `Partial`: any other non-empty selection (including when only hidden rows
    are selected or a subset of visible rows is selected).
- Clicking the header checkbox cancels any active drag selection and applies:
  1. If all currently visible rows are selected: deselects all visible rows
     (preserving hidden selections).
  2. Else if total `SelectedCount >= remainingCapacity`: clears all selections
     (including hidden selections) so the player is never locked at capacity.
  3. Else: selects visible rows in visible order until `remainingCapacity` is
     reached.
- Plays checkbox audio feedback corresponding to the resulting
  `SelectionChange`.

### Row Click, Drag Selection, Auto-Scroll, and Audio

- Left-clicking anywhere inside a visible row's content area (excluding the
  vertical scrollbar) starts a drag selection session anchored on that row,
  toggling the anchor row's state as the target state (`Selected` or
  `Deselected`).
- Dragging vertically across visible rows applies the target state to the
  contiguous visible range `[anchor .. current]`:
  - Moving back toward the anchor restores rows outside the current range to
    their pre-drag selection state.
  - Crossing the anchor restores the previous side and applies the target state
    to the new side.
  - **Limit enforcement**: checking items beyond `remainingCapacity`
    (`max(0, StorageLimit - StoredCount)`) is blocked; unselected checkboxes
    render disabled once capacity is full.
- While dragging with the pointer above or below the list viewport, the scroll
  position automatically scrolls smoothly at `120 px/s` ramping linearly to
  `540 px/s` across `80 px` of overflow distance (delta time clamped to
  `0.1 s`), updating the drag range continuously during `Repaint` and
  `MouseDrag` events.
- Drag selection ends on mouse button 0 release, lost IMGUI hot control,
  search query change, sort change, empty visible list, or window close.
- Net selection transitions (`SelectionChange.Selected` /
  `SelectionChange.Deselected`) play `SoundDefOf.Checkbox_TurnedOn` or
  `SoundDefOf.Checkbox_TurnedOff`.

### Tooltip Behavior

- Hovering the mouse over any visible list row (when the pointer is inside the
  scroll viewport and no drag selection is active) displays the gene's detailed
  tooltip: `geneDef.LabelCap` colored with `ColoredText.TipSectionTitleColor`,
  followed by a blank line and `geneDef.DescriptionFull`.
- Tooltips use stable per-entry seeds (`0x47474700 ^ CatalogOrder`) so they
  update accurately while scrolling and clear immediately when the pointer
  leaves the viewport or starts dragging.

## Action Buttons

### Generate Button

- **Disabled condition**: Disabled when `SelectedCount == 0` OR (fail-safe)
  when `SelectedCount > remainingCapacity`.
- **On click**:
  1. Re-validates `_container.IsValid` (aborts and closes if invalid).
  2. Instantiates one single-gene `Genepack` per selected entry (ordered by
     original catalog order).
  3. Attempts to store each genepack inside the linked container via
     `IGenepackContainer.TryStore`.
  4. **Overflow fail-safe**: Any genepack rejected by the container is
     scattered near the building via `GenPlace.TryPlaceThing(..., Near)`; if no
     valid cell can accept it, the pack is destroyed cleanly
     (`DestroyMode.Vanish`).
  5. Closes the Window.

### Cancel Button and Close ("X") Button

- Ends any active drag selection (`PostClose`) and closes the Window
  immediately without spawning, modifying, or deleting any genepacks.

# Data Models and State

## Enums and Value Records

```csharp
public enum SortColumn {
  None = 0,
  Name = 1,
  Complexity = 2,
  MetabolicEfficiency = 3,
}

public enum SortDirection {
  None = 0,
  Ascending = 1,
  Descending = 2,
}

public enum SelectionHeaderState {
  Unchecked = 0,
  Checked = 1,
  Partial = 2,
}

public enum SelectionChange {
  None = 0,
  Selected = 1,
  Deselected = 2,
}

public readonly record struct SpawnResult(
  int StoredCount,
  int ScatteredCount);
```

## Row Entry Model (`GenepackCatalogEntry`)

`GenepackCatalogEntry` is RimWorld-independent so all list logic can be unit
tested without loading RimWorld runtime state. The corresponding `GeneDef` list
(`IReadOnlyList<GeneDef>`) is held separately and indexed by `CatalogOrder`.

| Property | Type | Description |
| --- | --- | --- |
| `CatalogOrder` | `int` | Zero-based index in `DefDatabase<GeneDef>` |
| `Id` | `string` | Stable unique identifier (`GeneDef.defName`) |
| `Label` | `string` | Display label (`LabelCap` or fallback `defName`) |
| `Complexity` | `int` | Gene complexity (`biostatCpx`) |
| `MetabolicEfficiency` | `int` | Metabolic impact (`biostatMet`) |
| `ComplexityText` | `string` | Preformatted complexity string |
| `MetabolicEfficiencyText` | `string` | Preformatted signed metabolism |

## Container Adapter Interface (`IGenepackContainer`)

To decouple UI and spawning logic from concrete RimWorld classes and support
unit testing, building interactions go through `IGenepackContainer`:

- `bool IsValid { get; }` — `true` when building is not destroyed, is spawned,
  and has a non-null `Map`.
- `int StorageLimit { get; }` — Maximum genepacks allowed (`maxCapacity >= 0`).
- `int StoredCount { get; }` — Current number of stored genepacks.
- `int RemainingCapacity { get; }` — Available slots calculated as
  `Math.Max(0, StorageLimit - StoredCount)`.
- `bool TryStore(Thing genepack)` — Thread-safely checks validity and capacity
  and attempts to insert a genepack.
- `void ClearAll()` — Thread-safely removes and destroys all stored genepacks.

# Edge Cases and Fail-Safes

| Case | Expected Behavior |
| --- | --- |
| Building destroyed (Window open) | Abort safely; end drag; close Window. |
| Building destroyed (Clear open) | Confirm OK re-checks `IsValid`; no-op. |
| Zero items selected | Disable the **Generate** button. |
| Remaining capacity == 0 | Block checking items; disable Generate. |
| Selection == remaining capacity | Block checking additional items. |
| Selection > remaining capacity | Highlight counter red; disable Generate. |
| Spawned > remaining capacity | Scatter excess; vanish if unplaceable. |
| Capacity changes mid-drag | Fall back to snapshot replay for range. |
| Search/sort/close during drag | End drag cleanly; preserve selections. |
| Hidden selected during search | Keep selected; header shows Partial. |
| Clear clicked on empty building | Still confirm; clearing is a no-op. |
| Modded gene banks / assemblers | Supported via `CompGenepackContainer`. |
| Cancel / "X" clicked | Close with zero side effects. |

# Required Resources and Localization

## Textures

- `Textures/GenerateGenesGizmo/GenerateGenes.png`: Custom `Generate genes`
  Gizmo icon.
- Clear Gizmo icon: composed at draw time from `ThingDefOf.Genepack.uiIcon`
  with vanilla `UI/Designators/Cancel` rendered in the upper-right corner.

## Keyed Strings (English & Japanese)

Provided in `Languages/English/Keyed/GenerateGenesGizmo.xml` and
`Languages/Japanese/Keyed/GenerateGenesGizmo.xml` with full key parity:

- `GGG_CreateGenepacks_Label`: `Create genepacks`
- `GGG_CreateGenepacks_Desc`:
  `Open a window to generate selected genepacks into this container.`
- `GGG_ClearGenepacks_Label`: `Clear Gene Packs`
- `GGG_ClearGenepacks_Desc`:
  `Delete all genepacks currently stored in this container.`
- `GGG_ClearGenepacks_Confirm`:
  `Are you sure you want to delete all genepacks?`
- `GGG_Button_Generate`: `Generate`
- `GGG_Button_Cancel`: `Cancel`
- `GGG_Button_OK`: `OK`
- `GGG_Column_Name`: `Name`
- `GGG_Column_Complexity`: `Complexity`
- `GGG_Column_MetabolicEfficiency`: `Metabolic Efficiency`
- `GGG_Header_SelectAll_Tooltip`:
  `Select or deselect all genepacks (up to remaining storage capacity).`
- `GGG_Status_SelectedCapacity`: `Selected: {0} / {1} remaining slots`
- `GGG_Search_Tooltip`: `Filter genes by name.`

# Verification and Testing Plan

## Unit Tests (`GenerateGenesGizmo.Tests`)

- `GenepackListStateTests`:
  - Case-insensitive keyword filtering and preservation of hidden selections.
  - Sort cycling (`None -> Ascending -> Descending -> None`) and column switch.
  - Capacity guard, zero capacity, and Generate fail-safe predicate.
  - Select-all / deselect-all, header tri-state caching and invalidation.
  - Contiguous drag selection (downward, upward, deselect, shrink,
    cross-anchor, capacity cap, mid-drag capacity change, visible order, reset
    on sort/search, invalid indices, persistence across reads,
    `SelectionChange` reporting).
  - Immutable snapshot stability and thread safety under concurrent mutations.
  - `GenepackCatalogEntry` preformatted numeric display strings.
- `DragSelectionMathTests`: Row hit-testing, viewport clamping, and edge
  auto-scroll velocity/clamping.
- `TableColumnLayoutTests`: Contiguous column distribution and minimum Name
  width enforcement.
- `ClearIconLayoutTests`: Upper-right scaled overlay bounds calculation.
- `GenepackSpawnCoordinatorTests`: Store-within-capacity and overflow scatter.
- `LocalizationAndResourceTests`: English key coverage, Japanese key parity,
  and valid PNG header for `GenerateGenes.png`.

## In-Game Verification (RimWorld 1.7 + Biotech)

1. Vanilla Gene Bank: Verify both Gizmos appear with correct icons.
2. Vanilla Gene Assembler: Verify both Gizmos appear and respect capacity.
3. Modded genepack container: Verify Gizmos appear without name-based checks.
4. Search, multi-column sort cycling, column alignment with/without scrollbar,
   and visual indicators work as specified.
5. Row click, drag selection (up/down/shrink/cross-anchor), edge auto-scroll,
   and checkbox audio feedback work smoothly.
6. Row hover displays detailed gene tooltip and suppresses it while dragging.
7. Generate spawns selected single-gene genepacks inside the building and
   closes the Window.
8. Overflow fail-safe scatters excess genepacks around the building cleanly.
9. Clear destructive confirmation dialog deletes all genepacks on OK and does
   nothing on Cancel.
10. Cancel and `"X"` close buttons leave building contents unchanged.

# Design Decisions and Notes

> [!NOTE]
> The Window's selection limit is enforced against the building's **remaining**
> storage capacity (`max(0, StorageLimit - StoredCount)`). If stored genepacks
> already occupy some or all slots, only the remaining free slots may be
> selected in the Window. The spawn-time overflow fail-safe remains in place to
> scatter excess genepacks around the building if capacity changes before
> generation executes.
