namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Represents the net selection transition produced by a list selection
  /// operation.
  /// </summary>
  public enum SelectionChange {
    /// <summary>No item selection state changed.</summary>
    None = 0,

    /// <summary>One or more items transitioned to selected.</summary>
    Selected = 1,

    /// <summary>One or more items transitioned to deselected.</summary>
    Deselected = 2,
  }
}
