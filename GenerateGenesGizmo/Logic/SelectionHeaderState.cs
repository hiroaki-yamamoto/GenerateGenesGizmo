namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Represents the tri-state visual status of the selection header checkbox.
  /// </summary>
  public enum SelectionHeaderState {
    /// <summary>No items are currently selected.</summary>
    Unchecked = 0,

    /// <summary>All visible items are currently selected.</summary>
    Checked = 1,

    /// <summary>A non-empty subset of items is currently selected.</summary>
    Partial = 2,
  }
}
