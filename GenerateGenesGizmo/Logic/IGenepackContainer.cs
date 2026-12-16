using Verse;

namespace GenerateGenesGizmo.Logic {
  /// <summary>
  /// Abstracts genepack storage operations on a RimWorld container building so
  /// spawning and UI logic remain decoupled and testable.
  /// </summary>
  public interface IGenepackContainer {
    /// <summary>
    /// Gets a value indicating whether the underlying building is still valid
    /// and spawned on a map.
    /// </summary>
    bool IsValid { get; }

    /// <summary>
    /// Gets the maximum number of genepacks allowed by the building.
    /// </summary>
    int StorageLimit { get; }

    /// <summary>
    /// Gets the number of genepacks currently stored in the building.
    /// </summary>
    int StoredCount { get; }

    /// <summary>
    /// Gets the remaining available storage slots, clamped to zero.
    /// </summary>
    int RemainingCapacity { get; }

    /// <summary>
    /// Attempts to insert a genepack into the container.
    /// </summary>
    /// <param name="genepack">Genepack thing to store.</param>
    /// <returns><c>true</c> if stored; <c>false</c> otherwise.</returns>
    bool TryStore(Thing genepack);

    /// <summary>
    /// Removes and destroys all genepacks currently stored in the container.
    /// </summary>
    void ClearAll();
  }
}
