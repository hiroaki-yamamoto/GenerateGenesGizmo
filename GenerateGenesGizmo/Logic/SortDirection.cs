namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Identifies the active sort direction for a sortable column.
  /// </summary>
  public enum SortDirection {
    /// <summary>No sorting applied; preserves catalog order.</summary>
    None = 0,

    /// <summary>Sort from lowest / A to highest / Z.</summary>
    Ascending = 1,

    /// <summary>Sort from highest / Z to lowest / A.</summary>
    Descending = 2,
  }
}
