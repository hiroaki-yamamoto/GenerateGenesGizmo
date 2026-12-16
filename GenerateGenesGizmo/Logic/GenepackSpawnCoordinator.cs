namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Summarizes the outcome of spawning and storing genepacks.
  /// </summary>
  /// <param name="StoredCount">
  /// Number of genepacks stored directly inside the container.
  /// </param>
  /// <param name="ScatteredCount">
  /// Number of overflow genepacks scattered around the building.
  /// </param>
  public readonly record struct SpawnResult(
    int StoredCount,
    int ScatteredCount);

  /// <summary>
  /// Pure coordination logic for storing generated items in a container and
  /// falling back to scattering overflow items around the building.
  /// </summary>
  public static class GenepackSpawnCoordinator {
    /// <summary>
    /// Processes each item in <paramref name="items"/> by attempting storage
    /// first and invoking <paramref name="scatter"/> on overflow.
    /// </summary>
    /// <typeparam name="TItem">Type of generated item.</typeparam>
    /// <param name="items">Items to store or scatter.</param>
    /// <param name="tryStore">Attempt to store a single item.</param>
    /// <param name="scatter">Fallback handler for overflow items.</param>
    /// <returns>Counts of stored and scattered items.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when any argument is <c>null</c>.
    /// </exception>
    public static SpawnResult Execute<TItem>(
      IEnumerable<TItem> items,
      Func<TItem, bool> tryStore,
      Action<TItem> scatter) where TItem : class {
      if (items == null) {
        throw new ArgumentNullException(nameof(items));
      }
      if (tryStore == null) {
        throw new ArgumentNullException(nameof(tryStore));
      }
      if (scatter == null) {
        throw new ArgumentNullException(nameof(scatter));
      }

      int stored = 0;
      int scattered = 0;

      foreach (TItem item in items) {
        if (item == null) {
          continue;
        }

        if (tryStore(item)) {
          stored++;
        } else {
          scatter(item);
          scattered++;
        }
      }

      return new SpawnResult(stored, scattered);
    }
  }
}
