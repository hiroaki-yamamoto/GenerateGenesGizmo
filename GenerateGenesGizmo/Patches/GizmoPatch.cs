using GenerateGenesGizmo.Core;
using GenerateGenesGizmo.Logic;
using GenerateGenesGizmo.Services;
using GenerateGenesGizmo.UI;
using HarmonyLib;
using RimWorld;
using Verse;

namespace GenerateGenesGizmo.Patches {
  /// <summary>
  /// Harmony patch appending Create and Clear genepack Gizmos to any building
  /// possessing a <see cref="CompGenepackContainer"/> component.
  /// </summary>
  [HarmonyPatch(
    typeof(CompGenepackContainer),
    nameof(CompGenepackContainer.CompGetGizmosExtra))]
  public static class GizmoPatch {
    /// <summary>
    /// Appends the Create genepacks and Clear Gene Packs Gizmos when the
    /// container belongs to a spawned <see cref="Building"/>.
    /// </summary>
    /// <param name="__instance">Patched container component.</param>
    /// <param name="__result">Original Gizmo enumerable.</param>
    [HarmonyPostfix]
    public static void CompGetGizmosExtra_Postfix(
      CompGenepackContainer __instance,
      ref IEnumerable<Gizmo> __result) {
      if (__instance?.parent is not Building building || !building.Spawned) {
        return;
      }

      __result = AppendGizmos(__result, building, __instance);
    }

    private static IEnumerable<Gizmo> AppendGizmos(
      IEnumerable<Gizmo> original,
      Building building,
      CompGenepackContainer container) {
      if (original != null) {
        foreach (Gizmo gizmo in original) {
          yield return gizmo;
        }
      }

      yield return CreateGenerateGizmo(building, container);
      yield return CreateClearGizmo(building, container);
    }

    private static Gizmo CreateGenerateGizmo(
      Building building,
      CompGenepackContainer container) {
      return new Command_Action {
        defaultLabel = "GGG_CreateGenepacks_Label".Translate(),
        defaultDesc = "GGG_CreateGenepacks_Desc".Translate(),
        icon = GenerateGenesGizmoTextures.CreateGenepacksIcon,
        action = () => {
          IGenepackContainer adapter =
            new CompGenepackContainerAdapter(building, container);
          if (!adapter.IsValid) {
            return;
          }

          Find.WindowStack.Add(new Dialog_GenerateGenes(building, adapter));
        },
      };
    }

    private static Gizmo CreateClearGizmo(
      Building building,
      CompGenepackContainer container) {
      return new Command_ClearGenepacks {
        defaultLabel = "GGG_ClearGenepacks_Label".Translate(),
        defaultDesc = "GGG_ClearGenepacks_Desc".Translate(),
        icon = GenerateGenesGizmoTextures.GenepackIcon,
        action = () => {
          IGenepackContainer adapter =
            new CompGenepackContainerAdapter(building, container);
          if (!adapter.IsValid) {
            return;
          }

          Find.WindowStack.Add(CreateClearConfirmationDialog(adapter));
        },
      };
    }

    private static Dialog_MessageBox CreateClearConfirmationDialog(
      IGenepackContainer adapter) {
      return new Dialog_MessageBox(
        "GGG_ClearGenepacks_Confirm".Translate(),
        buttonAText: "GGG_Button_OK".Translate(),
        buttonAAction: () => {
          if (adapter.IsValid) {
            adapter.ClearAll();
          }
        },
        buttonBText: "GGG_Button_Cancel".Translate(),
        buttonADestructive: true);
    }
  }
}
