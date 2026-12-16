using GenerateGenesGizmo.Logic;
using Xunit;

namespace GenerateGenesGizmo.Tests {
  public sealed class GenepackSpawnCoordinatorTests {
    [Fact]
    public void Execute_StoresAllWhenWithinCapacity() {
      var items = new[] { "pack1", "pack2", "pack3" };
      var stored = new List<string>();
      var scattered = new List<string>();

      SpawnResult result = GenepackSpawnCoordinator.Execute(
        items,
        item => {
          if (stored.Count >= 4) {
            return false;
          }
          stored.Add(item);
          return true;
        },
        scattered.Add);

      Assert.Equal(3, result.StoredCount);
      Assert.Equal(0, result.ScatteredCount);
      Assert.Equal(items, stored);
      Assert.Empty(scattered);
    }

    [Fact]
    public void Execute_ScattersOverflowItemsWhenCapacityExceeded() {
      var items = new[] { "pack1", "pack2", "pack3", "pack4" };
      var stored = new List<string>();
      var scattered = new List<string>();

      SpawnResult result = GenepackSpawnCoordinator.Execute(
        items,
        item => {
          if (stored.Count >= 2) {
            return false;
          }
          stored.Add(item);
          return true;
        },
        scattered.Add);

      Assert.Equal(2, result.StoredCount);
      Assert.Equal(2, result.ScatteredCount);
      Assert.Equal(new[] { "pack1", "pack2" }, stored);
      Assert.Equal(new[] { "pack3", "pack4" }, scattered);
    }
  }
}
