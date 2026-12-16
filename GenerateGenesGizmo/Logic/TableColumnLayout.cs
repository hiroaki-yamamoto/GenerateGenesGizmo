namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Immutable horizontal bounds for the four columns in the genepack
  /// selection table.
  /// </summary>
  /// <param name="NameX">Left edge of the Name column.</param>
  /// <param name="NameWidth">Width of the Name column.</param>
  /// <param name="ComplexityX">Left edge of the Complexity column.</param>
  /// <param name="ComplexityWidth">Width of the Complexity column.</param>
  /// <param name="MetabolismX">
  /// Left edge of the Metabolic Efficiency column.
  /// </param>
  /// <param name="MetabolismWidth">
  /// Width of the Metabolic Efficiency column.
  /// </param>
  /// <param name="CheckboxX">
  /// Left edge of the selection checkbox column.
  /// </param>
  /// <param name="CheckboxWidth">
  /// Width of the selection checkbox column.
  /// </param>
  public readonly record struct TableColumnLayout(
    float NameX,
    float NameWidth,
    float ComplexityX,
    float ComplexityWidth,
    float MetabolismX,
    float MetabolismWidth,
    float CheckboxX,
    float CheckboxWidth) {
    /// <summary>Fixed width of the selection checkbox column.</summary>
    public const float DefaultCheckboxColumnWidth = 44f;

    /// <summary>Fixed width of the Complexity column.</summary>
    public const float DefaultComplexityColumnWidth = 105f;

    /// <summary>Fixed width of the Metabolic Efficiency column.</summary>
    public const float DefaultMetabolismColumnWidth = 155f;

    /// <summary>Minimum width reserved for the Name column.</summary>
    public const float MinNameColumnWidth = 120f;

    /// <summary>
    /// Computes column positions and widths for a table row or header
    /// spanning <paramref name="totalWidth"/> starting at
    /// <paramref name="startX"/>.
    /// </summary>
    /// <param name="startX">Left X coordinate of the content area.</param>
    /// <param name="totalWidth">Total available content width.</param>
    /// <returns>Calculated <see cref="TableColumnLayout"/>.</returns>
    public static TableColumnLayout Compute(float startX, float totalWidth) {
      float checkboxWidth = DefaultCheckboxColumnWidth;
      float metabolismWidth = DefaultMetabolismColumnWidth;
      float complexityWidth = DefaultComplexityColumnWidth;
      float fixedSum = checkboxWidth + metabolismWidth + complexityWidth;
      float nameWidth = Math.Max(MinNameColumnWidth, totalWidth - fixedSum);

      float nameX = startX;
      float complexityX = nameX + nameWidth;
      float metabolismX = complexityX + complexityWidth;
      float checkboxX = metabolismX + metabolismWidth;

      return new TableColumnLayout(
        nameX,
        nameWidth,
        complexityX,
        complexityWidth,
        metabolismX,
        metabolismWidth,
        checkboxX,
        checkboxWidth);
    }
  }
}
