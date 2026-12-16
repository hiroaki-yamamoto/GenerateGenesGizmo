using GenerateGenesGizmo.Logic;
using UnityEngine;

namespace GenerateGenesGizmo.UI {
  /// <summary>
  /// Renders the scaled-down Cancel icon overlay in the upper-right corner of
  /// a Gizmo icon rectangle.
  /// </summary>
  public static class ClearIconRenderer {
    /// <summary>
    /// Draws <paramref name="overlayTex"/> in the upper-right corner of
    /// <paramref name="iconRect"/> while preserving <see cref="GUI.color"/>.
    /// </summary>
    /// <param name="iconRect">
    /// Destination rectangle of the base Gizmo icon.
    /// </param>
    /// <param name="overlayTex">Cancel overlay texture to draw.</param>
    /// <param name="disabled">Whether the parent Gizmo is disabled.</param>
    /// <param name="lowLight">
    /// Whether the Gizmo is rendered in low-light mode.
    /// </param>
    public static void DrawCancelOverlay(
      Rect iconRect,
      Texture2D? overlayTex,
      bool disabled,
      bool lowLight) {
      if (overlayTex == null) {
        return;
      }

      (float x, float y, float size) = ClearIconLayout.CalculateOverlayBounds(
        iconRect.x,
        iconRect.y,
        iconRect.width,
        iconRect.height);

      if (size <= 0f) {
        return;
      }

      Color prevColor = GUI.color;
      Color overlayColor = disabled
        ? new Color(0.65f, 0.65f, 0.65f, 0.7f)
        : Color.white;
      if (lowLight) {
        overlayColor.a *= 0.6f;
      }

      GUI.color = overlayColor;
      GUI.DrawTexture(new Rect(x, y, size, size), overlayTex);
      GUI.color = prevColor;
    }
  }
}
