namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Immutable row entry describing a selectable single-gene genepack.
  /// </summary>
  public sealed class GenepackCatalogEntry {
    /// <summary>
    /// Initializes a new <see cref="GenepackCatalogEntry"/> instance.
    /// </summary>
    /// <param name="catalogOrder">Zero-based index in catalog order.</param>
    /// <param name="id">Stable unique identifier for the gene entry.</param>
    /// <param name="label">Display label used for UI and searching.</param>
    /// <param name="complexity">Gene complexity cost.</param>
    /// <param name="metabolicEfficiency">Gene metabolic efficiency.</param>
    public GenepackCatalogEntry(
      int catalogOrder,
      string id,
      string label,
      int complexity,
      int metabolicEfficiency) {
      if (id == null) {
        throw new ArgumentNullException(nameof(id));
      }
      if (label == null) {
        throw new ArgumentNullException(nameof(label));
      }

      CatalogOrder = catalogOrder;
      Id = id;
      Label = label;
      Complexity = complexity;
      MetabolicEfficiency = metabolicEfficiency;
    }

    /// <summary>Gets the zero-based original catalog index.</summary>
    public int CatalogOrder { get; }

    /// <summary>Gets the stable identifier of the gene.</summary>
    public string Id { get; }

    /// <summary>Gets the display label used in the UI and search.</summary>
    public string Label { get; }

    /// <summary>Gets the gene complexity (<c>biostatCpx</c>).</summary>
    public int Complexity { get; }

    /// <summary>Gets the metabolic impact (<c>biostatMet</c>).</summary>
    public int MetabolicEfficiency { get; }
  }
}
