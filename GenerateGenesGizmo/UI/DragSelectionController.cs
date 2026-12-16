using GenerateGenesGizmo.Logic;
using UnityEngine;

namespace GenerateGenesGizmo.UI {
  /// <summary>
  /// Manages Unity IMGUI mouse-capture, drag-selection range updates, and
  /// edge auto-scrolling for the scrollable genepack list.
  /// </summary>
  internal sealed class DragSelectionController {
    private const float MaxAutoScrollDeltaTime = 0.1f;

    private float _lastDragRepaintTime;
    private int _activeDragControlId;
    private bool _dragUsesHotControl;

    /// <summary>
    /// Processes window-wide termination events (mouse release or lost hot
    /// control) before table controls consume input.
    /// </summary>
    /// <param name="listState">Managed list selection state.</param>
    /// <param name="ev">Current Unity IMGUI event.</param>
    public void HandlePreLayout(GenepackListState listState, Event ev) {
      if (!listState.IsDragSelecting) {
        return;
      }

      if (ShouldEndDragSelection(ev)) {
        End(listState);
        if (ev.type == EventType.MouseUp) {
          ev.Use();
        }
      } else if (_dragUsesHotControl
        && GUIUtility.hotControl != _activeDragControlId) {
        End(listState);
      }
    }

    /// <summary>
    /// Handles mouse press, drag updates, and repaint auto-scrolling within
    /// the list viewport.
    /// </summary>
    /// <param name="listState">Managed list selection state.</param>
    /// <param name="listOutRect">Outer viewport rectangle of the list.</param>
    /// <param name="viewWidth">
    /// Interactive row content width excluding any vertical scrollbar.
    /// </param>
    /// <param name="totalContentHeight">
    /// Total height of all visible rows combined.
    /// </param>
    /// <param name="rowHeight">Height of a single list row.</param>
    /// <param name="visibleRowCount">Number of currently visible rows.</param>
    /// <param name="remainingCapacity">Remaining building slots.</param>
    /// <param name="dragControlId">
    /// Passive IMGUI control ID reserved for pointer capture.
    /// </param>
    /// <param name="scrollPosition">
    /// Scroll offset updated when edge auto-scrolling is active.
    /// </param>
    /// <param name="onSelectionChanged">
    /// Callback invoked with the resulting <see cref="SelectionChange"/>.
    /// </param>
    public void HandleListEvents(
      GenepackListState listState,
      Rect listOutRect,
      float viewWidth,
      float totalContentHeight,
      float rowHeight,
      int visibleRowCount,
      int remainingCapacity,
      int dragControlId,
      ref Vector2 scrollPosition,
      Action<SelectionChange> onSelectionChanged) {
      if (visibleRowCount == 0) {
        End(listState);
        return;
      }

      Event ev = Event.current;
      Rect listContentRect = new Rect(
        listOutRect.x,
        listOutRect.y,
        viewWidth,
        listOutRect.height);

      if (ev.type == EventType.MouseDown && ev.button == 0) {
        if (listContentRect.Contains(ev.mousePosition)
          && DragSelectionMath.TryGetRowIndexAtY(
            ev.mousePosition.y,
            listOutRect.y,
            listOutRect.height,
            scrollPosition.y,
            rowHeight,
            visibleRowCount,
            out int rowIndex)) {
          listState.BeginDragSelection(
            rowIndex,
            remainingCapacity,
            out SelectionChange selectionChange);
          onSelectionChanged(selectionChange);
          _lastDragRepaintTime = Time.realtimeSinceStartup;
          GUIUtility.hotControl = dragControlId;
          _activeDragControlId = dragControlId;
          _dragUsesHotControl = dragControlId != 0
            && GUIUtility.hotControl == dragControlId;
          ev.Use();
          return;
        }

        End(listState);
        return;
      }

      if (!listState.IsDragSelecting) {
        return;
      }

      if (ShouldEndDragSelection(ev)) {
        End(listState);
        if (ev.type == EventType.MouseUp) {
          ev.Use();
        }
        return;
      }

      if (ev.type == EventType.Repaint) {
        float maxScrollY = Mathf.Max(
          0f,
          totalContentHeight - listOutRect.height);
        float now = Time.realtimeSinceStartup;
        float dt = _lastDragRepaintTime > 0f
          ? Mathf.Clamp(now - _lastDragRepaintTime, 0f, MaxAutoScrollDeltaTime)
          : 0f;
        _lastDragRepaintTime = now;

        if (maxScrollY > 0f && dt > 0f) {
          scrollPosition.y = DragSelectionMath.ComputeAutoScrollY(
            ev.mousePosition.y,
            listOutRect.y,
            listOutRect.yMax,
            scrollPosition.y,
            maxScrollY,
            dt);
        }
      }

      if ((ev.type == EventType.MouseDrag && ev.button == 0)
        || ev.type == EventType.Repaint) {
        int rowIndex = DragSelectionMath.ClampRowIndexForDrag(
          ev.mousePosition.y,
          listOutRect.y,
          listOutRect.height,
          scrollPosition.y,
          rowHeight,
          visibleRowCount);
        if (rowIndex >= 0) {
          onSelectionChanged(
            listState.UpdateDragSelection(rowIndex, remainingCapacity));
        }

        if (ev.type == EventType.MouseDrag && ev.button == 0) {
          ev.Use();
        }
      }
    }

    /// <summary>
    /// Ends any active drag selection session and releases hot control.
    /// </summary>
    /// <param name="listState">Managed list selection state.</param>
    public void End(GenepackListState listState) {
      if (_dragUsesHotControl
        && GUIUtility.hotControl == _activeDragControlId) {
        GUIUtility.hotControl = 0;
      }

      _activeDragControlId = 0;
      _dragUsesHotControl = false;
      _lastDragRepaintTime = 0f;
      listState.EndDragSelection();
    }

    private static bool ShouldEndDragSelection(Event ev) {
      return (ev.rawType == EventType.MouseUp
          || ev.type == EventType.MouseUp)
        && ev.button == 0;
    }
  }
}
