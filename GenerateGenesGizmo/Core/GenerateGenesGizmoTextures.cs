using RimWorld;
using UnityEngine;
using Verse;

namespace GenerateGenesGizmo.Core {
  /// <summary>
  /// Preloaded UI textures used by GenerateGenesGizmo Gizmos.
  /// </summary>
  [StaticConstructorOnStartup]
  public static class GenerateGenesGizmoTextures {
    /// <summary>Custom Gizmo icon for creating genepacks.</summary>
    public static readonly Texture2D CreateGenepacksIcon =
      ContentFinder<Texture2D>.Get(
        "GenerateGenesGizmo/GenerateGenes",
        reportFailure: true);

    /// <summary>Vanilla Cancel icon rendered as an overlay.</summary>
    public static readonly Texture2D CancelOverlayIcon =
      ContentFinder<Texture2D>.Get(
        "UI/Designators/Cancel",
        reportFailure: true);

    /// <summary>Gets the vanilla genepack UI icon texture.</summary>
    public static Texture2D GenepackIcon =>
      ThingDefOf.Genepack?.uiIcon ?? BaseContent.BadTex;
  }
}
