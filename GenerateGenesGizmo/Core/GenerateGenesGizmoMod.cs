using HarmonyLib;
using Verse;

namespace GenerateGenesGizmo.Core {
  /// <summary>
  /// RimWorld mod entry point that applies Harmony patches for
  /// GenerateGenesGizmo at startup.
  /// </summary>
  public sealed class GenerateGenesGizmoMod : Mod {
    private const string HarmonyId = "HiroakiYamamoto.GenerateGenesGizmo";

    /// <summary>
    /// Initializes the mod and registers all Harmony patches in this
    /// assembly.
    /// </summary>
    /// <param name="content">RimWorld mod content pack.</param>
    public GenerateGenesGizmoMod(ModContentPack content) : base(content) {
      var harmony = new Harmony(HarmonyId);
      harmony.PatchAll(typeof(GenerateGenesGizmoMod).Assembly);
    }
  }
}
