using GenerateGenesGizmo.Logic;
using Xunit;

namespace GenerateGenesGizmo.Tests {
  public sealed class TableColumnLayoutTests {
    [Fact]
    public void Compute_DistributesColumnsContiguouslyForWideTable() {
      TableColumnLayout layout = TableColumnLayout.Compute(
        startX: 12f,
        totalWidth: 700f);

      float expectedNameWidth = 700f
        - TableColumnLayout.DefaultComplexityColumnWidth
        - TableColumnLayout.DefaultMetabolismColumnWidth
        - TableColumnLayout.DefaultCheckboxColumnWidth;

      Assert.Equal(12f, layout.NameX, precision: 3);
      Assert.Equal(expectedNameWidth, layout.NameWidth, precision: 3);
      Assert.Equal(
        layout.NameX + layout.NameWidth,
        layout.ComplexityX,
        precision: 3);
      Assert.Equal(
        TableColumnLayout.DefaultComplexityColumnWidth,
        layout.ComplexityWidth,
        precision: 3);
      Assert.Equal(
        layout.ComplexityX + layout.ComplexityWidth,
        layout.MetabolismX,
        precision: 3);
      Assert.Equal(
        TableColumnLayout.DefaultMetabolismColumnWidth,
        layout.MetabolismWidth,
        precision: 3);
      Assert.Equal(
        layout.MetabolismX + layout.MetabolismWidth,
        layout.CheckboxX,
        precision: 3);
      Assert.Equal(
        TableColumnLayout.DefaultCheckboxColumnWidth,
        layout.CheckboxWidth,
        precision: 3);
      Assert.Equal(
        12f + 700f,
        layout.CheckboxX + layout.CheckboxWidth,
        precision: 3);
    }

    [Fact]
    public void Compute_EnforcesMinimumNameWidthWhenNarrow() {
      TableColumnLayout layout = TableColumnLayout.Compute(
        startX: 0f,
        totalWidth: 200f);

      Assert.Equal(
        TableColumnLayout.MinNameColumnWidth,
        layout.NameWidth,
        precision: 3);
      Assert.Equal(
        TableColumnLayout.MinNameColumnWidth,
        layout.ComplexityX,
        precision: 3);
    }
  }
}
