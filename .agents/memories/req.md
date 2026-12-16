---
id: req
title: Requirements Definitions Document
---

# Overview

This project aims to create a Gizmo for RimWorld (with the Biotech DLC
installed) that spawns arbitrary gene items in gene banks or gene assemblers
capable of storing genepacks.

# Required Resources

- Gizmo icon
  - Generate genes

# Notes

> [!WARNING]
> Gene banks and gene assemblers capable of storing genepacks include those
> added by mods. Do not distinguish them by name; instead, distinguish them by
> whether they have the capability to store genepacks.

# Non-Functional Requirements

- Add the following Gizmos when clicking a gene bank or gene assembler capable
  of storing genepacks:
  - Create genepacks (hereafter, the Create button)
  - Clear stored genes (Clear Gene Packs) (hereafter, the Clear button)
    - The icon for this Gizmo may be the vanilla genepack icon with a
      scaled-down Cancel icon displayed in the upper-right corner.

- A selection window for genepacks to generate (hereafter, the Window). It
  provides the following components:
  - A keyword search filter
  - A list of genepacks with columns for name, complexity, metabolic
    efficiency, and selection checkbox
    - When hovering the mouse over a list item, display the same tooltip that
      describes the genepack in detail when assembling xenogenes in a gene
      assembler.
    - Clicking the name, complexity, or metabolic efficiency header column
      toggles ascending/descending sort and clearing the sort, with the current
      sort state visually indicated.
    - Clicking the selection checkbox column header toggles selecting all and
      deselecting all, with the current state visually indicated.
    - The list selection checkboxes allow multiple items to be checked.
  - A Generate button
  - A Cancel button
  - A standard "X" close button on the window

# Functional Requirements

- Clicking the Create button opens the Window.
- The Window presents the components specified in the Non-Functional
  Requirements.
  - The number of selectable genepacks must not exceed the genepack storage
    limit of the building linked to the Gizmo (hereafter, the Building). If it
    would exceed the limit, selecting an item must not enable its checkbox.
  - As a fail-safe, if the number of selected genepacks exceeds the Building's
    genepack storage limit, disable the Generate button.
- Clicking the Generate button in the Window spawns the checked genepacks in
  the list, stores them in the Building, and closes the Window.
  - As a fail-safe, if the number of spawned genepacks exceeds the Building's
    storage capacity, scatter the excess genepacks around the Building.
- Clicking the Cancel button or the "X" button closes the Window without doing
  anything.
- Clicking the Clear button displays a confirmation dialog asking, "Are you
  sure you want to delete all genepacks?"
  - Clicking the OK button deletes all genepacks stored in the Building and
    closes the dialog.
  - Clicking the Cancel button closes the dialog without doing anything.
