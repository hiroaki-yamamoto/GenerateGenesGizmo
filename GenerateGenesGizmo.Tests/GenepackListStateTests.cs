using GenerateGenesGizmo.Logic;
using Xunit;

namespace GenerateGenesGizmo.Tests {
  public sealed class GenepackListStateTests {
    private static List<GenepackCatalogEntry> CreateSampleCatalog() {
      return new List<GenepackCatalogEntry> {
        new GenepackCatalogEntry(0, "Gene_Zeta", "Zeta Strength", 3, -2),
        new GenepackCatalogEntry(1, "Gene_Alpha", "Alpha Speed", 1, 2),
        new GenepackCatalogEntry(2, "Gene_Beta", "Beta Sight", 2, -1),
        new GenepackCatalogEntry(3, "Gene_Gamma", "Gamma Armor", 2, 1),
      };
    }

    [Fact]
    public void SearchFilter_MatchesCaseInsensitively_AndRestoresFullList() {
      var state = new GenepackListState(CreateSampleCatalog());

      state.SearchQuery = "alpha";
      IReadOnlyList<GenepackCatalogEntry> filtered = state.GetVisibleEntries();
      Assert.Single(filtered);
      Assert.Equal("Gene_Alpha", filtered[0].Id);

      state.SearchQuery = string.Empty;
      Assert.Equal(4, state.GetVisibleEntries().Count);
    }

    [Fact]
    public void SearchFilter_PreservesHiddenSelections() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.True(state.TrySetSelected(0, true, remainingCapacity: 4));
      Assert.True(state.TrySetSelected(1, true, remainingCapacity: 4));

      state.SearchQuery = "beta";
      Assert.Single(state.GetVisibleEntries());
      Assert.Equal(2, state.SelectedCount);
      Assert.True(state.IsSelected(0));
      Assert.True(state.IsSelected(1));

      List<GenepackCatalogEntry> selected = state.GetSelectedEntries();
      Assert.Equal(2, selected.Count);
      Assert.Equal("Gene_Zeta", selected[0].Id);
      Assert.Equal("Gene_Alpha", selected[1].Id);
    }

    [Fact]
    public void CycleSort_FollowsNoneAscendingDescendingNone() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.Equal(SortColumn.None, state.SortColumn);
      Assert.Equal(SortDirection.None, state.SortDirection);

      state.CycleSort(SortColumn.Name);
      Assert.Equal(SortColumn.Name, state.SortColumn);
      Assert.Equal(SortDirection.Ascending, state.SortDirection);
      Assert.Equal(
        new[] { "Alpha Speed", "Beta Sight", "Gamma Armor", "Zeta Strength" },
        state.GetVisibleEntries().Select(e => e.Label));

      state.CycleSort(SortColumn.Name);
      Assert.Equal(SortColumn.Name, state.SortColumn);
      Assert.Equal(SortDirection.Descending, state.SortDirection);
      Assert.Equal(
        new[] { "Zeta Strength", "Gamma Armor", "Beta Sight", "Alpha Speed" },
        state.GetVisibleEntries().Select(e => e.Label));

      state.CycleSort(SortColumn.Name);
      Assert.Equal(SortColumn.None, state.SortColumn);
      Assert.Equal(SortDirection.None, state.SortDirection);
      Assert.Equal(
        new[] { "Zeta Strength", "Alpha Speed", "Beta Sight", "Gamma Armor" },
        state.GetVisibleEntries().Select(e => e.Label));
    }

    [Fact]
    public void CycleSort_SwitchingColumnsResetsToAscending() {
      var state = new GenepackListState(CreateSampleCatalog());

      state.CycleSort(SortColumn.Name);
      state.CycleSort(SortColumn.Name);
      Assert.Equal(SortDirection.Descending, state.SortDirection);

      state.CycleSort(SortColumn.Complexity);
      Assert.Equal(SortColumn.Complexity, state.SortColumn);
      Assert.Equal(SortDirection.Ascending, state.SortDirection);
      Assert.Equal(
        new[] { "Alpha Speed", "Beta Sight", "Gamma Armor", "Zeta Strength" },
        state.GetVisibleEntries().Select(e => e.Label));

      state.CycleSort(SortColumn.MetabolicEfficiency);
      Assert.Equal(SortColumn.MetabolicEfficiency, state.SortColumn);
      Assert.Equal(SortDirection.Ascending, state.SortDirection);
      Assert.Equal(
        new[] { -2, -1, 1, 2 },
        state.GetVisibleEntries().Select(e => e.MetabolicEfficiency));
    }

    [Fact]
    public void TrySetSelected_BlocksSelectionsPastRemainingCapacity() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.True(state.TrySetSelected(0, true, remainingCapacity: 2));
      Assert.True(state.TrySetSelected(1, true, remainingCapacity: 2));
      Assert.False(state.CanSelectMore(remainingCapacity: 2));
      Assert.False(state.TrySetSelected(2, true, remainingCapacity: 2));
      Assert.False(state.IsSelected(2));
      Assert.Equal(2, state.SelectedCount);

      Assert.True(state.TrySetSelected(0, false, remainingCapacity: 2));
      Assert.True(state.CanSelectMore(remainingCapacity: 2));
      Assert.True(state.TrySetSelected(2, true, remainingCapacity: 2));
      Assert.True(state.IsSelected(2));
    }

    [Fact]
    public void ZeroRemainingCapacity_BlocksCheckingAnyItem() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.False(state.CanSelectMore(remainingCapacity: 0));
      Assert.False(state.TrySetSelected(0, true, remainingCapacity: 0));
      Assert.Equal(0, state.SelectedCount);
      Assert.False(state.CanGenerate(remainingCapacity: 0));
    }

    [Fact]
    public void FailSafePredicate_DisablesGenerateWhenExceedingCapacity() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.True(state.TrySetSelected(0, true, remainingCapacity: 3));
      Assert.True(state.TrySetSelected(1, true, remainingCapacity: 3));
      Assert.True(state.TrySetSelected(2, true, remainingCapacity: 3));

      Assert.False(state.ExceedsRemainingCapacity(remainingCapacity: 3));
      Assert.True(state.CanGenerate(remainingCapacity: 3));

      // Simulate building capacity shrinking while the dialog stays open.
      Assert.True(state.ExceedsRemainingCapacity(remainingCapacity: 2));
      Assert.False(state.CanGenerate(remainingCapacity: 2));
    }

    [Fact]
    public void ToggleSelectAll_RespectsCapacityAndUpdatesHeaderState() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.Equal(
        SelectionHeaderState.Unchecked,
        state.GetHeaderSelectionState());

      state.ToggleSelectAll(remainingCapacity: 2);
      Assert.Equal(2, state.SelectedCount);
      Assert.Equal(
        SelectionHeaderState.Partial,
        state.GetHeaderSelectionState());

      state.ToggleSelectAll(remainingCapacity: 2);
      Assert.Equal(0, state.SelectedCount);
      Assert.Equal(
        SelectionHeaderState.Unchecked,
        state.GetHeaderSelectionState());

      state.ToggleSelectAll(remainingCapacity: 10);
      Assert.Equal(4, state.SelectedCount);
      Assert.Equal(
        SelectionHeaderState.Checked,
        state.GetHeaderSelectionState());

      state.ToggleSelectAll(remainingCapacity: 10);
      Assert.Equal(0, state.SelectedCount);
      Assert.Equal(
        SelectionHeaderState.Unchecked,
        state.GetHeaderSelectionState());
    }

    [Fact]
    public void DragSelection_SelectsContiguousRange_AndRevertsWhenShrunk() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.True(state.BeginDragSelection(0, remainingCapacity: 10));
      Assert.True(state.IsDragSelecting);
      Assert.True(state.IsSelected(0));
      Assert.Equal(1, state.SelectedCount);

      state.UpdateDragSelection(2, remainingCapacity: 10);
      Assert.True(state.IsSelected(0));
      Assert.True(state.IsSelected(1));
      Assert.True(state.IsSelected(2));
      Assert.False(state.IsSelected(3));

      state.UpdateDragSelection(1, remainingCapacity: 10);
      Assert.True(state.IsSelected(0));
      Assert.True(state.IsSelected(1));
      Assert.False(state.IsSelected(2));
      Assert.Equal(2, state.SelectedCount);

      state.EndDragSelection();
      Assert.False(state.IsDragSelecting);
      Assert.Equal(2, state.SelectedCount);
    }

    [Fact]
    public void DragSelection_UpwardDrag_PreservesPriorSelections() {
      var state = new GenepackListState(CreateSampleCatalog());
      Assert.True(state.TrySetSelected(0, true, remainingCapacity: 10));

      Assert.True(state.BeginDragSelection(3, remainingCapacity: 10));
      state.UpdateDragSelection(1, remainingCapacity: 10);

      Assert.True(state.IsSelected(0));
      Assert.True(state.IsSelected(1));
      Assert.True(state.IsSelected(2));
      Assert.True(state.IsSelected(3));
      Assert.Equal(4, state.SelectedCount);
    }

    [Fact]
    public void DragSelection_StartingOnSelectedRow_DeselectsRange() {
      var state = new GenepackListState(CreateSampleCatalog());
      state.ToggleSelectAll(remainingCapacity: 10);
      Assert.Equal(4, state.SelectedCount);

      Assert.True(state.BeginDragSelection(1, remainingCapacity: 10));
      state.UpdateDragSelection(2, remainingCapacity: 10);

      Assert.True(state.IsSelected(0));
      Assert.False(state.IsSelected(1));
      Assert.False(state.IsSelected(2));
      Assert.True(state.IsSelected(3));

      state.UpdateDragSelection(1, remainingCapacity: 10);
      Assert.False(state.IsSelected(1));
      Assert.True(state.IsSelected(2));
    }

    [Fact]
    public void DragSelection_RespectsRemainingCapacity() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.True(state.BeginDragSelection(0, remainingCapacity: 2));
      state.UpdateDragSelection(3, remainingCapacity: 2);

      Assert.Equal(2, state.SelectedCount);
      Assert.True(state.IsSelected(0));
      Assert.True(state.IsSelected(1));
      Assert.False(state.IsSelected(2));
      Assert.False(state.IsSelected(3));

      state.EndDragSelection();

      Assert.True(state.BeginDragSelection(2, remainingCapacity: 2));
      state.UpdateDragSelection(3, remainingCapacity: 2);
      Assert.Equal(2, state.SelectedCount);
      Assert.False(state.IsSelected(2));
      Assert.False(state.IsSelected(3));
    }

    [Fact]
    public void DragSelection_UsesVisibleOrder_AndResetsOnSortOrSearch() {
      var state = new GenepackListState(CreateSampleCatalog());
      Assert.True(state.TrySetSelected(0, true, remainingCapacity: 10));
      state.CycleSort(SortColumn.Name);
      // Sorted: [0]=Alpha(1), [1]=Beta(2), [2]=Gamma(3), [3]=Zeta(0)
      Assert.True(state.BeginDragSelection(0, remainingCapacity: 10));
      state.UpdateDragSelection(1, remainingCapacity: 10);

      Assert.True(state.IsSelected(1));
      Assert.True(state.IsSelected(2));
      Assert.False(state.IsSelected(3));
      Assert.True(state.IsSelected(0));

      state.SearchQuery = "gamma";
      Assert.False(state.IsDragSelecting);
      Assert.Equal(3, state.SelectedCount);

      // Filtered to Gamma(3); drag selects it while preserving hidden items.
      Assert.True(state.BeginDragSelection(0, remainingCapacity: 10));
      Assert.True(state.IsSelected(3));
      Assert.Equal(4, state.SelectedCount);

      state.CycleSort(SortColumn.Complexity);
      Assert.False(state.IsDragSelecting);
    }

    [Fact]
    public void DragSelection_InvalidIndices_AreHandledSafely() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.False(state.BeginDragSelection(-1, remainingCapacity: 4));
      Assert.False(state.IsDragSelecting);
      Assert.False(state.BeginDragSelection(4, remainingCapacity: 4));
      Assert.False(state.IsDragSelecting);

      Assert.True(state.BeginDragSelection(0, remainingCapacity: 4));
      state.UpdateDragSelection(-1, remainingCapacity: 4);
      state.UpdateDragSelection(99, remainingCapacity: 4);
      Assert.Equal(1, state.SelectedCount);
      Assert.True(state.IsSelected(0));
    }

    [Fact]
    public void DragSelection_PersistsAcrossVisibleEntryReads() {
      var state = new GenepackListState(CreateSampleCatalog());
      var visibleBuffer = new List<GenepackCatalogEntry>();

      state.CopyVisibleEntriesTo(visibleBuffer);
      Assert.True(state.BeginDragSelection(0, remainingCapacity: 10));
      Assert.True(state.IsDragSelecting);

      // Simulate IMGUI Layout / Repaint passes reading visible rows mid-drag.
      state.CopyVisibleEntriesTo(visibleBuffer);
      Assert.True(state.IsDragSelecting);
      _ = state.GetVisibleEntries();
      Assert.True(state.IsDragSelecting);

      state.UpdateDragSelection(2, remainingCapacity: 10);
      state.CopyVisibleEntriesTo(visibleBuffer);
      Assert.True(state.IsDragSelecting);
      Assert.True(state.IsSelected(0));
      Assert.True(state.IsSelected(1));
      Assert.True(state.IsSelected(2));

      state.UpdateDragSelection(1, remainingCapacity: 10);
      Assert.True(state.IsSelected(0));
      Assert.True(state.IsSelected(1));
      Assert.False(state.IsSelected(2));

      state.EndDragSelection();
      Assert.False(state.IsDragSelecting);
      Assert.Equal(2, state.SelectedCount);
    }

    [Fact]
    public void ConcurrentOperations_RemainThreadSafe() {
      var state = new GenepackListState(CreateSampleCatalog());
      var buffer = new List<GenepackCatalogEntry>();

      Parallel.For(0, 200, i => {
        state.SearchQuery = i % 3 == 0 ? "a" : string.Empty;
        state.CycleSort(SortColumn.Complexity);
        state.TrySetSelected(i % 4, i % 2 == 0, remainingCapacity: 2);
        state.BeginDragSelection(i % 4, remainingCapacity: 2);
        state.UpdateDragSelection((i + 1) % 4, remainingCapacity: 2);
        state.EndDragSelection();
        _ = state.GetVisibleEntries();
        _ = state.GetHeaderSelectionState();
        _ = state.CanGenerate(2);
      });

      state.CopyVisibleEntriesTo(buffer);
      Assert.True(state.SelectedCount <= 2);
    }

    [Fact]
    public void BeginDragSelection_ReportsSelectionChangeAccurately() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.False(
        state.BeginDragSelection(
          -1,
          remainingCapacity: 2,
          out SelectionChange invalidChange));
      Assert.Equal(SelectionChange.None, invalidChange);

      Assert.True(
        state.BeginDragSelection(
          0,
          remainingCapacity: 0,
          out SelectionChange blockedChange));
      Assert.Equal(SelectionChange.None, blockedChange);
      state.EndDragSelection();

      Assert.True(
        state.BeginDragSelection(
          0,
          remainingCapacity: 1,
          out SelectionChange selectChange));
      Assert.Equal(SelectionChange.Selected, selectChange);
      state.EndDragSelection();

      Assert.True(
        state.BeginDragSelection(
          1,
          remainingCapacity: 1,
          out SelectionChange fullChange));
      Assert.Equal(SelectionChange.None, fullChange);
      state.EndDragSelection();

      Assert.True(
        state.BeginDragSelection(
          0,
          remainingCapacity: 1,
          out SelectionChange deselectChange));
      Assert.Equal(SelectionChange.Deselected, deselectChange);
    }

    [Fact]
    public void UpdateDragSelection_ReportsChangesOnlyWhenSelectionChanges() {
      var state = new GenepackListState(CreateSampleCatalog());
      Assert.True(state.TrySetSelected(1, true, remainingCapacity: 3));

      Assert.True(
        state.BeginDragSelection(
          0,
          remainingCapacity: 3,
          out SelectionChange startSelect));
      Assert.Equal(SelectionChange.Selected, startSelect);

      // Same index produces no change.
      Assert.Equal(
        SelectionChange.None,
        state.UpdateDragSelection(0, remainingCapacity: 3));

      // Row 1 was already selected in snapshot, so extending over it is a
      // no-op.
      Assert.Equal(
        SelectionChange.None,
        state.UpdateDragSelection(1, remainingCapacity: 3));

      // Row 2 becomes selected.
      Assert.Equal(
        SelectionChange.Selected,
        state.UpdateDragSelection(2, remainingCapacity: 3));

      // Capacity is now 3/3, so row 3 cannot be added.
      Assert.Equal(
        SelectionChange.None,
        state.UpdateDragSelection(3, remainingCapacity: 3));

      // Shrinking back to row 1 reverts row 2 (deselected).
      Assert.Equal(
        SelectionChange.Deselected,
        state.UpdateDragSelection(1, remainingCapacity: 3));
      state.EndDragSelection();

      // Deselect drag: start on row 1 (selected), drag to row 0 (selected),
      // then shrink back to row 1 (restores row 0).
      Assert.True(
        state.BeginDragSelection(
          1,
          remainingCapacity: 3,
          out SelectionChange startDeselect));
      Assert.Equal(SelectionChange.Deselected, startDeselect);
      Assert.Equal(
        SelectionChange.Deselected,
        state.UpdateDragSelection(0, remainingCapacity: 3));
      Assert.Equal(
        SelectionChange.Selected,
        state.UpdateDragSelection(1, remainingCapacity: 3));
      state.EndDragSelection();

      // Jumping across anchor reports the drag's target direction.
      Assert.True(
        state.BeginDragSelection(
          2,
          remainingCapacity: 4,
          out SelectionChange anchorSelect));
      Assert.Equal(SelectionChange.Selected, anchorSelect);
      Assert.Equal(
        SelectionChange.Selected,
        state.UpdateDragSelection(3, remainingCapacity: 4));
      Assert.Equal(
        SelectionChange.Selected,
        state.UpdateDragSelection(0, remainingCapacity: 4));
    }

    [Fact]
    public void ToggleSelectAll_ReportsSelectionChangeAccurately() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.Equal(
        SelectionChange.None,
        state.ToggleSelectAll(remainingCapacity: 0));

      state.SearchQuery = "nonexistent";
      Assert.Equal(
        SelectionChange.None,
        state.ToggleSelectAll(remainingCapacity: 4));

      state.SearchQuery = string.Empty;
      Assert.Equal(
        SelectionChange.Selected,
        state.ToggleSelectAll(remainingCapacity: 2));
      Assert.Equal(
        SelectionChange.Deselected,
        state.ToggleSelectAll(remainingCapacity: 2));

      Assert.Equal(
        SelectionChange.Selected,
        state.ToggleSelectAll(remainingCapacity: 10));
      Assert.Equal(
        SelectionChange.Deselected,
        state.ToggleSelectAll(remainingCapacity: 10));
    }

    [Fact]
    public void GetVisibleEntries_ReturnsImmutableSnapshotAcrossMutations() {
      var state = new GenepackListState(CreateSampleCatalog());

      IReadOnlyList<GenepackCatalogEntry> initialSnapshot =
        state.GetVisibleEntries();
      Assert.Equal(4, initialSnapshot.Count);

      state.SearchQuery = "alpha";
      IReadOnlyList<GenepackCatalogEntry> filteredSnapshot =
        state.GetVisibleEntries();

      // Prior snapshot must remain completely unchanged after query change.
      Assert.Equal(4, initialSnapshot.Count);
      Assert.Equal("Gene_Zeta", initialSnapshot[0].Id);
      Assert.Single(filteredSnapshot);
      Assert.Equal("Gene_Alpha", filteredSnapshot[0].Id);

      // Repeated reads without dirtying return the same cached snapshot.
      Assert.Same(filteredSnapshot, state.GetVisibleEntries());
    }

    [Fact]
    public void DragSelection_MidDragCapacityChange_RecomputesRange() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.True(state.BeginDragSelection(0, remainingCapacity: 2));
      Assert.Equal(
        SelectionChange.Selected,
        state.UpdateDragSelection(2, remainingCapacity: 2));
      Assert.Equal(2, state.SelectedCount);
      Assert.False(state.IsSelected(2));

      // Capacity expands mid-drag while extending to row 3.
      Assert.Equal(
        SelectionChange.Selected,
        state.UpdateDragSelection(3, remainingCapacity: 4));
      Assert.Equal(4, state.SelectedCount);
      Assert.True(state.IsSelected(2));
      Assert.True(state.IsSelected(3));

      // Capacity shrinks mid-drag while moving back to row 2.
      Assert.Equal(
        SelectionChange.Deselected,
        state.UpdateDragSelection(2, remainingCapacity: 1));
      Assert.Equal(1, state.SelectedCount);
      Assert.True(state.IsSelected(0));
      Assert.False(state.IsSelected(1));
      Assert.False(state.IsSelected(2));
    }

    [Fact]
    public void HeaderSelectionState_UpdatesAcrossSearchAndHiddenSelection() {
      var state = new GenepackListState(CreateSampleCatalog());

      Assert.Equal(
        SelectionHeaderState.Unchecked,
        state.GetHeaderSelectionState());

      Assert.True(state.TrySetSelected(1, true, remainingCapacity: 4));
      Assert.Equal(
        SelectionHeaderState.Partial,
        state.GetHeaderSelectionState());

      state.SearchQuery = "alpha";
      Assert.Equal(
        SelectionHeaderState.Checked,
        state.GetHeaderSelectionState());

      state.SearchQuery = "nonexistent";
      Assert.Equal(
        SelectionHeaderState.Partial,
        state.GetHeaderSelectionState());

      state.SearchQuery = string.Empty;
      Assert.Equal(
        SelectionHeaderState.Partial,
        state.GetHeaderSelectionState());
    }

    [Fact]
    public void CatalogEntry_PreformatsComplexityAndMetabolicEfficiency() {
      var positive = new GenepackCatalogEntry(0, "g1", "Pos", 3, 2);
      var zero = new GenepackCatalogEntry(1, "g2", "Zero", 0, 0);
      var negative = new GenepackCatalogEntry(2, "g3", "Neg", 1, -4);

      Assert.Equal("3", positive.ComplexityText);
      Assert.Equal("+2", positive.MetabolicEfficiencyText);
      Assert.Equal("0", zero.ComplexityText);
      Assert.Equal("0", zero.MetabolicEfficiencyText);
      Assert.Equal("1", negative.ComplexityText);
      Assert.Equal("-4", negative.MetabolicEfficiencyText);
    }

    [Fact]
    public void ConcurrentSnapshotReads_RemainStableDuringMutations() {
      var state = new GenepackListState(CreateSampleCatalog());

      Parallel.For(0, 200, i => {
        if (i % 2 == 0) {
          state.SearchQuery = i % 4 == 0 ? "a" : string.Empty;
          state.CycleSort(SortColumn.Name);
        } else {
          IReadOnlyList<GenepackCatalogEntry> snap = state.GetVisibleEntries();
          int count = snap.Count;
          for (int j = 0; j < count; j++) {
            Assert.NotNull(snap[j]);
          }
        }
      });
    }
  }
}
