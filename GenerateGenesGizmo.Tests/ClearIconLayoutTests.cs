using GenerateGenesGizmo.Logic;
using Xunit;

namespace GenerateGenesGizmo.Tests {
  public sealed class ClearIconLayoutTests {
    [Fact]
    public void CalculateOverlayBounds_PlacesScaledIconInUpperRightCorner() {
      (float x, float y, float size) = ClearIconLayout.CalculateOverlayBounds(
        10f,
        20f,
        64f,
        64f,
        scale: 0.4f,
        inset: 2f);

      Assert.Equal(25.6f, size, precision: 3);
      Assert.Equal(46.4f, x, precision: 3);
      Assert.Equal(22f, y, precision: 3);
      Assert.True(x >= 10f + 32f);
      Assert.True(x + size <= 10f + 64f);
      Assert.True(y >= 20f);
      Assert.True(y + size <= 20f + 32f);
    }
  }
}
