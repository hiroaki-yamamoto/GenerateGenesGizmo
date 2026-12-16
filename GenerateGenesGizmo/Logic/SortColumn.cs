namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Identifies the column currently used to sort the genepack list.
  /// </summary>
  public enum SortColumn {
    /// <summary>No active sort column; preserves catalog order.</summary>
    None = 0,

    /// <summary>Sort by gene display name.</summary>
    Name = 1,

    /// <summary>Sort by gene complexity (<c>biostatCpx</c>).</summary>
    Complexity = 2,

    /// <summary>Sort by metabolic efficiency (<c>biostatMet</c>).</summary>
    MetabolicEfficiency = 3,
  }
}
