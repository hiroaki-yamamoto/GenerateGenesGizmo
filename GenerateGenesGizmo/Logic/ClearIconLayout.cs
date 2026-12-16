namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Pure layout helper computing the upper-right overlay icon bounds for
  /// composite Gizmo icons.
  /// </summary>
  public static class ClearIconLayout {
    /// <summary>
    /// Default overlay scale relative to the base icon size.
    /// </summary>
    public const float DefaultOverlayScale = 0.42f;

    /// <summary>Default pixel inset from the icon edges.</summary>
    public const float DefaultInset = 2f;

    /// <summary>
    /// Computes the upper-right square bounds for the scaled-down Cancel
    /// overlay icon inside a Gizmo icon rectangle.
    /// </summary>
    /// <param name="x">Base icon X coordinate.</param>
    /// <param name="y">Base icon Y coordinate.</param>
    /// <param name="width">Base icon width.</param>
    /// <param name="height">Base icon height.</param>
    /// <param name="scale">
    /// Overlay scale factor clamped to <c>[0.1, 1.0]</c>.
    /// </param>
    /// <param name="inset">Inset margin from the upper-right corner.</param>
    /// <returns>
    /// Tuple containing overlay X, Y, and square side length.
    /// </returns>
    public static (float X, float Y, float Size) CalculateOverlayBounds(
      float x,
      float y,
      float width,
      float height,
      float scale = DefaultOverlayScale,
      float inset = DefaultInset) {
      float minDim = Math.Max(0f, Math.Min(width, height));
      float clampedScale = Math.Clamp(scale, 0.1f, 1f);
      float clampedInset = Math.Max(0f, inset);
      float size = minDim * clampedScale;
      float overlayX = x + Math.Max(0f, width - size - clampedInset);
      float overlayY = y + clampedInset;
      return (overlayX, overlayY, size);
    }
  }
}
