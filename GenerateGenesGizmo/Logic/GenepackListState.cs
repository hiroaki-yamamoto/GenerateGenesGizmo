using System.Threading;

namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Thread-safe state manager for filtering, sorting, and capacity-guarded
  /// selection of genepack catalog entries.
  /// </summary>
  public sealed class GenepackListState {
    private readonly Lock _sync = new Lock();
    private readonly List<GenepackCatalogEntry> _catalog;
    private readonly HashSet<int> _selectedOrders = new HashSet<int>();
    private readonly HashSet<int> _dragSnapshot = new HashSet<int>();
    private readonly HashSet<int> _previousSelectionScratch =
      new HashSet<int>();
    private readonly List<GenepackCatalogEntry> _visibleCache =
      new List<GenepackCatalogEntry>();

    private string _searchQuery = string.Empty;
    private SortColumn _sortColumn = SortColumn.None;
    private SortDirection _sortDirection = SortDirection.None;
    private bool _viewDirty = true;
    private bool _isDragSelecting;
    private int _dragAnchorVisibleIndex = -1;
    private int _dragLastVisibleIndex = -1;
    private bool _dragTargetSelected;

    /// <summary>
    /// Initializes a new <see cref="GenepackListState"/> with the specified
    /// catalog entries in default order.
    /// </summary>
    /// <param name="entries">Catalog entries to manage.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="entries"/> is <c>null</c>.
    /// </exception>
    public GenepackListState(IEnumerable<GenepackCatalogEntry> entries) {
      if (entries == null) {
        throw new ArgumentNullException(nameof(entries));
      }

      _catalog = new List<GenepackCatalogEntry>(entries);
    }

    /// <summary>Gets the total number of catalog entries.</summary>
    public int TotalCount => _catalog.Count;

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
          return _selectedOrders.Count;
        }
      }
    }

    /// <summary>
    /// Returns a snapshot of visible entries matching the current search
    /// query and sort settings. Recomputes only when dirty.
    /// </summary>
    /// <returns>Read-only list of currently visible entries.</returns>
    public IReadOnlyList<GenepackCatalogEntry> GetVisibleEntries() {
      lock (_sync) {
        RebuildVisibleCacheIfNeeded();
        return _visibleCache.AsReadOnly();
      }
    }

    /// <summary>
    /// Copies the currently visible entries into <paramref name="dest"/>
    /// without allocating a new wrapper when called inside frame rendering.
    /// </summary>
    /// <param name="dest">Destination list cleared and populated.</param>
    public void CopyVisibleEntriesTo(List<GenepackCatalogEntry> dest) {
      if (dest == null) {
        throw new ArgumentNullException(nameof(dest));
      }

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
          return;
        }

        if (_sortColumn != column) {
          _sortColumn = column;
          _sortDirection = SortDirection.Ascending;
          _viewDirty = true;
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
        return _selectedOrders.Contains(catalogOrder);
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
        return _selectedOrders.Count < limit;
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
          remainingCapacity);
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
      lock (_sync) {
        RebuildVisibleCacheIfNeeded();
        if (visibleIndex < 0 || visibleIndex >= _visibleCache.Count) {
          ClearDragStateInternal();
          selectionChange = SelectionChange.None;
          return false;
        }

        _dragSnapshot.Clear();
        foreach (int order in _selectedOrders) {
          _dragSnapshot.Add(order);
        }

        GenepackCatalogEntry anchor = _visibleCache[visibleIndex];
        bool wasSelected = _selectedOrders.Contains(anchor.CatalogOrder);
        _dragTargetSelected = !wasSelected;
        _dragAnchorVisibleIndex = visibleIndex;
        _dragLastVisibleIndex = visibleIndex;
        _isDragSelecting = true;

        TrySetSelectedInternal(
          anchor.CatalogOrder,
          _dragTargetSelected,
          remainingCapacity);

        bool isSelected = _selectedOrders.Contains(anchor.CatalogOrder);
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

        _previousSelectionScratch.Clear();
        foreach (int order in _selectedOrders) {
          _previousSelectionScratch.Add(order);
        }

        _selectedOrders.Clear();
        foreach (int order in _dragSnapshot) {
          _selectedOrders.Add(order);
        }

        int step = currentVisibleIndex >= _dragAnchorVisibleIndex ? 1 : -1;
        for (int i = _dragAnchorVisibleIndex; ; i += step) {
          TrySetSelectedInternal(
            _visibleCache[i].CatalogOrder,
            _dragTargetSelected,
            remainingCapacity);
          if (i == currentVisibleIndex) {
            break;
          }
        }

        _dragLastVisibleIndex = currentVisibleIndex;
        return ClassifySelectionSetTransition();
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
        if (_selectedOrders.Count == 0) {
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
          int beforeCount = _selectedOrders.Count;
          foreach (GenepackCatalogEntry entry in _visibleCache) {
            _selectedOrders.Remove(entry.CatalogOrder);
          }
          return _selectedOrders.Count < beforeCount
            ? SelectionChange.Deselected
            : SelectionChange.None;
        }

        if (_selectedOrders.Count >= limit) {
          int beforeCount = _selectedOrders.Count;
          _selectedOrders.Clear();
          return beforeCount > 0
            ? SelectionChange.Deselected
            : SelectionChange.None;
        }

        int countBefore = _selectedOrders.Count;
        foreach (GenepackCatalogEntry entry in _visibleCache) {
          if (_selectedOrders.Count >= limit) {
            break;
          }

          _selectedOrders.Add(entry.CatalogOrder);
        }

        return _selectedOrders.Count > countBefore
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
        return _selectedOrders.Count > limit;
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
        return _selectedOrders.Count > 0 && _selectedOrders.Count <= limit;
      }
    }

    /// <summary>
    /// Returns all currently selected entries ordered by original catalog
    /// order.
    /// </summary>
    /// <returns>Selected catalog entries.</returns>
    public List<GenepackCatalogEntry> GetSelectedEntries() {
      lock (_sync) {
        var result = new List<GenepackCatalogEntry>(_selectedOrders.Count);
        foreach (GenepackCatalogEntry entry in _catalog) {
          if (_selectedOrders.Contains(entry.CatalogOrder)) {
            result.Add(entry);
          }
        }
        return result;
      }
    }

    private bool TrySetSelectedInternal(
      int catalogOrder,
      bool selected,
      int remainingCapacity) {
      if (catalogOrder < 0 || catalogOrder >= _catalog.Count) {
        return false;
      }

      if (!selected) {
        _selectedOrders.Remove(catalogOrder);
        return true;
      }

      if (_selectedOrders.Contains(catalogOrder)) {
        return true;
      }

      int limit = Math.Max(0, remainingCapacity);
      if (_selectedOrders.Count >= limit) {
        return false;
      }

      _selectedOrders.Add(catalogOrder);
      return true;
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

    private SelectionChange ClassifySelectionSetTransition() {
      bool anyAdded = false;
      foreach (int order in _selectedOrders) {
        if (!_previousSelectionScratch.Contains(order)) {
          anyAdded = true;
          break;
        }
      }

      bool anyRemoved = false;
      foreach (int order in _previousSelectionScratch) {
        if (!_selectedOrders.Contains(order)) {
          anyRemoved = true;
          break;
        }
      }

      _previousSelectionScratch.Clear();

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
      _dragSnapshot.Clear();
    }

    private int CountVisibleSelected() {
      int count = 0;
      foreach (GenepackCatalogEntry entry in _visibleCache) {
        if (_selectedOrders.Contains(entry.CatalogOrder)) {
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
      foreach (GenepackCatalogEntry entry in _catalog) {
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

      _viewDirty = false;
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

      cmp = StringComparer.OrdinalIgnoreCase.Compare(
        left.Label,
        right.Label);
      if (cmp != 0) {
        return cmp;
      }

      return left.CatalogOrder.CompareTo(right.CatalogOrder);
    }
  }
}
