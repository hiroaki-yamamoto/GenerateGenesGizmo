using GenerateGenesGizmo.Logic;
using RimWorld;
using Verse;

namespace GenerateGenesGizmo.Services {
  /// <summary>
  /// Adapts RimWorld's <see cref="CompGenepackContainer"/> and owning
  /// <see cref="Building"/> to <see cref="IGenepackContainer"/>.
  /// </summary>
  public sealed class CompGenepackContainerAdapter : IGenepackContainer {
    private readonly Lock _sync = new Lock();
    private readonly Building _building;
    private readonly CompGenepackContainer _container;

    /// <summary>
    /// Initializes a new <see cref="CompGenepackContainerAdapter"/>.
    /// </summary>
    /// <param name="building">Owning container building.</param>
    /// <param name="container">Genepack storage component.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="building"/> or
    /// <paramref name="container"/> is <c>null</c>.
    /// </exception>
    public CompGenepackContainerAdapter(
      Building building,
      CompGenepackContainer container) {
      ArgumentNullException.ThrowIfNull(building);
      ArgumentNullException.ThrowIfNull(container);

      _building = building;
      _container = container;
    }

    /// <inheritdoc />
    public bool IsValid =>
      !_building.Destroyed && _building.Spawned && _building.Map != null;

    /// <inheritdoc />
    public int StorageLimit =>
      Math.Max(0, _container.Props?.maxCapacity ?? 0);

    /// <inheritdoc />
    public int StoredCount => _container.ContainedGenepacks?.Count ?? 0;

    /// <inheritdoc />
    public int RemainingCapacity => Math.Max(0, StorageLimit - StoredCount);

    /// <inheritdoc />
    public bool TryStore(Thing genepack) {
      if (genepack == null) {
        return false;
      }

      lock (_sync) {
        if (!IsValid || _container.innerContainer == null) {
          return false;
        }

        if (StoredCount >= StorageLimit) {
          return false;
        }

        return _container.innerContainer.TryAdd(genepack);
      }
    }

    /// <inheritdoc />
    public void ClearAll() {
      lock (_sync) {
        if (!IsValid || _container.innerContainer == null) {
          return;
        }

        _container.innerContainer.ClearAndDestroyContents();
      }
    }
  }
}
