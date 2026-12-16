namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Thread-safe state manager for filtering, sorting, and capacity-guarded
  /// selection of genepack catalog entries.
  /// </summary>
  public sealed class GenepackListState {
    private readonly Lock _sync = new Lock();
    private readonly GenepackCatalogEntry[] _catalog;
    private readonly bool _hasUniqueCatalogOrders;
    private readonly bool[] _selected;
    private readonly bool[] _dragSnapshot;
    private readonly bool[] _previousSelectionScratch;
    private readonly List<GenepackCatalogEntry> _visibleCache =
      new List<GenepackCatalogEntry>();

    private IReadOnlyList<GenepackCatalogEntry> _visibleSnapshot =
      Array.Empty<GenepackCatalogEntry>();
    private string _searchQuery = string.Empty;
    private SortColumn _sortColumn = SortColumn.None;
    private SortDirection _sortDirection = SortDirection.None;
    private bool _viewDirty = true;
    private bool _headerStateDirty = true;
    private SelectionHeaderState _cachedHeaderState =
      SelectionHeaderState.Unchecked;
    private int _selectedCount;
    private bool _isDragSelecting;
    private int _dragAnchorVisibleIndex = -1;
    private int _dragLastVisibleIndex = -1;
    private bool _dragTargetSelected;
    private int _dragCapacity;

    /// <summary>
    /// Initializes a new <see cref="GenepackListState"/> with the specified
    /// catalog entries in default order.
    /// </summary>
    /// <param name="entries">Catalog entries to manage.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="entries"/> is <c>null</c>.
    /// </exception>
    public GenepackListState(IEnumerable<GenepackCatalogEntry> entries) {
      ArgumentNullException.ThrowIfNull(entries);

      _catalog = entries is GenepackCatalogEntry[] array
        ? (GenepackCatalogEntry[])array.Clone()
        : entries.ToArray();
      int count = _catalog.Length;
      _selected = new bool[count];
      _dragSnapshot = new bool[count];
      _previousSelectionScratch = new bool[count];
      _hasUniqueCatalogOrders = CheckDenseUniqueCatalogOrders(_catalog);
    }

    /// <summary>Gets the total number of catalog entries.</summary>
    public int TotalCount => _catalog.Length;

    /// <summary>
    /// Gets or sets the case-insensitive substring search query.
    /// </summary>
    public string SearchQuery {
      get {
        lock (_sync) {
          return _searchQuery;
        }
      }
      set {
        string normalized = value ?? string.Empty;
        lock (_sync) {
          if (string.Equals(
            _searchQuery,
            normalized,
            StringComparison.Ordinal)) {
            return;
          }

          _searchQuery = normalized;
          _viewDirty = true;
          _headerStateDirty = true;
          ClearDragStateInternal();
        }
      }
    }

    /// <summary>Gets the active sort column.</summary>
    public SortColumn SortColumn {
      get {
        lock (_sync) {
          return _sortColumn;
        }
      }
    }

    /// <summary>Gets the active sort direction.</summary>
    public SortDirection SortDirection {
      get {
        lock (_sync) {
          return _sortDirection;
        }
      }
    }

    /// <summary>
    /// Gets a value indicating whether a drag selection session is active.
    /// </summary>
    public bool IsDragSelecting {
      get {
        lock (_sync) {
          return _isDragSelecting;
        }
      }
    }

    /// <summary>
    /// Gets the total number of selected entries, including entries hidden
    /// by the active search filter.
    /// </summary>
    public int SelectedCount {
      get {
        lock (_sync) {
          return _selectedCount;
        }
      }
    }

    /// <summary>
    /// Returns an immutable snapshot of visible entries matching the current
    /// search query and sort settings. Recomputes only when dirty.
    /// </summary>
    /// <returns>
    /// Thread-safe read-only snapshot of currently visible entries.
    /// </returns>
    public IReadOnlyList<GenepackCatalogEntry> GetVisibleEntries() {
      lock (_sync) {
        RebuildVisibleCacheIfNeeded();
        return _visibleSnapshot;
      }
    }

    /// <summary>
    /// Copies the currently visible entries into <paramref name="dest"/>
    /// without allocating a new wrapper when called inside frame rendering.
    /// </summary>
    /// <param name="dest">Destination list cleared and populated.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="dest"/> is <c>null</c>.
    /// </exception>
    public void CopyVisibleEntriesTo(List<GenepackCatalogEntry> dest) {
      ArgumentNullException.ThrowIfNull(dest);

      lock (_sync) {
        RebuildVisibleCacheIfNeeded();
        dest.Clear();
        dest.AddRange(_visibleCache);
      }
    }

    /// <summary>
    /// Cycles the sort state for <paramref name="column"/> following
    /// <c>None -&gt; Ascending -&gt; Descending -&gt; None</c>, or resets to
    /// <see cref="SortDirection.Ascending"/> when switching columns.
    /// </summary>
    /// <param name="column">Clicked column header.</param>
    public void CycleSort(SortColumn column) {
      lock (_sync) {
        ClearDragStateInternal();
        if (column == SortColumn.None) {
          _sortColumn = SortColumn.None;
          _sortDirection = SortDirection.None;
          _viewDirty = true;
          _headerStateDirty = true;
          return;
        }

        if (_sortColumn != column) {
          _sortColumn = column;
          _sortDirection = SortDirection.Ascending;
          _viewDirty = true;
          _headerStateDirty = true;
          return;
        }

        switch (_sortDirection) {
          case SortDirection.None:
            _sortDirection = SortDirection.Ascending;
            break;
          case SortDirection.Ascending:
            _sortDirection = SortDirection.Descending;
            break;
          case SortDirection.Descending:
            _sortColumn = SortColumn.None;
            _sortDirection = SortDirection.None;
            break;
        }

        _viewDirty = true;
        _headerStateDirty = true;
      }
    }

    /// <summary>
    /// Determines whether the entry at <paramref name="catalogOrder"/> is
    /// currently selected.
    /// </summary>
    /// <param name="catalogOrder">Original catalog index.</param>
    /// <returns><c>true</c> if selected; otherwise <c>false</c>.</returns>
    public bool IsSelected(int catalogOrder) {
      lock (_sync) {
        return IsSelectedInternal(catalogOrder);
      }
    }

    /// <summary>
    /// Determines whether at least one additional item can be selected
    /// within <paramref name="remainingCapacity"/>.
    /// </summary>
    /// <param name="remainingCapacity">Remaining building slots.</param>
    /// <returns><c>true</c> if more items can be checked.</returns>
    public bool CanSelectMore(int remainingCapacity) {
      int limit = Math.Max(0, remainingCapacity);
      lock (_sync) {
        return _selectedCount < limit;
      }
    }

    /// <summary>
    /// Attempts to set the selection state of an entry while enforcing
    /// <paramref name="remainingCapacity"/>.
    /// </summary>
    /// <param name="catalogOrder">Catalog order index of the entry.</param>
    /// <param name="selected">Desired selection state.</param>
    /// <param name="remainingCapacity">Remaining building slots.</param>
    /// <returns>
    /// <c>true</c> if the desired state was applied; <c>false</c> if checking
    /// was blocked by the capacity limit or invalid index.
    /// </returns>
    public bool TrySetSelected(
      int catalogOrder,
      bool selected,
      int remainingCapacity) {
      lock (_sync) {
        return TrySetSelectedInternal(
          catalogOrder,
          selected,
          Math.Max(0, remainingCapacity));
      }
    }

    /// <summary>
    /// Starts a contiguous drag selection session anchored at
    /// <paramref name="visibleIndex"/>, toggling that row's selection state
    /// as the target state for the drag range.
    /// </summary>
    /// <param name="visibleIndex">
    /// Zero-based index in the currently visible list.
    /// </param>
    /// <param name="remainingCapacity">Remaining building slots.</param>
    /// <returns>
    /// <c>true</c> if <paramref name="visibleIndex"/> was valid and the
    /// session started; otherwise <c>false</c>.
    /// </returns>
    public bool BeginDragSelection(
      int visibleIndex,
      int remainingCapacity) {
      return BeginDragSelection(visibleIndex, remainingCapacity, out _);
    }

    /// <summary>
    /// Starts a contiguous drag selection session anchored at
    /// <paramref name="visibleIndex"/>, toggling that row's selection state
    /// as the target state for the drag range and reporting the resulting
    /// selection transition.
    /// </summary>
    /// <param name="visibleIndex">
    /// Zero-based index in the currently visible list.
    /// </param>
    /// <param name="remainingCapacity">Remaining building slots.</param>
    /// <param name="selectionChange">
    /// Net selection change applied to the anchor row.
    /// </param>
    /// <returns>
    /// <c>true</c> if <paramref name="visibleIndex"/> was valid and the
    /// session started; otherwise <c>false</c>.
    /// </returns>
    public bool BeginDragSelection(
      int visibleIndex,
      int remainingCapacity,
      out SelectionChange selectionChange) {
      int limit = Math.Max(0, remainingCapacity);
      lock (_sync) {
        RebuildVisibleCacheIfNeeded();
        if (visibleIndex < 0 || visibleIndex >= _visibleCache.Count) {
          ClearDragStateInternal();
          selectionChange = SelectionChange.None;
          return false;
        }

        Array.Copy(_selected, _dragSnapshot, _selected.Length);

        GenepackCatalogEntry anchor = _visibleCache[visibleIndex];
        bool wasSelected = IsSelectedInternal(anchor.CatalogOrder);
        _dragTargetSelected = !wasSelected;
        _dragAnchorVisibleIndex = visibleIndex;
        _dragLastVisibleIndex = visibleIndex;
        _dragCapacity = limit;
        _isDragSelecting = true;

        TrySetSelectedInternal(
          anchor.CatalogOrder,
          _dragTargetSelected,
          limit);

        bool isSelected = IsSelectedInternal(anchor.CatalogOrder);
        selectionChange = ClassifyAnchorTransition(wasSelected, isSelected);
        return true;
      }
    }

    /// <summary>
    /// Updates the active drag selection session to cover the contiguous
    /// visible range from the anchor row to
    /// <paramref name="currentVisibleIndex"/>, restoring pre-drag selections
    /// outside that range while enforcing
    /// <paramref name="remainingCapacity"/>.
    /// </summary>
    /// <param name="currentVisibleIndex">
    /// Current zero-based index in the visible list under the pointer.
    /// </param>
    /// <param name="remainingCapacity">Remaining building slots.</param>
    /// <returns>
    /// Net selection transition applied by this drag update.
    /// </returns>
    public SelectionChange UpdateDragSelection(
      int currentVisibleIndex,
      int remainingCapacity) {
      int limit = Math.Max(0, remainingCapacity);
      lock (_sync) {
        if (!_isDragSelecting) {
          return SelectionChange.None;
        }

        RebuildVisibleCacheIfNeeded();
        if (currentVisibleIndex < 0 ||
            currentVisibleIndex >= _visibleCache.Count) {
          return SelectionChange.None;
        }

        if (currentVisibleIndex == _dragLastVisibleIndex) {
          return SelectionChange.None;
        }

        if (_hasUniqueCatalogOrders && limit == _dragCapacity) {
          SelectionChange incremental = UpdateDragIncrementalInternal(
            currentVisibleIndex,
            limit);
          _dragLastVisibleIndex = currentVisibleIndex;
          return incremental;
        }

        return UpdateDragWithReplayInternal(currentVisibleIndex, limit);
      }
    }

    /// <summary>
    /// Ends the active drag selection session and keeps the current
    /// selections.
    /// </summary>
    public void EndDragSelection() {
      lock (_sync) {
        ClearDragStateInternal();
      }
    }

    /// <summary>
    /// Gets the tri-state selection status for the checkbox column header.
    /// </summary>
    /// <returns>The current <see cref="SelectionHeaderState"/>.</returns>
    public SelectionHeaderState GetHeaderSelectionState() {
      lock (_sync) {
        if (!_headerStateDirty) {
          return _cachedHeaderState;
        }

        _cachedHeaderState = ComputeHeaderSelectionStateInternal();
        _headerStateDirty = false;
        return _cachedHeaderState;
      }
    }

    /// <summary>
    /// Toggles selecting all visible entries (up to
    /// <paramref name="remainingCapacity"/>) or deselecting all when all
    /// visible entries are already selected or the capacity limit is reached.
    /// </summary>
    /// <param name="remainingCapacity">Remaining building slots.</param>
    /// <returns>
    /// Net selection transition applied by this toggle operation.
    /// </returns>
    public SelectionChange ToggleSelectAll(int remainingCapacity) {
      int limit = Math.Max(0, remainingCapacity);
      lock (_sync) {
        ClearDragStateInternal();
        RebuildVisibleCacheIfNeeded();
        int visibleSelected = CountVisibleSelected();
        bool allVisibleSelected =
          _visibleCache.Count > 0 && visibleSelected == _visibleCache.Count;

        if (allVisibleSelected) {
          int beforeCount = _selectedCount;
          for (int i = 0; i < _visibleCache.Count; i++) {
            SetSelectionBitUnchecked(_visibleCache[i].CatalogOrder, false);
          }
          return _selectedCount < beforeCount
            ? SelectionChange.Deselected
            : SelectionChange.None;
        }

        if (_selectedCount >= limit) {
          int beforeCount = _selectedCount;
          if (beforeCount > 0) {
            Array.Clear(_selected);
            _selectedCount = 0;
            _headerStateDirty = true;
            return SelectionChange.Deselected;
          }
          return SelectionChange.None;
        }

        int countBefore = _selectedCount;
        for (int i = 0; i < _visibleCache.Count; i++) {
          if (_selectedCount >= limit) {
            break;
          }

          TrySetSelectedInternal(_visibleCache[i].CatalogOrder, true, limit);
        }

        return _selectedCount > countBefore
          ? SelectionChange.Selected
          : SelectionChange.None;
      }
    }

    /// <summary>
    /// Fail-safe predicate indicating whether the selected count exceeds
    /// the building's remaining genepack storage capacity.
    /// </summary>
    /// <param name="remainingCapacity">Remaining building slots.</param>
    /// <returns>
    /// <c>true</c> when selected count exceeds capacity and generation must
    /// be disabled; otherwise <c>false</c>.
    /// </returns>
    public bool ExceedsRemainingCapacity(int remainingCapacity) {
      int limit = Math.Max(0, remainingCapacity);
      lock (_sync) {
        return _selectedCount > limit;
      }
    }

    /// <summary>
    /// Determines whether the Generate action is currently allowed.
    /// </summary>
    /// <param name="remainingCapacity">Remaining building slots.</param>
    /// <returns>
    /// <c>true</c> if at least one item is selected and total selection does
    /// not exceed <paramref name="remainingCapacity"/>.
    /// </returns>
    public bool CanGenerate(int remainingCapacity) {
      int limit = Math.Max(0, remainingCapacity);
      lock (_sync) {
        return _selectedCount > 0 && _selectedCount <= limit;
      }
    }

    /// <summary>
    /// Returns all currently selected entries ordered by original catalog
    /// order.
    /// </summary>
    /// <returns>Selected catalog entries.</returns>
    public List<GenepackCatalogEntry> GetSelectedEntries() {
      lock (_sync) {
        var result = new List<GenepackCatalogEntry>(_selectedCount);
        if (_selectedCount == 0) {
          return result;
        }

        for (int i = 0; i < _catalog.Length; i++) {
          GenepackCatalogEntry entry = _catalog[i];
          if (IsSelectedInternal(entry.CatalogOrder)) {
            result.Add(entry);
          }
        }
        return result;
      }
    }

    private static bool CheckDenseUniqueCatalogOrders(
      GenepackCatalogEntry[] catalog) {
      var seen = new bool[catalog.Length];
      for (int i = 0; i < catalog.Length; i++) {
        int order = catalog[i].CatalogOrder;
        if ((uint)order >= (uint)catalog.Length || seen[order]) {
          return false;
        }
        seen[order] = true;
      }
      return true;
    }

    private bool IsSelectedInternal(int catalogOrder) {
      return (uint)catalogOrder < (uint)_selected.Length
        && _selected[catalogOrder];
    }

    private void SetSelectionBitUnchecked(int catalogOrder, bool selected) {
      if ((uint)catalogOrder >= (uint)_selected.Length) {
        return;
      }

      bool current = _selected[catalogOrder];
      if (current == selected) {
        return;
      }

      _selected[catalogOrder] = selected;
      _selectedCount += selected ? 1 : -1;
      _headerStateDirty = true;
    }

    private bool TrySetSelectedInternal(
      int catalogOrder,
      bool selected,
      int limit) {
      if ((uint)catalogOrder >= (uint)_selected.Length) {
        return false;
      }

      if (!selected) {
        if (_selected[catalogOrder]) {
          _selected[catalogOrder] = false;
          _selectedCount--;
          _headerStateDirty = true;
        }
        return true;
      }

      if (_selected[catalogOrder]) {
        return true;
      }

      if (_selectedCount >= limit) {
        return false;
      }

      _selected[catalogOrder] = true;
      _selectedCount++;
      _headerStateDirty = true;
      return true;
    }

    private SelectionChange UpdateDragIncrementalInternal(
      int currentVisibleIndex,
      int limit) {
      bool anyAdded = false;
      bool anyRemoved = false;
      int anchor = _dragAnchorVisibleIndex;
      int last = _dragLastVisibleIndex;

      bool crossedAnchor = (last > anchor && currentVisibleIndex < anchor)
        || (last < anchor && currentVisibleIndex > anchor);

      if (crossedAnchor) {
        // Restore rows on the previous side of the anchor, then extend
        // across the new side. Both ranges are disjoint because catalog
        // orders are unique on this fast path.
        RestoreVisibleRangeToSnapshot(
          last,
          anchor,
          ref anyAdded,
          ref anyRemoved);
        ApplyDragTargetToVisibleRange(
          anchor,
          currentVisibleIndex,
          limit,
          ref anyAdded,
          ref anyRemoved);
      } else {
        bool extending =
          Math.Abs(currentVisibleIndex - anchor) > Math.Abs(last - anchor);
        if (extending) {
          ApplyDragTargetToVisibleRange(
            last,
            currentVisibleIndex,
            limit,
            ref anyAdded,
            ref anyRemoved);
        } else {
          RestoreVisibleRangeToSnapshot(
            last,
            currentVisibleIndex,
            ref anyAdded,
            ref anyRemoved);
        }
      }

      return ClassifyDelta(anyAdded, anyRemoved);
    }

    private void ApplyDragTargetToVisibleRange(
      int exclusiveStart,
      int inclusiveEnd,
      int limit,
      ref bool anyAdded,
      ref bool anyRemoved) {
      if (exclusiveStart == inclusiveEnd) {
        return;
      }

      int step = inclusiveEnd > exclusiveStart ? 1 : -1;
      for (int i = exclusiveStart + step; ; i += step) {
        int order = _visibleCache[i].CatalogOrder;
        bool before = IsSelectedInternal(order);
        TrySetSelectedInternal(order, _dragTargetSelected, limit);
        bool after = IsSelectedInternal(order);
        if (!before && after) {
          anyAdded = true;
        } else if (before && !after) {
          anyRemoved = true;
        }

        if (i == inclusiveEnd) {
          break;
        }
      }
    }

    private void RestoreVisibleRangeToSnapshot(
      int inclusiveStart,
      int exclusiveEnd,
      ref bool anyAdded,
      ref bool anyRemoved) {
      if (inclusiveStart == exclusiveEnd) {
        return;
      }

      int step = exclusiveEnd > inclusiveStart ? 1 : -1;
      for (int i = inclusiveStart; i != exclusiveEnd; i += step) {
        int order = _visibleCache[i].CatalogOrder;
        if ((uint)order >= (uint)_selected.Length) {
          continue;
        }

        bool before = _selected[order];
        bool snapshotVal = _dragSnapshot[order];
        if (before != snapshotVal) {
          SetSelectionBitUnchecked(order, snapshotVal);
          if (snapshotVal) {
            anyAdded = true;
          } else {
            anyRemoved = true;
          }
        }
      }
    }

    private SelectionChange UpdateDragWithReplayInternal(
      int currentVisibleIndex,
      int limit) {
      Array.Copy(_selected, _previousSelectionScratch, _selected.Length);
      Array.Copy(_dragSnapshot, _selected, _selected.Length);
      _selectedCount = CountTrue(_selected);
      _headerStateDirty = true;

      int step = currentVisibleIndex >= _dragAnchorVisibleIndex ? 1 : -1;
      for (int i = _dragAnchorVisibleIndex; ; i += step) {
        TrySetSelectedInternal(
          _visibleCache[i].CatalogOrder,
          _dragTargetSelected,
          limit);
        if (i == currentVisibleIndex) {
          break;
        }
      }

      _dragLastVisibleIndex = currentVisibleIndex;
      _dragCapacity = limit;
      return ClassifySelectionArrayTransition();
    }

    private static int CountTrue(bool[] flags) {
      int count = 0;
      for (int i = 0; i < flags.Length; i++) {
        if (flags[i]) {
          count++;
        }
      }
      return count;
    }

    private static SelectionChange ClassifyAnchorTransition(
      bool wasSelected,
      bool isSelected) {
      if (!wasSelected && isSelected) {
        return SelectionChange.Selected;
      }
      if (wasSelected && !isSelected) {
        return SelectionChange.Deselected;
      }
      return SelectionChange.None;
    }

    private SelectionChange ClassifySelectionArrayTransition() {
      bool anyAdded = false;
      bool anyRemoved = false;
      for (int i = 0; i < _selected.Length; i++) {
        bool now = _selected[i];
        bool prev = _previousSelectionScratch[i];
        if (now && !prev) {
          anyAdded = true;
        } else if (!now && prev) {
          anyRemoved = true;
        }

        if (anyAdded && anyRemoved) {
          break;
        }
      }

      return ClassifyDelta(anyAdded, anyRemoved);
    }

    private SelectionChange ClassifyDelta(bool anyAdded, bool anyRemoved) {
      if (anyAdded && !anyRemoved) {
        return SelectionChange.Selected;
      }
      if (anyRemoved && !anyAdded) {
        return SelectionChange.Deselected;
      }
      if (anyAdded && anyRemoved) {
        return _dragTargetSelected
          ? SelectionChange.Selected
          : SelectionChange.Deselected;
      }
      return SelectionChange.None;
    }

    private void ClearDragStateInternal() {
      _isDragSelecting = false;
      _dragAnchorVisibleIndex = -1;
      _dragLastVisibleIndex = -1;
      _dragTargetSelected = false;
      _dragCapacity = 0;
    }

    private SelectionHeaderState ComputeHeaderSelectionStateInternal() {
      if (_selectedCount == 0) {
        return SelectionHeaderState.Unchecked;
      }

      RebuildVisibleCacheIfNeeded();
      if (_visibleCache.Count == 0) {
        return SelectionHeaderState.Partial;
      }

      int visibleSelected = CountVisibleSelected();
      if (visibleSelected == _visibleCache.Count) {
        return SelectionHeaderState.Checked;
      }

      return SelectionHeaderState.Partial;
    }

    private int CountVisibleSelected() {
      int count = 0;
      for (int i = 0; i < _visibleCache.Count; i++) {
        if (IsSelectedInternal(_visibleCache[i].CatalogOrder)) {
          count++;
        }
      }
      return count;
    }

    private void RebuildVisibleCacheIfNeeded() {
      if (!_viewDirty) {
        return;
      }

      _visibleCache.Clear();
      bool hasQuery = !string.IsNullOrEmpty(_searchQuery);
      for (int i = 0; i < _catalog.Length; i++) {
        GenepackCatalogEntry entry = _catalog[i];
        if (!hasQuery || entry.Label.IndexOf(
          _searchQuery,
          StringComparison.OrdinalIgnoreCase) >= 0) {
          _visibleCache.Add(entry);
        }
      }

      if (_sortColumn != SortColumn.None &&
          _sortDirection != SortDirection.None) {
        _visibleCache.Sort(CompareEntries);
      }

      _visibleSnapshot = _visibleCache.Count == 0
        ? Array.Empty<GenepackCatalogEntry>()
        : Array.AsReadOnly(_visibleCache.ToArray());
      _viewDirty = false;
      _headerStateDirty = true;
    }

    private int CompareEntries(
      GenepackCatalogEntry left,
      GenepackCatalogEntry right) {
      int cmp = 0;
      switch (_sortColumn) {
        case SortColumn.Name:
          cmp = StringComparer.OrdinalIgnoreCase.Compare(
            left.Label,
            right.Label);
          break;
        case SortColumn.Complexity:
          cmp = left.Complexity.CompareTo(right.Complexity);
          break;
        case SortColumn.MetabolicEfficiency:
          cmp = left.MetabolicEfficiency.CompareTo(
            right.MetabolicEfficiency);
          break;
      }

      if (_sortDirection == SortDirection.Descending) {
        cmp = -cmp;
      }

      if (cmp != 0) {
        return cmp;
      }

      if (_sortColumn != SortColumn.Name) {
        cmp = StringComparer.OrdinalIgnoreCase.Compare(
          left.Label,
          right.Label);
        if (cmp != 0) {
          return cmp;
        }
      }

      return left.CatalogOrder.CompareTo(right.CatalogOrder);
    }
  }
}
