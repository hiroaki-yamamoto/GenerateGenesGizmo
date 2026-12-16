using GenerateGenesGizmo.Logic;
using GenerateGenesGizmo.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace GenerateGenesGizmo.UI {
  /// <summary>
  /// Modal window allowing the player to search, sort, and select genepacks to
  /// spawn into a genepack container building.
  /// </summary>
  public sealed class Dialog_GenerateGenes : Window {
    private const float RowHeight = 32f;
    private const float HeaderHeight = 30f;
    private const float CheckboxSize = 24f;
    private const float ScrollbarWidth = 16f;
    private const float FooterHeight = 38f;
    private const float FooterButtonWidth = 140f;
    private const float FooterButtonGap = 12f;
    private const float SearchRowHeight = 30f;
    private const float TitleRowHeight = 30f;
    private const float SectionGap = 8f;
    private const float SortIconSize = 14f;
    private const int TooltipSeed = 0x47474700;

    private static readonly Color HeaderBackgroundColor =
      new Color(0.18f, 0.18f, 0.18f, 0.85f);

    private readonly Building _building;
    private readonly IGenepackContainer _container;
    private readonly IReadOnlyList<GeneDef> _geneCatalog;
    private readonly GenepackListState _listState;
    private readonly QuickSearchWidget _searchWidget = new QuickSearchWidget();
    private readonly DragSelectionController _dragController =
      new DragSelectionController();

    private Vector2 _scrollPosition;

    /// <summary>
    /// Initializes a new <see cref="Dialog_GenerateGenes"/> linked to
    /// <paramref name="building"/> and <paramref name="container"/>.
    /// </summary>
    /// <param name="building">Target genepack container building.</param>
    /// <param name="container">Container adapter for storage queries.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="building"/> or
    /// <paramref name="container"/> is <c>null</c>.
    /// </exception>
    public Dialog_GenerateGenes(
      Building building,
      IGenepackContainer container) {
      ArgumentNullException.ThrowIfNull(building);
      ArgumentNullException.ThrowIfNull(container);

      _building = building;
      _container = container;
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
    public override void PostClose() {
      _dragController.End(_listState);
      base.PostClose();
    }

    /// <inheritdoc />
    public override void DoWindowContents(Rect inRect) {
      if (!_container.IsValid) {
        _dragController.End(_listState);
        Close();
        return;
      }

      int dragControlId = GUIUtility.GetControlID(FocusType.Passive);
      _dragController.HandlePreLayout(_listState, Event.current);

      int remainingCapacity = _container.RemainingCapacity;
      IReadOnlyList<GenepackCatalogEntry> visibleRows =
        _listState.GetVisibleEntries();
      _searchWidget.noResultsMatched = visibleRows.Count == 0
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
      DrawTable(tableRect, visibleRows, remainingCapacity, dragControlId);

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

    private void DrawTable(
      Rect rect,
      IReadOnlyList<GenepackCatalogEntry> visibleRows,
      int remainingCapacity,
      int dragControlId) {
      Widgets.DrawMenuSection(rect);

      Rect headerRect = new Rect(
        rect.x + 1f,
        rect.y + 1f,
        rect.width - 2f,
        HeaderHeight);
      Rect listOutRect = new Rect(
        rect.x + 1f,
        headerRect.yMax + 1f,
        rect.width - 2f,
        Mathf.Max(0f, rect.yMax - headerRect.yMax - 2f));

      float totalContentHeight = visibleRows.Count * RowHeight;
      bool hasScrollbar = totalContentHeight > listOutRect.height;
      float viewWidth = hasScrollbar
        ? Math.Max(0f, listOutRect.width - ScrollbarWidth)
        : listOutRect.width;

      TableColumnLayout headerColumns = TableColumnLayout.Compute(
        headerRect.x,
        viewWidth);
      DrawHeaderRow(headerRect, headerColumns, remainingCapacity);

      Widgets.DrawLineHorizontal(
        rect.x + 1f,
        headerRect.yMax,
        rect.width - 2f,
        Widgets.SeparatorLineColor);

      Rect viewRect = new Rect(0f, 0f, viewWidth, totalContentHeight);

      _dragController.HandleListEvents(
        _listState,
        listOutRect,
        viewWidth,
        totalContentHeight,
        RowHeight,
        visibleRows.Count,
        remainingCapacity,
        dragControlId,
        ref _scrollPosition,
        PlaySelectionSound);

      bool mouseInViewport = Mouse.IsOver(listOutRect);
      TableColumnLayout rowColumns = TableColumnLayout.Compute(0f, viewWidth);

      Widgets.BeginScrollView(listOutRect, ref _scrollPosition, viewRect);
      try {
        if (visibleRows.Count > 0) {
          float minVisibleY = _scrollPosition.y;
          float maxVisibleY = _scrollPosition.y + listOutRect.height;
          int firstVisible = Math.Max(
            0,
            (int)Math.Floor(minVisibleY / RowHeight));
          int lastVisible = Math.Min(
            visibleRows.Count - 1,
            (int)Math.Ceiling(maxVisibleY / RowHeight));

          for (int i = firstVisible; i <= lastVisible; i++) {
            float rowTop = i * RowHeight;
            Rect rowRect = new Rect(0f, rowTop, viewWidth, RowHeight);
            DrawRow(
              rowRect,
              rowColumns,
              visibleRows[i],
              i,
              remainingCapacity,
              mouseInViewport);
          }
        }
      } finally {
        Widgets.EndScrollView();
      }
    }

    private void DrawHeaderRow(
      Rect rect,
      TableColumnLayout columns,
      int remainingCapacity) {
      Widgets.DrawBoxSolid(rect, HeaderBackgroundColor);

      DrawSortableHeader(
        new Rect(columns.NameX, rect.y, columns.NameWidth, rect.height),
        "GGG_Column_Name".Translate(),
        SortColumn.Name,
        TextAnchor.MiddleLeft);

      DrawSortableHeader(
        new Rect(
          columns.ComplexityX,
          rect.y,
          columns.ComplexityWidth,
          rect.height),
        "GGG_Column_Complexity".Translate(),
        SortColumn.Complexity,
        TextAnchor.MiddleCenter);

      DrawSortableHeader(
        new Rect(
          columns.MetabolismX,
          rect.y,
          columns.MetabolismWidth,
          rect.height),
        "GGG_Column_MetabolicEfficiency".Translate(),
        SortColumn.MetabolicEfficiency,
        TextAnchor.MiddleCenter);

      Rect chkCell = new Rect(
        columns.CheckboxX,
        rect.y,
        columns.CheckboxWidth,
        rect.height);
      Rect chkRect = new Rect(
        chkCell.x + (chkCell.width - CheckboxSize) * 0.5f,
        chkCell.y + (chkCell.height - CheckboxSize) * 0.5f,
        CheckboxSize,
        CheckboxSize);

      Texture2D headerTex = GetHeaderCheckboxTexture();
      if (Widgets.ButtonImage(chkRect, headerTex)) {
        PlaySelectionSound(_listState.ToggleSelectAll(remainingCapacity));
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
      TableColumnLayout columns,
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

      GeneDef? geneDef = TryGetGeneDef(entry.CatalogOrder);
      float iconSize = RowHeight - 6f;
      if (geneDef != null) {
        Rect iconRect = new Rect(
          columns.NameX + 6f,
          rowRect.y + 3f,
          iconSize,
          iconSize);
        Widgets.DefIcon(iconRect, geneDef);
      }

      float textX = columns.NameX + iconSize + 12f;
      Rect nameRect = new Rect(
        textX,
        rowRect.y,
        Mathf.Max(0f, columns.NameX + columns.NameWidth - textX - 4f),
        rowRect.height);

      Text.Font = GameFont.Small;
      Text.Anchor = TextAnchor.MiddleLeft;
      Widgets.LabelEllipses(nameRect, entry.Label);

      Text.Anchor = TextAnchor.MiddleCenter;
      Widgets.Label(
        new Rect(
          columns.ComplexityX,
          rowRect.y,
          columns.ComplexityWidth,
          rowRect.height),
        entry.ComplexityText);
      Widgets.Label(
        new Rect(
          columns.MetabolismX,
          rowRect.y,
          columns.MetabolismWidth,
          rowRect.height),
        entry.MetabolicEfficiencyText);
      Text.Anchor = TextAnchor.UpperLeft;

      bool isSelected = _listState.IsSelected(entry.CatalogOrder);
      bool checkboxDisabled =
        !isSelected && !_listState.CanSelectMore(remainingCapacity);

      Rect chkCell = new Rect(
        columns.CheckboxX,
        rowRect.y,
        columns.CheckboxWidth,
        rowRect.height);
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

    private void DrawFooterButtons(Rect rect, int remainingCapacity) {
      Rect cancelRect = new Rect(
        rect.xMax - FooterButtonWidth,
        rect.y,
        FooterButtonWidth,
        rect.height);
      Rect generateRect = new Rect(
        cancelRect.x - FooterButtonGap - FooterButtonWidth,
        rect.y,
        FooterButtonWidth,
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

    private static void PlaySelectionSound(SelectionChange selectionChange) {
      switch (selectionChange) {
        case SelectionChange.Selected:
          SoundDefOf.Checkbox_TurnedOn?.PlayOneShotOnCamera();
          break;
        case SelectionChange.Deselected:
          SoundDefOf.Checkbox_TurnedOff?.PlayOneShotOnCamera();
          break;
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
