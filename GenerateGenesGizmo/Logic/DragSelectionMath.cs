namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Pure coordinate and auto-scroll calculations for list drag selection.
  /// </summary>
  public static class DragSelectionMath {
    private const float MinAutoScrollSpeed = 120f;
    private const float MaxAutoScrollSpeed = 540f;
    private const float AutoScrollRampDistance = 80f;

    /// <summary>
    /// Resolves the zero-based visible row index under
    /// <paramref name="mouseY"/> when it lies within the viewport and over an
    /// existing row.
    /// </summary>
    /// <param name="mouseY">Pointer Y coordinate in GUI space.</param>
    /// <param name="viewportTop">
    /// Top Y coordinate of the scroll viewport.
    /// </param>
    /// <param name="viewportHeight">Height of the scroll viewport.</param>
    /// <param name="scrollY">Current vertical scroll offset.</param>
    /// <param name="rowHeight">Height of a single list row.</param>
    /// <param name="rowCount">Total number of visible rows.</param>
    /// <param name="rowIndex">
    /// Resolved zero-based row index, or <c>-1</c> if out of bounds.
    /// </param>
    /// <returns>
    /// <c>true</c> if <paramref name="mouseY"/> hits an existing visible row;
    /// otherwise <c>false</c>.
    /// </returns>
    public static bool TryGetRowIndexAtY(
      float mouseY,
      float viewportTop,
      float viewportHeight,
      float scrollY,
      float rowHeight,
      int rowCount,
      out int rowIndex) {
      rowIndex = -1;
      if (rowCount <= 0 || rowHeight <= 0f || viewportHeight <= 0f) {
        return false;
      }

      if (mouseY < viewportTop || mouseY >= viewportTop + viewportHeight) {
        return false;
      }

      float contentY = (mouseY - viewportTop) + Math.Max(0f, scrollY);
      int candidate = (int)Math.Floor(contentY / rowHeight);
      if (candidate < 0 || candidate >= rowCount) {
        return false;
      }

      rowIndex = candidate;
      return true;
    }

    /// <summary>
    /// Computes the clamped zero-based visible row index during an active
    /// drag session, clamping <paramref name="mouseY"/> to viewport bounds.
    /// </summary>
    /// <param name="mouseY">Pointer Y coordinate in GUI space.</param>
    /// <param name="viewportTop">
    /// Top Y coordinate of the scroll viewport.
    /// </param>
    /// <param name="viewportHeight">Height of the scroll viewport.</param>
    /// <param name="scrollY">Current vertical scroll offset.</param>
    /// <param name="rowHeight">Height of a single list row.</param>
    /// <param name="rowCount">Total number of visible rows.</param>
    /// <returns>
    /// Clamped zero-based row index, or <c>-1</c> when no rows are available.
    /// </returns>
    public static int ClampRowIndexForDrag(
      float mouseY,
      float viewportTop,
      float viewportHeight,
      float scrollY,
      float rowHeight,
      int rowCount) {
      if (rowCount <= 0 || rowHeight <= 0f) {
        return -1;
      }

      float safeBottom = Math.Max(
        viewportTop,
        viewportTop + Math.Max(0f, viewportHeight) - 0.01f);
      float clampedY = Math.Clamp(mouseY, viewportTop, safeBottom);
      float contentY = (clampedY - viewportTop) + Math.Max(0f, scrollY);
      int candidate = (int)Math.Floor(contentY / rowHeight);
      return Math.Clamp(candidate, 0, rowCount - 1);
    }

    /// <summary>
    /// Computes the next vertical scroll offset when the pointer is dragged
    /// above <paramref name="viewportTop"/> or below
    /// <paramref name="viewportBottom"/>.
    /// </summary>
    /// <param name="mouseY">Pointer Y coordinate in GUI space.</param>
    /// <param name="viewportTop">
    /// Top Y coordinate of the scroll viewport.
    /// </param>
    /// <param name="viewportBottom">
    /// Bottom Y coordinate of the scroll viewport.
    /// </param>
    /// <param name="scrollY">Current vertical scroll offset.</param>
    /// <param name="maxScrollY">Maximum valid vertical scroll offset.</param>
    /// <param name="dt">Elapsed frame time in seconds.</param>
    /// <returns>
    /// Updated vertical scroll offset clamped to valid bounds.
    /// </returns>
    public static float ComputeAutoScrollY(
      float mouseY,
      float viewportTop,
      float viewportBottom,
      float scrollY,
      float maxScrollY,
      float dt) {
      float clampedMax = Math.Max(0f, maxScrollY);
      float clampedScroll = Math.Clamp(scrollY, 0f, clampedMax);
      if (clampedMax <= 0f || dt <= 0f) {
        return clampedScroll;
      }

      float direction;
      float overflow;
      if (mouseY < viewportTop) {
        direction = -1f;
        overflow = viewportTop - mouseY;
      } else if (mouseY > viewportBottom) {
        direction = 1f;
        overflow = mouseY - viewportBottom;
      } else {
        return clampedScroll;
      }

      float t = Math.Clamp(overflow / AutoScrollRampDistance, 0f, 1f);
      float speed = MinAutoScrollSpeed
        + (MaxAutoScrollSpeed - MinAutoScrollSpeed) * t;
      return Math.Clamp(
        clampedScroll + direction * speed * dt,
        0f,
        clampedMax);
    }
  }
}
