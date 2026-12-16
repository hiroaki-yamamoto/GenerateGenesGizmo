using GenerateGenesGizmo.Logic;
using GenerateGenesGizmo.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace GenerateGenesGizmo.UI {
  /// <summary>
  /// Modal window allowing the player to search, sort, and select genepacks to
  /// spawn into a genepack container building.
  /// </summary>
  public sealed class Dialog_GenerateGenes : Window {
    private const float RowHeight = 32f;
    private const float HeaderHeight = 30f;
    private const float CheckboxSize = 24f;
    private const float CheckboxColumnWidth = 44f;
    private const float ComplexityColumnWidth = 105f;
    private const float MetabolismColumnWidth = 155f;
    private const float FooterHeight = 38f;
    private const float SearchRowHeight = 30f;
    private const float TitleRowHeight = 30f;
    private const float SectionGap = 8f;
    private const float SortIconSize = 14f;
    private const int TooltipSeed = 0x47474700;

    private readonly Building _building;
    private readonly IGenepackContainer _container;
    private readonly IReadOnlyList<GeneDef> _geneCatalog;
    private readonly GenepackListState _listState;
    private readonly QuickSearchWidget _searchWidget = new QuickSearchWidget();
    private readonly List<GenepackCatalogEntry> _visibleRows =
      new List<GenepackCatalogEntry>();

    private Vector2 _scrollPosition;
    private float _lastDragRepaintTime;

    /// <summary>
    /// Initializes a new <see cref="Dialog_GenerateGenes"/> linked to
    /// <paramref name="building"/> and <paramref name="container"/>.
    /// </summary>
    /// <param name="building">Target genepack container building.</param>
    /// <param name="container">Container adapter for storage queries.</param>
    public Dialog_GenerateGenes(
      Building building,
      IGenepackContainer container) {
      _building = building
        ?? throw new ArgumentNullException(nameof(building));
      _container = container
        ?? throw new ArgumentNullException(nameof(container));
      _listState = new GenepackListState(
        GenepackSpawnerService.BuildCatalogEntries(out _geneCatalog));

      doCloseX = true;
      forcePause = true;
      absorbInputAroundWindow = true;
      closeOnClickedOutside = false;
    }

    /// <inheritdoc />
    public override Vector2 InitialSize => new Vector2(740f, 640f);

    /// <inheritdoc />
    public override void DoWindowContents(Rect inRect) {
      if (!_container.IsValid) {
        EndDragSelection();
        Close();
        return;
      }

      Event ev = Event.current;
      if (_listState.IsDragSelecting
        && ev.rawType == EventType.MouseUp
        && ev.button == 0) {
        EndDragSelection();
      }

      int remainingCapacity = _container.RemainingCapacity;
      _listState.CopyVisibleEntriesTo(_visibleRows);
      _searchWidget.noResultsMatched = _visibleRows.Count == 0
        && !string.IsNullOrEmpty(_listState.SearchQuery);

      float curY = inRect.y;

      DrawTitleRow(
        new Rect(inRect.x, curY, inRect.width, TitleRowHeight),
        remainingCapacity);
      curY += TitleRowHeight + SectionGap;

      DrawSearchRow(
        new Rect(inRect.x, curY, inRect.width, SearchRowHeight));
      curY += SearchRowHeight + SectionGap;

      float tableHeight = inRect.yMax - curY - FooterHeight - SectionGap;
      Rect tableRect = new Rect(
        inRect.x,
        curY,
        inRect.width,
        Mathf.Max(60f, tableHeight));
      DrawTable(tableRect, remainingCapacity);

      Rect footerRect = new Rect(
        inRect.x,
        inRect.yMax - FooterHeight,
        inRect.width,
        FooterHeight);
      DrawFooterButtons(footerRect, remainingCapacity);
    }

    private void DrawTitleRow(Rect rect, int remainingCapacity) {
      Text.Font = GameFont.Medium;
      Text.Anchor = TextAnchor.MiddleLeft;
      Widgets.Label(rect, "GGG_CreateGenepacks_Label".Translate());

      Text.Font = GameFont.Small;
      Text.Anchor = TextAnchor.MiddleRight;
      GUI.color = _listState.ExceedsRemainingCapacity(remainingCapacity)
        ? ColorLibrary.RedReadable
        : ColoredText.SubtleGrayColor;
      string status = "GGG_Status_SelectedCapacity".Translate(
        _listState.SelectedCount,
        remainingCapacity);
      Widgets.Label(rect, status);

      GUI.color = Color.white;
      Text.Anchor = TextAnchor.UpperLeft;
    }

    private void DrawSearchRow(Rect rect) {
      _searchWidget.OnGUI(
        rect,
        () => _listState.SearchQuery = _searchWidget.filter.Text,
        () => _listState.SearchQuery = string.Empty);

      if (Mouse.IsOver(rect)) {
        TooltipHandler.TipRegion(rect, "GGG_Search_Tooltip".Translate());
      }
    }

    private void DrawTable(Rect rect, int remainingCapacity) {
      Widgets.DrawMenuSection(rect);

      Rect headerRect = new Rect(
        rect.x + 1f,
        rect.y + 1f,
        rect.width - 2f,
        HeaderHeight);
      DrawHeaderRow(headerRect, remainingCapacity);

      Widgets.DrawLineHorizontal(
        rect.x + 1f,
        headerRect.yMax,
        rect.width - 2f,
        Widgets.SeparatorLineColor);

      Rect listOutRect = new Rect(
        rect.x + 1f,
        headerRect.yMax + 1f,
        rect.width - 2f,
        Mathf.Max(0f, rect.yMax - headerRect.yMax - 2f));

      float totalContentHeight = _visibleRows.Count * RowHeight;
      float viewWidth = totalContentHeight > listOutRect.height
        ? listOutRect.width - 16f
        : listOutRect.width;
      Rect viewRect = new Rect(0f, 0f, viewWidth, totalContentHeight);

      HandleListDragSelection(
        listOutRect,
        viewWidth,
        totalContentHeight,
        remainingCapacity);

      bool mouseInViewport = Mouse.IsOver(listOutRect);

      Widgets.BeginScrollView(listOutRect, ref _scrollPosition, viewRect);
      try {
        float minVisibleY = _scrollPosition.y;
        float maxVisibleY = _scrollPosition.y + listOutRect.height;

        for (int i = 0; i < _visibleRows.Count; i++) {
          float rowTop = i * RowHeight;
          if (rowTop + RowHeight < minVisibleY) {
            continue;
          }
          if (rowTop > maxVisibleY) {
            break;
          }

          Rect rowRect = new Rect(0f, rowTop, viewWidth, RowHeight);
          DrawRow(
            rowRect,
            _visibleRows[i],
            i,
            remainingCapacity,
            mouseInViewport);
        }
      } finally {
        Widgets.EndScrollView();
      }
    }

    private void DrawHeaderRow(Rect rect, int remainingCapacity) {
      Widgets.DrawBoxSolid(rect, new Color(0.18f, 0.18f, 0.18f, 0.85f));

      float scrollbarReserve = _visibleRows.Count * RowHeight > 300f
        ? 16f
        : 0f;
      float contentWidth = Math.Max(0f, rect.width - scrollbarReserve);
      ComputeColumnBounds(
        rect.x,
        contentWidth,
        out float nameX,
        out float nameW,
        out float cpxX,
        out float cpxW,
        out float metX,
        out float metW,
        out float chkX,
        out float chkW);

      DrawSortableHeader(
        new Rect(nameX, rect.y, nameW, rect.height),
        "GGG_Column_Name".Translate(),
        SortColumn.Name,
        TextAnchor.MiddleLeft);

      DrawSortableHeader(
        new Rect(cpxX, rect.y, cpxW, rect.height),
        "GGG_Column_Complexity".Translate(),
        SortColumn.Complexity,
        TextAnchor.MiddleCenter);

      DrawSortableHeader(
        new Rect(metX, rect.y, metW, rect.height),
        "GGG_Column_MetabolicEfficiency".Translate(),
        SortColumn.MetabolicEfficiency,
        TextAnchor.MiddleCenter);

      Rect chkCell = new Rect(chkX, rect.y, chkW, rect.height);
      Rect chkRect = new Rect(
        chkCell.x + (chkCell.width - CheckboxSize) * 0.5f,
        chkCell.y + (chkCell.height - CheckboxSize) * 0.5f,
        CheckboxSize,
        CheckboxSize);

      Texture2D headerTex = GetHeaderCheckboxTexture();
      if (Widgets.ButtonImage(chkRect, headerTex)) {
        _listState.ToggleSelectAll(remainingCapacity);
      }

      if (Mouse.IsOver(chkCell)) {
        TooltipHandler.TipRegion(
          chkCell,
          "GGG_Header_SelectAll_Tooltip".Translate());
      }
    }

    private void DrawSortableHeader(
      Rect rect,
      string label,
      SortColumn column,
      TextAnchor anchor) {
      Widgets.DrawHighlightIfMouseover(rect);

      bool isActive = _listState.SortColumn == column
        && _listState.SortDirection != SortDirection.None;
      float labelRightPad = isActive ? SortIconSize + 6f : 6f;

      Rect labelRect = new Rect(
        rect.x + 6f,
        rect.y,
        Mathf.Max(0f, rect.width - 6f - labelRightPad),
        rect.height);

      Text.Font = GameFont.Small;
      Text.Anchor = anchor;
      Widgets.Label(labelRect, label);
      Text.Anchor = TextAnchor.UpperLeft;

      if (isActive) {
        Texture2D arrowTex =
          _listState.SortDirection == SortDirection.Ascending
            ? TexButton.ReorderUp
            : TexButton.ReorderDown;
        Rect iconRect = new Rect(
          rect.xMax - SortIconSize - 4f,
          rect.y + (rect.height - SortIconSize) * 0.5f,
          SortIconSize,
          SortIconSize);
        Widgets.DrawTextureFitted(iconRect, arrowTex, 1f);
      }

      if (Widgets.ButtonInvisible(rect)) {
        _listState.CycleSort(column);
      }
    }

    private void DrawRow(
      Rect rowRect,
      GenepackCatalogEntry entry,
      int visibleIndex,
      int remainingCapacity,
      bool mouseInViewport) {
      if (visibleIndex % 2 == 1) {
        Widgets.DrawAltRect(rowRect);
      }

      if (mouseInViewport) {
        Widgets.DrawHighlightIfMouseover(rowRect);
      }

      ComputeColumnBounds(
        rowRect.x,
        rowRect.width,
        out float nameX,
        out float nameW,
        out float cpxX,
        out float cpxW,
        out float metX,
        out float metW,
        out float chkX,
        out float chkW);

      GeneDef? geneDef = TryGetGeneDef(entry.CatalogOrder);
      float iconSize = RowHeight - 6f;
      if (geneDef != null) {
        Rect iconRect = new Rect(
          nameX + 6f,
          rowRect.y + 3f,
          iconSize,
          iconSize);
        Widgets.DefIcon(iconRect, geneDef);
      }

      float textX = nameX + iconSize + 12f;
      Rect nameRect = new Rect(
        textX,
        rowRect.y,
        Mathf.Max(0f, nameX + nameW - textX - 4f),
        rowRect.height);

      Text.Font = GameFont.Small;
      Text.Anchor = TextAnchor.MiddleLeft;
      Widgets.LabelEllipses(nameRect, entry.Label);

      Text.Anchor = TextAnchor.MiddleCenter;
      Widgets.Label(
        new Rect(cpxX, rowRect.y, cpxW, rowRect.height),
        entry.Complexity.ToString());
      Widgets.Label(
        new Rect(metX, rowRect.y, metW, rowRect.height),
        FormatMetabolicEfficiency(entry.MetabolicEfficiency));
      Text.Anchor = TextAnchor.UpperLeft;

      bool isSelected = _listState.IsSelected(entry.CatalogOrder);
      bool checkboxDisabled =
        !isSelected && !_listState.CanSelectMore(remainingCapacity);

      Rect chkCell = new Rect(chkX, rowRect.y, chkW, rowRect.height);
      float chkTopLeftX = chkCell.x + (chkCell.width - CheckboxSize) * 0.5f;
      float chkTopLeftY = chkCell.y + (chkCell.height - CheckboxSize) * 0.5f;

      Widgets.CheckboxDraw(
        chkTopLeftX,
        chkTopLeftY,
        isSelected,
        checkboxDisabled,
        CheckboxSize);

      if (!_listState.IsDragSelecting
        && mouseInViewport
        && Mouse.IsOver(rowRect)
        && geneDef != null) {
        TooltipHandler.TipRegion(
          rowRect,
          () => BuildGeneTooltip(geneDef),
          TooltipSeed ^ entry.CatalogOrder);
      }
    }

    private void HandleListDragSelection(
      Rect listOutRect,
      float viewWidth,
      float totalContentHeight,
      int remainingCapacity) {
      if (_visibleRows.Count == 0) {
        EndDragSelection();
        return;
      }

      Event ev = Event.current;
      Rect listContentRect = new Rect(
        listOutRect.x,
        listOutRect.y,
        viewWidth,
        listOutRect.height);

      if (ev.type == EventType.MouseDown && ev.button == 0) {
        if (listContentRect.Contains(ev.mousePosition)) {
          float contentY =
            (ev.mousePosition.y - listOutRect.y) + _scrollPosition.y;
          int rowIndex = Mathf.FloorToInt(contentY / RowHeight);
          if (rowIndex >= 0 && rowIndex < _visibleRows.Count) {
            _listState.BeginDragSelection(rowIndex, remainingCapacity);
            _lastDragRepaintTime = Time.realtimeSinceStartup;
            ev.Use();
          }
          return;
        }

        EndDragSelection();
        return;
      }

      if (!_listState.IsDragSelecting) {
        return;
      }

      if ((ev.rawType == EventType.MouseUp && ev.button == 0)
        || (ev.type == EventType.Repaint && !Input.GetMouseButton(0))) {
        EndDragSelection();
        return;
      }

      if (ev.type == EventType.Repaint) {
        float maxScrollY = Mathf.Max(
          0f,
          totalContentHeight - listOutRect.height);
        float now = Time.realtimeSinceStartup;
        float dt = _lastDragRepaintTime > 0f
          ? Mathf.Clamp(now - _lastDragRepaintTime, 0f, 0.1f)
          : 0f;
        _lastDragRepaintTime = now;

        if (maxScrollY > 0f && dt > 0f) {
          UpdateDragAutoScroll(
            ev.mousePosition.y,
            listOutRect,
            maxScrollY,
            dt);
        }
      }

      if (ev.type == EventType.MouseDrag
        || ev.type == EventType.Repaint
        || ev.type == EventType.MouseMove) {
        float clampedY = Mathf.Clamp(
          ev.mousePosition.y,
          listOutRect.y,
          Mathf.Max(listOutRect.y, listOutRect.yMax - 0.01f));
        float contentY = (clampedY - listOutRect.y) + _scrollPosition.y;
        int rowIndex = Mathf.Clamp(
          Mathf.FloorToInt(contentY / RowHeight),
          0,
          _visibleRows.Count - 1);
        _listState.UpdateDragSelection(rowIndex, remainingCapacity);

        if (ev.type == EventType.MouseDrag && ev.button == 0) {
          ev.Use();
        }
      }
    }

    private void UpdateDragAutoScroll(
      float mouseY,
      Rect listOutRect,
      float maxScrollY,
      float dt) {
      float direction = 0f;
      float overflow = 0f;
      if (mouseY < listOutRect.y) {
        direction = -1f;
        overflow = listOutRect.y - mouseY;
      } else if (mouseY > listOutRect.yMax) {
        direction = 1f;
        overflow = mouseY - listOutRect.yMax;
      } else {
        return;
      }

      float speed = Mathf.Lerp(120f, 540f, Mathf.Clamp01(overflow / 80f));
      _scrollPosition.y = Mathf.Clamp(
        _scrollPosition.y + direction * speed * dt,
        0f,
        maxScrollY);
    }

    private void EndDragSelection() {
      _lastDragRepaintTime = 0f;
      _listState.EndDragSelection();
    }

    private void DrawFooterButtons(Rect rect, int remainingCapacity) {
      float buttonWidth = 140f;
      float gap = 12f;

      Rect cancelRect = new Rect(
        rect.xMax - buttonWidth,
        rect.y,
        buttonWidth,
        rect.height);
      Rect generateRect = new Rect(
        cancelRect.x - gap - buttonWidth,
        rect.y,
        buttonWidth,
        rect.height);

      bool canGenerate = _listState.CanGenerate(remainingCapacity);
      if (Widgets.ButtonText(
        generateRect,
        "GGG_Button_Generate".Translate(),
        active: canGenerate)) {
        if (!_container.IsValid) {
          Close();
          return;
        }

        List<GenepackCatalogEntry> selected = _listState.GetSelectedEntries();
        GenepackSpawnerService.SpawnGenepacks(
          selected,
          _geneCatalog,
          _building,
          _container);
        Close();
      }

      if (Widgets.ButtonText(
        cancelRect,
        "GGG_Button_Cancel".Translate())) {
        Close();
      }
    }

    private Texture2D GetHeaderCheckboxTexture() {
      switch (_listState.GetHeaderSelectionState()) {
        case SelectionHeaderState.Checked:
          return Widgets.CheckboxOnTex;
        case SelectionHeaderState.Partial:
          return Widgets.CheckboxPartialTex;
        default:
          return Widgets.CheckboxOffTex;
      }
    }

    private static void ComputeColumnBounds(
      float startX,
      float totalWidth,
      out float nameX,
      out float nameW,
      out float cpxX,
      out float cpxW,
      out float metX,
      out float metW,
      out float chkX,
      out float chkW) {
      chkW = CheckboxColumnWidth;
      metW = MetabolismColumnWidth;
      cpxW = ComplexityColumnWidth;
      float fixedSum = chkW + metW + cpxW;
      nameW = Mathf.Max(120f, totalWidth - fixedSum);

      nameX = startX;
      cpxX = nameX + nameW;
      metX = cpxX + cpxW;
      chkX = metX + metW;
    }

    private static string FormatMetabolicEfficiency(int value) {
      return value > 0 ? $"+{value}" : value.ToString();
    }

    private GeneDef? TryGetGeneDef(int catalogOrder) {
      if (catalogOrder < 0 || catalogOrder >= _geneCatalog.Count) {
        return null;
      }
      return _geneCatalog[catalogOrder];
    }

    private static string BuildGeneTooltip(GeneDef geneDef) {
      string title = geneDef.LabelCap.Colorize(
        ColoredText.TipSectionTitleColor);
      string desc = geneDef.DescriptionFull ?? string.Empty;
      return $"{title}\n\n{desc}";
    }
  }
}
