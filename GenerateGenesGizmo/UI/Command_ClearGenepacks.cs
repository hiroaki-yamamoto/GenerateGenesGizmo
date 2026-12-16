using GenerateGenesGizmo.Core;
using UnityEngine;
using Verse;

namespace GenerateGenesGizmo.UI {
  /// <summary>
  /// Custom <see cref="Command_Action"/> Gizmo that renders the vanilla
  /// genepack icon with a scaled-down Cancel icon in the upper-right corner.
  /// </summary>
  public sealed class Command_ClearGenepacks : Command_Action {
    /// <summary>
    /// Draws the base genepack icon followed by the upper-right Cancel
    /// overlay icon.
    /// </summary>
    /// <param name="rect">Gizmo icon bounding rectangle.</param>
    /// <param name="buttonMat">Material used for the Gizmo button.</param>
    /// <param name="parms">Rendering parameters.</param>
    public override void DrawIcon(
      Rect rect,
      Material buttonMat,
      GizmoRenderParms parms) {
      base.DrawIcon(rect, buttonMat, parms);
      ClearIconRenderer.DrawCancelOverlay(
        rect,
        GenerateGenesGizmoTextures.CancelOverlayIcon,
        disabled,
        parms.lowLight);
    }
  }
}
