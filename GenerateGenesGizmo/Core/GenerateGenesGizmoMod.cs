using HarmonyLib;
using Verse;

namespace GenerateGenesGizmo.Core {
  /// <summary>
  /// RimWorld mod entry point that applies Harmony patches for
  /// GenerateGenesGizmo at startup.
  /// </summary>
  public sealed class GenerateGenesGizmoMod : Mod {
    private const string HarmonyId = "HiroakiYamamoto.GenerateGenesGizmo";
    private static int _patchesApplied;

    /// <summary>
    /// Initializes the mod and registers all Harmony patches in this
    /// assembly once in a thread-safe manner.
    /// </summary>
    /// <param name="content">RimWorld mod content pack.</param>
    public GenerateGenesGizmoMod(ModContentPack content) : base(content) {
      if (Interlocked.Exchange(ref _patchesApplied, 1) == 0) {
        var harmony = new Harmony(HarmonyId);
        harmony.PatchAll(typeof(GenerateGenesGizmoMod).Assembly);
      }
    }
  }
}
