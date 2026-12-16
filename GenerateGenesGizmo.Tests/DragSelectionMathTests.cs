using GenerateGenesGizmo.Logic;
using Xunit;

namespace GenerateGenesGizmo.Tests {
  public sealed class DragSelectionMathTests {
    [Fact]
    public void TryGetRowIndexAtY_ResolvesVisibleRowsAndRejectsOutOfBounds() {
      Assert.True(DragSelectionMath.TryGetRowIndexAtY(
        mouseY: 105f,
        viewportTop: 100f,
        viewportHeight: 200f,
        scrollY: 0f,
        rowHeight: 32f,
        rowCount: 10,
        out int firstRow));
      Assert.Equal(0, firstRow);

      Assert.True(DragSelectionMath.TryGetRowIndexAtY(
        mouseY: 140f,
        viewportTop: 100f,
        viewportHeight: 200f,
        scrollY: 64f,
        rowHeight: 32f,
        rowCount: 10,
        out int scrolledRow));
      Assert.Equal(3, scrolledRow);

      Assert.False(DragSelectionMath.TryGetRowIndexAtY(
        mouseY: 99f,
        viewportTop: 100f,
        viewportHeight: 200f,
        scrollY: 0f,
        rowHeight: 32f,
        rowCount: 10,
        out _));

      // Empty space below the final row inside a taller viewport.
      Assert.False(DragSelectionMath.TryGetRowIndexAtY(
        mouseY: 200f,
        viewportTop: 100f,
        viewportHeight: 200f,
        scrollY: 0f,
        rowHeight: 32f,
        rowCount: 2,
        out _));
    }

    [Fact]
    public void ClampRowIndexForDrag_ClampsAboveAndBelowViewport() {
      Assert.Equal(0, DragSelectionMath.ClampRowIndexForDrag(
        mouseY: 20f,
        viewportTop: 100f,
        viewportHeight: 160f,
        scrollY: 0f,
        rowHeight: 32f,
        rowCount: 20));

      Assert.Equal(6, DragSelectionMath.ClampRowIndexForDrag(
        mouseY: 400f,
        viewportTop: 100f,
        viewportHeight: 160f,
        scrollY: 64f,
        rowHeight: 32f,
        rowCount: 20));

      Assert.Equal(19, DragSelectionMath.ClampRowIndexForDrag(
        mouseY: 400f,
        viewportTop: 100f,
        viewportHeight: 160f,
        scrollY: 600f,
        rowHeight: 32f,
        rowCount: 20));

      Assert.Equal(-1, DragSelectionMath.ClampRowIndexForDrag(
        mouseY: 120f,
        viewportTop: 100f,
        viewportHeight: 160f,
        scrollY: 0f,
        rowHeight: 32f,
        rowCount: 0));
    }

    [Fact]
    public void ComputeAutoScrollY_ScrollsOnlyOutsideViewportAndClamps() {
      float inside = DragSelectionMath.ComputeAutoScrollY(
        mouseY: 150f,
        viewportTop: 100f,
        viewportBottom: 260f,
        scrollY: 50f,
        maxScrollY: 300f,
        dt: 0.05f);
      Assert.Equal(50f, inside);

      float scrolledUp = DragSelectionMath.ComputeAutoScrollY(
        mouseY: 60f,
        viewportTop: 100f,
        viewportBottom: 260f,
        scrollY: 50f,
        maxScrollY: 300f,
        dt: 0.05f);
      Assert.True(scrolledUp < 50f);
      Assert.True(scrolledUp >= 0f);

      float scrolledDown = DragSelectionMath.ComputeAutoScrollY(
        mouseY: 340f,
        viewportTop: 100f,
        viewportBottom: 260f,
        scrollY: 290f,
        maxScrollY: 300f,
        dt: 0.1f);
      Assert.Equal(300f, scrolledDown);
    }
  }
}
