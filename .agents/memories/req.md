---
id: req
title: Requirements Definitions Document
---

# Overview

This project aims to create a Gizmo for RimWorld (with the Biotech DLC
installed) that spawns arbitrary single-gene genepack items in gene banks or
gene assemblers capable of storing genepacks.

# Required Resources

- Gizmo icon
  - Generate genes (`Textures/GenerateGenesGizmo/GenerateGenes.png`)
- Localization
  - English (`Languages/English/Keyed/GenerateGenesGizmo.xml`)
  - Japanese (`Languages/Japanese/Keyed/GenerateGenesGizmo.xml`)

# Notes

> [!WARNING]
> Gene banks and gene assemblers capable of storing genepacks include those
> added by mods. Do not distinguish them by name; instead, distinguish them by
> whether they have the capability to store genepacks.

# Non-Functional Requirements

- Add the following Gizmos when clicking a spawned gene bank or gene assembler
  building capable of storing genepacks:
  - Create genepacks (hereafter, the Create button)
  - Clear stored genes (Clear Gene Packs) (hereafter, the Clear button)
    - The icon for this Gizmo is the vanilla genepack icon with a scaled-down
      vanilla Cancel icon displayed in the upper-right corner.

- A modal selection window for genepacks to generate (hereafter, the Window)
  that pauses the game while open and absorbs input around the window. It
  provides the following components:
  - A title row showing the window title and a live selected-count versus
    remaining-capacity indicator (highlighted in red when selection exceeds
    remaining capacity)
  - A keyword search filter with a tooltip and no-results feedback
  - A scrollable list of genepacks with columns for name (including the gene
    icon), complexity, metabolic efficiency (with explicit `+` sign for
    positive values), and selection checkbox
    - When hovering the mouse over a list item (while not drag-selecting),
      display the detailed gene tooltip (title and full gene description).
    - Clicking the name, complexity, or metabolic efficiency header column
      toggles ascending/descending sort and clearing the sort, with the current
      sort state visually indicated.
    - Clicking the selection checkbox column header toggles selecting/
      deselecting visible items (or clears all selections when already at
      capacity), with tri-state visual indication (unchecked, partial, checked)
      and a tooltip.
    - Clicking a row toggles its selection, and dragging vertically across rows
      selects or deselects a contiguous range of items. Dragging above or below
      the list viewport automatically scrolls the list.
    - Selection transitions play the standard RimWorld checkbox audio feedback.
  - A Generate button
  - A Cancel button
  - A standard "X" close button on the window

# Functional Requirements

- Clicking the Create button opens the Window (if the Building is still valid).
- The Window presents the components specified in the Non-Functional
  Requirements.
  - The number of selectable genepacks must not exceed the remaining genepack
    storage capacity (`max(0, StorageLimit - StoredCount)`) of the building
    linked to the Gizmo (hereafter, the Building). If selecting an item would
    exceed remaining capacity, selecting it (via click, drag, or select-all)
    must not enable its checkbox.
  - Drag selection toggles the anchor row and applies that target state across
    the contiguous visible range from the anchor to the pointer, restoring
    pre-drag selections when shrinking or crossing the anchor. Active drag
    selection ends on mouse release, search/sort change, empty visible list, or
    window close.
  - The Generate button is disabled when zero genepacks are selected and, as a
    fail-safe, whenever the number of selected genepacks exceeds the Building's
    remaining genepack storage capacity.
- Clicking the Generate button in the Window spawns single-gene genepacks for
  each checked gene, stores them in the Building, and closes the Window.
  - As a fail-safe, if the number of spawned genepacks exceeds the Building's
    remaining storage capacity, scatter the excess genepacks around the
    Building (destroying any pack that cannot be placed on a valid cell).
  - If the Building becomes invalid (destroyed or despawned) while the Window
    is open, abort safely and close the Window.
- Clicking the Cancel button or the "X" button closes the Window without doing
  anything.
- Clicking the Clear button displays a destructive confirmation dialog asking,
  "Are you sure you want to delete all genepacks?"
  - Clicking the OK button deletes all genepacks stored in the Building (if the
    Building is still valid) and closes the dialog.
  - Clicking the Cancel button closes the dialog without doing anything.
