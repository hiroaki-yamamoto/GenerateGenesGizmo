using GenerateGenesGizmo.Logic;
using RimWorld;
using Verse;

namespace GenerateGenesGizmo.Services {
  /// <summary>
  /// Builds gene catalog entries from RimWorld's loaded database and spawns
  /// single-gene genepacks into containers or scatters overflow items.
  /// </summary>
  public static class GenepackSpawnerService {
    /// <summary>
    /// Reads <see cref="DefDatabase{GeneDef}.AllDefsListForReading"/> in
    /// catalog order without copying the underlying database collection.
    /// </summary>
    /// <param name="geneCatalog">
    /// Outputs the read-only list of loaded <see cref="GeneDef"/> items
    /// indexed by <see cref="GenepackCatalogEntry.CatalogOrder"/>.
    /// </param>
    /// <returns>Catalog entries ready for UI state management.</returns>
    public static List<GenepackCatalogEntry> BuildCatalogEntries(
      out IReadOnlyList<GeneDef> geneCatalog) {
      List<GeneDef> allGenes = DefDatabase<GeneDef>.AllDefsListForReading;
      geneCatalog = allGenes;
      var entries = new List<GenepackCatalogEntry>(allGenes.Count);
      for (int i = 0; i < allGenes.Count; i++) {
        GeneDef def = allGenes[i];
        string label = !string.IsNullOrEmpty(def.label)
          ? def.LabelCap.ToString()
          : def.defName;
        entries.Add(new GenepackCatalogEntry(
          i,
          def.defName,
          label,
          def.biostatCpx,
          def.biostatMet));
      }
      return entries;
    }

    /// <summary>
    /// Instantiates genepacks for each selected entry, stores them inside
    /// <paramref name="container"/>, and scatters any excess around
    /// <paramref name="building"/>.
    /// </summary>
    /// <param name="selectedEntries">Selected gene catalog entries.</param>
    /// <param name="geneCatalog">
    /// Loaded <see cref="GeneDef"/> catalog indexed by
    /// <see cref="GenepackCatalogEntry.CatalogOrder"/>.
    /// </param>
    /// <param name="building">Target building owning the container.</param>
    /// <param name="container">Container storage adapter.</param>
    /// <returns>Summary of stored and scattered counts.</returns>
    public static SpawnResult SpawnGenepacks(
      IReadOnlyList<GenepackCatalogEntry> selectedEntries,
      IReadOnlyList<GeneDef> geneCatalog,
      Building building,
      IGenepackContainer container) {
      if (selectedEntries == null) {
        throw new ArgumentNullException(nameof(selectedEntries));
      }
      if (geneCatalog == null) {
        throw new ArgumentNullException(nameof(geneCatalog));
      }
      if (building == null) {
        throw new ArgumentNullException(nameof(building));
      }
      if (container == null) {
        throw new ArgumentNullException(nameof(container));
      }

      if (!container.IsValid || building.Destroyed || !building.Spawned) {
        return new SpawnResult(0, 0);
      }

      Map? map = building.Map;
      if (map == null) {
        return new SpawnResult(0, 0);
      }

      var spawnedPacks = new List<Genepack>(selectedEntries.Count);
      for (int i = 0; i < selectedEntries.Count; i++) {
        int order = selectedEntries[i].CatalogOrder;
        if (order < 0 || order >= geneCatalog.Count) {
          continue;
        }

        GeneDef geneDef = geneCatalog[order];
        if (ThingMaker.MakeThing(ThingDefOf.Genepack) is Genepack pack) {
          pack.Initialize(new List<GeneDef> { geneDef });
          spawnedPacks.Add(pack);
        }
      }

      return GenepackSpawnCoordinator.Execute(
        spawnedPacks,
        container.TryStore,
        pack => ScatterNearBuilding(pack, building.Position, map));
    }

    private static void ScatterNearBuilding(
      Genepack pack,
      IntVec3 origin,
      Map map) {
      if (!GenPlace.TryPlaceThing(
        pack,
        origin,
        map,
        ThingPlaceMode.Near)) {
        if (!pack.Destroyed) {
          pack.Destroy(DestroyMode.Vanish);
        }
      }
    }
  }
}
