#nullable enable
using System;

namespace Lumera.Stats.Editor;

internal enum EStatGraphLanguage
{
    English,
    Korean,
    Japanese,
    SimplifiedChinese,
    TraditionalChinese
}

/// <summary>
/// Holds localized UI strings for the Stat Graph window without altering source data or stat IDs.
/// </summary>
internal sealed class StatGraphText
{
    internal static (EStatGraphLanguage Language, string Autonym)[] GetLanguages() =>
    [
        (EStatGraphLanguage.English, "English"),
        (EStatGraphLanguage.Korean, "한국어"),
        (EStatGraphLanguage.Japanese, "日本語"),
        (EStatGraphLanguage.SimplifiedChinese, "简体中文"),
        (EStatGraphLanguage.TraditionalChinese, "繁體中文")
    ];

#if UNITY_EDITOR
    internal static StatGraphText Current => StatGraphPreferences.instance.Text;
#else
    internal static StatGraphText Current { get; set; } = Create(EStatGraphLanguage.English);
#endif

    internal static StatGraphText Create(EStatGraphLanguage language) => language switch
    {
        EStatGraphLanguage.Korean => CreateKorean(),
        EStatGraphLanguage.Japanese => CreateJapanese(),
        EStatGraphLanguage.SimplifiedChinese => CreateSimplifiedChinese(),
        EStatGraphLanguage.TraditionalChinese => CreateTraditionalChinese(),
        _ => CreateEnglish()
    };

    public required string Autonym { get; init; }
    public required string WindowTitle { get; init; }
    public required string LanguageLabel { get; init; }

    // Analysis
    public required string Nodes { get; init; }
    public required string Analysis { get; init; }
    public required string Curve { get; init; }
    public required string Gain { get; init; }
    public required string Compare { get; init; }
    public required string Difference { get; init; }
    public required string InputRange { get; init; }
    public required string RangeHint { get; init; }
    public required string NoLinks { get; init; }
    public required string AnalysisHint { get; init; }

    // Toolbar
    public required string StatsButton { get; init; }
    public required string FormulaIdsTooltip { get; init; }
    public required string FoldCategoryTooltip { get; init; }
    public required string StatsTooltip { get; init; }
    public required string ViewButton { get; init; }
    public required string AddInSimulationButton { get; init; }
    public required string SwitchForAddNotice { get; init; }
    public required string OriginalButton { get; init; }
    public required string OriginalTooltip { get; init; }
    public required string SimulationButton { get; init; }
    public required string SimulationTooltip { get; init; }
    public required string ResetButton { get; init; }
    public required string OrderTooltip { get; init; }
    public required string SwitchToVerticalTooltip { get; init; }
    public required string SwitchToHorizontalTooltip { get; init; }
    public required string ArrangeButton { get; init; }
    public required string ZoomOutTooltip { get; init; }
    public required string ZoomResetTooltip { get; init; }
    public required string ZoomInTooltip { get; init; }
    public required string FitButton { get; init; }
    public required string FitTooltip { get; init; }
    public required string ReloadButton { get; init; }
    public required string ReloadTooltip { get; init; }

    // Simulation banner
    public required string NoticeTitle { get; init; }
    public required string NoticeBody { get; init; }

    // Sidebar
    public required string SourceTooltip { get; init; }
    public required string Groups { get; init; }
    public required string GroupsHint { get; init; }
    public required string Overview { get; init; }
    public required string OverviewTooltip { get; init; }
    public required string Uncategorized { get; init; }
    public required string TempPrefix { get; init; }
    public required string ShowDirectLinksTooltipFormat { get; init; }
    public required string NoMatchingStats { get; init; }
    public required string DetailsFormat { get; init; }
    public required string InputsButton { get; init; }
    public required string OutputsButton { get; init; }
    public required string ShowDirectLinksOnlyTooltip { get; init; }
    public required string DepthTooltipFormat { get; init; }

    // Status bar
    public required string LoadErrorFormat { get; init; }
    public required string ScopeExpandedFormat { get; init; }
    public required string ScopeIncomingFormat { get; init; }
    public required string ScopeOutgoingFormat { get; init; }
    public required string ScopeNoLinksFormat { get; init; }
    public required string ScopeDirectLinksFormat { get; init; }
    public required string StatusSimulationFormat { get; init; }
    public required string StatusReadOnlyFormat { get; init; }

    // Nodes & Wires
    public required string BadgeFocus { get; init; }
    public required string BadgeDirect { get; init; }
    public required string BadgeStepsFormat { get; init; }
    public required string BadgeTemp { get; init; }
    public required string Base { get; init; }
    public required string BaseValueFormat { get; init; }
    public required string Final { get; init; }
    public required string Inactive { get; init; }
    public required string Clamped { get; init; }
    public required string DiminishingCoefficient { get; init; }
    public required string MinShort { get; init; }
    public required string MaxShort { get; init; }
    public required string SimulationBaseTooltip { get; init; }
    public required string OutputPortTooltip { get; init; }
    public required string HiddenContributorTooltipFormat { get; init; }
    public required string RulePerFormat { get; init; }
    public required string WireEditDeleteTooltip { get; init; }
    public required string WireEditSimulationTooltip { get; init; }

    // Context menu
    public required string MenuEditLink { get; init; }
    public required string MenuDeleteLink { get; init; }
    public required string MenuDeleteTempStat { get; init; }
    public required string MenuRemoveFromCanvas { get; init; }
    public required string MenuHideInView { get; init; }
    public required string MenuNewTempStat { get; init; }
    public required string MenuAddNode { get; init; }

    // Dialogs
    public required string DeleteButton { get; init; }
    public required string CancelButton { get; init; }
    public required string OkButton { get; init; }
    public required string CloseButton { get; init; }
    public required string SwitchSourceTitle { get; init; }
    public required string SwitchSourceMessage { get; init; }
    public required string SwitchSourceConfirm { get; init; }
    public required string ReloadTitle { get; init; }
    public required string ReloadMessage { get; init; }
    public required string ResetTitle { get; init; }
    public required string ResetMessage { get; init; }
    public required string AddTempStatTitle { get; init; }
    public required string AddButton { get; init; }
    public required string FieldName { get; init; }
    public required string FieldId { get; init; }
    public required string FieldCategory { get; init; }
    public required string FieldBaseValue { get; init; }
    public required string DeleteTempStatTitle { get; init; }
    public required string DeleteTempStatMessageFormat { get; init; }
    public required string ApplyInSimulationButton { get; init; }
    public required string LinkInSimulationButton { get; init; }
    public required string OriginalRuleLabel { get; init; }
    public required string UseOriginalButton { get; init; }
    public required string UseOriginalTooltip { get; init; }
    public required string FieldPer { get; init; }
    public required string FieldAmount { get; init; }
    public required string FieldRate { get; init; }
    public required string FieldOperation { get; init; }
    public required string EvaluationOrderTitle { get; init; }

    // Operations
    public required string OpFlat { get; init; }
    public required string OpPercent { get; init; }
    public required string OpMultiply { get; init; }
    public required string OpDiminishing { get; init; }
    public required string OpOverride { get; init; }
    public required string OpMin { get; init; }
    public required string OpMax { get; init; }
    public required string HelpFlat { get; init; }
    public required string HelpPercent { get; init; }
    public required string HelpMultiply { get; init; }
    public required string HelpDiminishing { get; init; }
    public required string HelpOverride { get; init; }
    public required string HelpMin { get; init; }
    public required string HelpMax { get; init; }

    // Link calculation example
    public required string ExampleHeader { get; init; }
    public required string ExampleTargetBaseFormat { get; init; }
    public required string ExampleOnlyTooltipFormat { get; init; }
    public required string ExampleOverrideFormat { get; init; }
    public required string ExampleClampedSuffixFormat { get; init; }

    // Validation & errors
    public required string ErrorInvalidId { get; init; }
    public required string ErrorEmptyName { get; init; }
    public required string ErrorDuplicateIdFormat { get; init; }
    public required string ErrorPerPositive { get; init; }
    public required string ErrorDiminishingNegative { get; init; }
    public required string ErrorFactorOne { get; init; }
    public required string ErrorIntegerAmount { get; init; }
    public required string ErrorNonzeroAmount { get; init; }
    public required string ErrorCycleFormat { get; init; }
    public required string ErrorRegistryRequired { get; init; }

    internal StatTextLabels BreakdownLabels => new()
    {
        Base = Base,
        Clamped = Clamped,
        DiminishingCoefficient = DiminishingCoefficient,
        Min = MinShort,
        Max = MaxShort
    };

    internal StatTextLabels ShortLabels => new()
    {
        Base = Base,
        Clamped = Clamped,
        DiminishingCoefficient = "k",
        Min = MinShort,
        Max = MaxShort
    };

    internal string LanguageTooltip => $"{LanguageLabel} · {Autonym}";

    internal string OperationName(EStatOperation op) => op switch
    {
        EStatOperation.Flat => OpFlat,
        EStatOperation.Percent => OpPercent,
        EStatOperation.Multiply => OpMultiply,
        EStatOperation.Diminishing => OpDiminishing,
        EStatOperation.Override => OpOverride,
        EStatOperation.Min => OpMin,
        EStatOperation.Max => OpMax,
        _ => StatText.GetOperationName(op)
    };

    internal string AmountLabel(EStatOperation op) =>
        op == EStatOperation.Multiply ? $"{OpMultiply} (×)" : op == EStatOperation.Percent ? FieldRate : FieldAmount;

    internal string OperationHelp(EStatOperation op) => op switch
    {
        EStatOperation.Percent => HelpPercent,
        EStatOperation.Multiply => HelpMultiply,
        EStatOperation.Diminishing => HelpDiminishing,
        EStatOperation.Override => HelpOverride,
        EStatOperation.Min => HelpMin,
        EStatOperation.Max => HelpMax,
        _ => HelpFlat
    };

    internal string FormatRule(GraphRule rule) =>
        string.Format(RulePerFormat, StatText.FormatAmount(rule.Op, rule.Amount, ShortLabels), rule.Per);

    internal (string Steps, string Result) FormatExample<TValue>(StatCollection<TValue> sample)
        where TValue : struct, System.Numerics.INumber<TValue>
    {
        StatScalingRule<TValue> rule = sample.Registry.Scalings[0];
        TValue input = sample.Get(rule.Source);
        StatBreakdown<TValue> result = sample.GetBreakdown(rule.Target);
        string steps = rule.Per == TValue.One && typeof(TValue) == typeof(int) ? input.ToString()! : $"trunc({input} ÷ {rule.Per})";
        if (result.Contributions.Count == 0)
        {
            return ($"{steps}  →  {Inactive}", $"{string.Format(BaseValueFormat, result.BaseValue)}  →  {result.FinalValue}");
        }

        System.IFormattable amount = result.Contributions[0].Amount;
        string effect = StatText.FormatAmount(rule.Op, amount, ShortLabels);
        string unit = rule.Op is EStatOperation.Percent or EStatOperation.Multiply ? "%" : "";
        string stepsText = $"{steps} × {rule.Amount}{unit}  →  {effect}";
        string term = StatText.FormatAmount(EStatOperation.Flat, amount, ShortLabels);
        TValue value = result.BaseValue;
        string expression = rule.Op switch
        {
            EStatOperation.Percent => $"{value} × (1 {term}%)",
            EStatOperation.Multiply => $"{value} {effect}",
            EStatOperation.Diminishing => $"{value} × (1 − exp(−k))",
            EStatOperation.Override => string.Format(ExampleOverrideFormat, value, amount),
            EStatOperation.Min => $"max({value}, {amount})",
            EStatOperation.Max => $"min({value}, {amount})",
            _ => $"{value} {term}"
        };
        System.IFormattable unbounded = result.OverrideValue ?? result.AfterDiminishing;
        if (result.IsClamped && rule.Op is not (EStatOperation.Min or EStatOperation.Max))
        {
            expression += string.Format(ExampleClampedSuffixFormat, unbounded);
        }
        return (stepsText, $"{expression}  →  {result.FinalValue}");
    }

    internal string FormatCycleError(string rawMessage)
    {
        const string prefix = "Scaling rules form a cycle (";
        if (rawMessage.StartsWith(prefix, StringComparison.Ordinal) && rawMessage.EndsWith(").", StringComparison.Ordinal))
        {
            string path = rawMessage[prefix.Length..^2];
            return string.Format(ErrorCycleFormat, path);
        }

        return rawMessage;
    }

    private static StatGraphText CreateEnglish() => new()
    {
        Autonym = "English",
        Nodes = "Nodes",
        Analysis = "Analysis",
        Curve = "Growth Curve",
        Gain = "Marginal Gain",
        Compare = "Compare with original",
        Difference = "Difference",
        InputRange = "Base range",
        RangeHint = "Choose a base range of 1–{0} steps.",
        NoLinks = "No links for this stat. Select a connected node or add a link in Simulation.",
        AnalysisHint = "Drag to inspect base values. Both curves use the same other inputs.    G · Nodes",
        WindowTitle = "Stat Graph",
        LanguageLabel = "Language",
        StatsButton = "Stats",
        FormulaIdsTooltip = "Use stat IDs in formulas instead of display names",
        FoldCategoryTooltip = "Expand or collapse this category",
        StatsTooltip = "Show or hide the stat list",
        ViewButton = "View",
        AddInSimulationButton = "Add in Simulation",
        SwitchForAddNotice = "Adding a stat or node switches to Simulation. Your source stays unchanged.",
        OriginalButton = "Original",
        OriginalTooltip = "View the read-only source. Simulation changes are kept.",
        SimulationButton = "Simulation",
        SimulationTooltip = "Try values, stats and links in this window without changing the source.",
        ResetButton = "Reset",
        OrderTooltip = "Show evaluation order",
        SwitchToVerticalTooltip = "Switch to vertical layout",
        SwitchToHorizontalTooltip = "Switch to horizontal layout",
        ArrangeButton = "Arrange",
        ZoomOutTooltip = "Zoom out",
        ZoomResetTooltip = "Reset zoom",
        ZoomInTooltip = "Zoom in",
        FitButton = "Fit",
        FitTooltip = "Fit all nodes in the window (F)",
        ReloadButton = "Reload",
        ReloadTooltip = "Reload stat definitions from the selected source.",
        NoticeTitle = "Simulation only",
        NoticeBody = "Changes stay in this window and never modify the source data.",
        SourceTooltip = "Select a source. Switching sources discards temporary changes.",
        Groups = "Groups",
        GroupsHint = "Click a group to expand or collapse it. Select a stat to inspect its links.",
        Overview = "Overview",
        OverviewTooltip = "Show all links and manually placed nodes.",
        Uncategorized = "Uncategorized",
        TempPrefix = "Temp · ",
        ShowDirectLinksTooltipFormat = "{0} · Show direct links",
        NoMatchingStats = "No matching stats",
        DetailsFormat = "{0}\n{1}\nBase {2}   Range {3} to {4}",
        InputsButton = "Inputs",
        OutputsButton = "Outputs",
        ShowDirectLinksOnlyTooltip = "Show direct links only",
        DepthTooltipFormat = "Depth {0} · {1}",
        LoadErrorFormat = "Could not load stat definitions. {0}",
        ScopeExpandedFormat = "{0} · All inputs and direct outputs",
        ScopeIncomingFormat = "{0} · Direct and indirect inputs",
        ScopeOutgoingFormat = "{0} · Direct and indirect outputs",
        ScopeNoLinksFormat = "{0} · No linked stats",
        ScopeDirectLinksFormat = "{0} · Direct links",
        StatusSimulationFormat = "{0}  ·  Right-click to add a node  ·  Drag + to link  ·  Right-click a dashed link to delete it",
        StatusReadOnlyFormat = "{0}  ·  {1}  ·  Read-only",
        BadgeFocus = "Focus",
        BadgeDirect = "Direct",
        BadgeStepsFormat = "{0} steps",
        BadgeTemp = "Temp",
        Base = "Base",
        BaseValueFormat = "Base {0}",
        Final = "Final",
        Inactive = "Inactive",
        Clamped = "Clamped",
        DiminishingCoefficient = "Diminishing k",
        MinShort = "Min",
        MaxShort = "Max",
        SimulationBaseTooltip = "Simulation base value · Press Enter to apply",
        OutputPortTooltip = "Drag to another node to create a temporary link.",
        HiddenContributorTooltipFormat = "{0} still contributes while hidden.",
        RulePerFormat = "{0} per {1}",
        WireEditDeleteTooltip = "Click to edit · Right-click to delete",
        WireEditSimulationTooltip = "Click to edit in Simulation",
        MenuEditLink = "Edit Link…",
        MenuDeleteLink = "Delete Link",
        MenuDeleteTempStat = "Delete Temporary Stat",
        MenuRemoveFromCanvas = "Remove from Canvas",
        MenuHideInView = "Hide in This View",
        MenuNewTempStat = "New Temporary Stat…",
        MenuAddNode = "Add Node",
        DeleteButton = "Delete",
        CancelButton = "Cancel",
        OkButton = "OK",
        CloseButton = "Close",
        SwitchSourceTitle = "Switch Source",
        SwitchSourceMessage = "Discard temporary changes and load the new source?",
        SwitchSourceConfirm = "Switch",
        ReloadTitle = "Reload Definitions",
        ReloadMessage = "Discard temporary changes and reload the selected source?",
        ResetTitle = "Reset Simulation",
        ResetMessage = "Restore the original rules and starting values, and remove all temporary stats and links?",
        AddTempStatTitle = "Add Temporary Stat",
        AddButton = "Add",
        FieldName = "Name",
        FieldId = "ID",
        FieldCategory = "Category",
        FieldBaseValue = "Base Value",
        DeleteTempStatTitle = "Delete Temporary Stat",
        DeleteTempStatMessageFormat = "Delete {0} and its temporary links?",
        ApplyInSimulationButton = "Apply in Simulation",
        LinkInSimulationButton = "Link in Simulation",
        OriginalRuleLabel = "Original",
        UseOriginalButton = "Use Original",
        UseOriginalTooltip = "Fill in the original rule. Apply to update only this link in Simulation.",
        FieldPer = "Per",
        FieldAmount = "Amount",
        FieldRate = "Change (%)",
        FieldOperation = "Operation",
        EvaluationOrderTitle = "Evaluation Order",
        OpFlat = "Flat",
        OpPercent = "Percent",
        OpMultiply = "Multiply",
        OpDiminishing = "Diminishing",
        OpOverride = "Override",
        OpMin = "Min",
        OpMax = "Max",
        HelpFlat = "Add the amount for each full step of the source stat.",
        HelpPercent = "Add the percentages, then apply the total to the value after flat bonuses.",
        HelpMultiply = "Enter a factor per step. 1.3 adds 30% per step (two steps give ×1.6). Separate links multiply together.",
        HelpDiminishing = "Each step adds Amount / 100 to k. Larger values of k bring the result closer to the input.",
        HelpOverride = "Replace the result with the scaled amount before applying bounds.",
        HelpMin = "Use the highest minimum.",
        HelpMax = "Use the lowest maximum.",
        ExampleHeader = "<b>Example</b>  ·  This link only",
        ExampleTargetBaseFormat = "{0} base",
        ExampleOnlyTooltipFormat = "{0} · Example only",
        ExampleOverrideFormat = "Override {0} with {1}",
        ExampleClampedSuffixFormat = "  →  {0}  →  clamped",
        ErrorInvalidId = "Enter an ID using only A–Z, a–z, digits, underscores, periods, or hyphens.",
        ErrorEmptyName = "Enter a display name.",
        ErrorDuplicateIdFormat = "Stat ID '{0}' is already registered.",
        ErrorPerPositive = "Per must be greater than 0.",
        ErrorDiminishingNegative = "Diminishing amount cannot be negative.",
        ErrorFactorOne = "A factor of 1 has no effect. Choose a different factor.",
        ErrorIntegerAmount = "Integer stats require whole numbers. Use steps of 0.01 for a multiplier.",
        ErrorNonzeroAmount = "Enter a nonzero amount for this operation.",
        ErrorCycleFormat = "Scaling rules form a cycle ({0}).",
        ErrorRegistryRequired = "The source must supply a frozen registry with at least one stat."
    };

    private static StatGraphText CreateKorean() => new()
    {
        Autonym = "한국어",
        Nodes = "노드",
        Analysis = "분석",
        Curve = "성장 곡선",
        Gain = "한계 효율",
        Compare = "원본과 비교",
        Difference = "차이",
        InputRange = "기본값 범위",
        RangeHint = "시작값과 끝값의 차이는 1~{0} 사이여야 합니다.",
        NoLinks = "연결된 스탯이 없습니다. 다른 노드를 선택하거나 시뮬레이션에서 연결을 추가하세요.",
        AnalysisHint = "드래그하여 기본값별 결과 확인  ·  나머지 입력은 양쪽에 동일하게 적용  ·  G 노드로 전환",
        WindowTitle = "스탯 그래프",
        LanguageLabel = "언어",
        StatsButton = "스탯",
        FormulaIdsTooltip = "수식에서 스탯 이름과 ID 전환",
        FoldCategoryTooltip = "분류 접기 또는 펼치기",
        StatsTooltip = "스탯 목록 표시 또는 숨기기",
        ViewButton = "보기",
        AddInSimulationButton = "시뮬레이션에서 추가",
        SwitchForAddNotice = "추가하면 시뮬레이션 모드로 전환합니다. 원본 데이터는 바뀌지 않습니다.",
        OriginalButton = "원본",
        OriginalTooltip = "읽기 전용 원본을 봅니다. 시뮬레이션 변경 사항은 유지됩니다.",
        SimulationButton = "시뮬레이션",
        SimulationTooltip = "원본을 변경하지 않고 이 창에서 값, 스탯, 링크를 시험해 봅니다.",
        ResetButton = "초기화",
        OrderTooltip = "계산 순서 보기",
        SwitchToVerticalTooltip = "세로 배치로 전환",
        SwitchToHorizontalTooltip = "가로 배치로 전환",
        ArrangeButton = "정렬",
        ZoomOutTooltip = "축소",
        ZoomResetTooltip = "확대/축소 초기화",
        ZoomInTooltip = "확대",
        FitButton = "맞춤",
        FitTooltip = "모든 노드를 창에 맞추기 (F)",
        ReloadButton = "새로고침",
        ReloadTooltip = "선택한 소스에서 스탯 정의를 다시 불러옵니다.",
        NoticeTitle = "시뮬레이션 전용",
        NoticeBody = "변경 사항은 이 창에서만 유지되며 원본 데이터를 수정하지 않습니다.",
        SourceTooltip = "소스를 선택합니다. 소스를 전환하면 임시 변경 사항이 삭제됩니다.",
        Groups = "그룹 보기",
        GroupsHint = "그룹을 눌러 펼치거나 접습니다. 스탯을 누르면 개별 연결을 볼 수 있습니다.",
        Overview = "전체 보기",
        OverviewTooltip = "모든 링크와 수동으로 배치한 노드를 표시합니다.",
        Uncategorized = "미분류",
        TempPrefix = "임시 · ",
        ShowDirectLinksTooltipFormat = "{0} · 직접 링크 보기",
        NoMatchingStats = "일치하는 스탯이 없습니다",
        DetailsFormat = "{0}\n{1}\n기본 {2}   범위 {3} ~ {4}",
        InputsButton = "입력",
        OutputsButton = "출력",
        ShowDirectLinksOnlyTooltip = "직접 링크만 보기",
        DepthTooltipFormat = "단계 {0} · {1}",
        LoadErrorFormat = "스탯 정의를 불러올 수 없습니다. {0}",
        ScopeExpandedFormat = "{0} · 전체 입력과 직접 출력",
        ScopeIncomingFormat = "{0} · 직간접 입력",
        ScopeOutgoingFormat = "{0} · 직간접 출력",
        ScopeNoLinksFormat = "{0} · 연결된 스탯 없음",
        ScopeDirectLinksFormat = "{0} · 직접 링크",
        StatusSimulationFormat = "{0}  ·  우클릭하여 노드 추가  ·  +를 드래그하여 연결  ·  점선 링크를 우클릭하여 삭제",
        StatusReadOnlyFormat = "{0}  ·  {1}  ·  읽기 전용",
        BadgeFocus = "기준",
        BadgeDirect = "직접",
        BadgeStepsFormat = "{0}단계",
        BadgeTemp = "임시",
        Base = "기본",
        BaseValueFormat = "기본 {0}",
        Final = "최종",
        Inactive = "비활성",
        Clamped = "범위 제한",
        DiminishingCoefficient = "감쇠 k",
        MinShort = "최소",
        MaxShort = "최대",
        SimulationBaseTooltip = "시뮬레이션 기본값 · Enter 키를 눌러 적용",
        OutputPortTooltip = "다른 노드로 드래그하여 임시 링크를 만듭니다.",
        HiddenContributorTooltipFormat = "{0}: 숨겨진 상태에서도 계산에 반영됩니다.",
        RulePerFormat = "{1}당 {0}",
        WireEditDeleteTooltip = "클릭하여 편집 · 우클릭하여 삭제",
        WireEditSimulationTooltip = "클릭하여 시뮬레이션에서 편집",
        MenuEditLink = "링크 편집…",
        MenuDeleteLink = "링크 삭제",
        MenuDeleteTempStat = "임시 스탯 삭제",
        MenuRemoveFromCanvas = "캔버스에서 제거",
        MenuHideInView = "이 보기에서 숨기기",
        MenuNewTempStat = "새 임시 스탯…",
        MenuAddNode = "노드 추가",
        DeleteButton = "삭제",
        CancelButton = "취소",
        OkButton = "확인",
        CloseButton = "닫기",
        SwitchSourceTitle = "소스 전환",
        SwitchSourceMessage = "임시 변경 사항을 버리고 새 소스를 불러올까요?",
        SwitchSourceConfirm = "전환",
        ReloadTitle = "정의 다시 불러오기",
        ReloadMessage = "임시 변경 사항을 버리고 선택한 소스를 다시 불러올까요?",
        ResetTitle = "시뮬레이션 초기화",
        ResetMessage = "원래 규칙과 시작 값을 복원하고 모든 임시 스탯과 링크를 제거할까요?",
        AddTempStatTitle = "임시 스탯 추가",
        AddButton = "추가",
        FieldName = "이름",
        FieldId = "ID",
        FieldCategory = "카테고리",
        FieldBaseValue = "기본값",
        DeleteTempStatTitle = "임시 스탯 삭제",
        DeleteTempStatMessageFormat = "{0} 및 연결된 임시 링크를 삭제할까요?",
        ApplyInSimulationButton = "시뮬레이션에 적용",
        LinkInSimulationButton = "시뮬레이션에 연결",
        OriginalRuleLabel = "원본",
        UseOriginalButton = "원본 사용",
        UseOriginalTooltip = "원본 규칙을 채웁니다. 적용하면 시뮬레이션에서 이 링크만 갱신됩니다.",
        FieldPer = "단위",
        FieldAmount = "수치",
        FieldRate = "증감률 (%)",
        FieldOperation = "연산",
        EvaluationOrderTitle = "계산 순서",
        OpFlat = "고정 합산",
        OpPercent = "백분율",
        OpMultiply = "배율",
        OpDiminishing = "감쇠",
        OpOverride = "덮어쓰기",
        OpMin = "최솟값",
        OpMax = "최댓값",
        HelpFlat = "원본 스탯이 단위만큼 채워질 때마다 수치를 더합니다.",
        HelpPercent = "백분율을 모두 합산한 뒤 고정 합산 이후의 값에 적용합니다.",
        HelpMultiply = "한 단위의 배율을 입력합니다. 1.3은 단위당 30% 증가하며 두 단위면 1.6배입니다. 서로 다른 링크의 배율은 곱합니다.",
        HelpDiminishing = "각 단계마다 수치 / 100만큼 k에 더해집니다. k가 클수록 결과가 입력값에 가까워집니다.",
        HelpOverride = "범위 제한을 적용하기 전에 결과를 계산된 수치로 덮어씁니다.",
        HelpMin = "최솟값 중 가장 큰 값을 사용합니다.",
        HelpMax = "최댓값 중 가장 작은 값을 사용합니다.",
        ExampleHeader = "<b>계산 예시</b>  ·  이 링크만 적용",
        ExampleTargetBaseFormat = "{0} 기본값",
        ExampleOnlyTooltipFormat = "{0} · 예시 전용",
        ExampleOverrideFormat = "{0} → {1} 덮어쓰기",
        ExampleClampedSuffixFormat = "  →  {0}  →  범위 제한",
        ErrorInvalidId = "ID는 영문(A–Z, a–z), 숫자, 밑줄(_), 마침표(.), 하이픈(-)만 사용할 수 있습니다.",
        ErrorEmptyName = "표시 이름을 입력하세요.",
        ErrorDuplicateIdFormat = "이미 등록된 스탯 ID입니다: '{0}'",
        ErrorPerPositive = "단위는 0보다 커야 합니다.",
        ErrorDiminishingNegative = "감쇠 수치는 음수가 될 수 없습니다.",
        ErrorFactorOne = "배율 1은 변화가 없습니다. 다른 배율을 입력하세요.",
        ErrorIntegerAmount = "정수 스탯은 정수로 입력하세요. 배율은 0.01 단위로 입력할 수 있습니다.",
        ErrorNonzeroAmount = "이 연산에는 0이 아닌 수치를 입력하세요.",
        ErrorCycleFormat = "연결 규칙에 순환 참조가 발생합니다 ({0}).",
        ErrorRegistryRequired = "소스는 하나 이상의 스탯이 포함된 고정된 레지스트리를 제공해야 합니다."
    };

    private static StatGraphText CreateJapanese() => new()
    {
        Autonym = "日本語",
        Nodes = "ノード",
        Analysis = "分析",
        Curve = "成長曲線",
        Gain = "限界増分",
        Compare = "元の設定と比較",
        Difference = "差",
        InputRange = "基本値の範囲",
        RangeHint = "基本値の範囲幅は 1～{0} にしてください。",
        NoLinks = "接続がありません。別のノードを選択するかシミュレーションで接続を追加してください。",
        AnalysisHint = "ドラッグで基本値を確認。他の入力値は共通です。  G · ノード",
        WindowTitle = "ステータスグラフ",
        LanguageLabel = "言語",
        StatsButton = "一覧",
        FormulaIdsTooltip = "数式のステータス名と ID を切り替え",
        FoldCategoryTooltip = "カテゴリを折りたたむ／展開する",
        StatsTooltip = "ステータス一覧を表示または非表示にします",
        ViewButton = "表示",
        AddInSimulationButton = "シミュレーションで追加",
        SwitchForAddNotice = "追加するとシミュレーションモードに切り替わります。元のデータは変更されません。",
        OriginalButton = "オリジナル",
        OriginalTooltip = "読み取り専用のオリジナルを表示します。シミュレーションの変更は保持されます。",
        SimulationButton = "シミュレーション",
        SimulationTooltip = "元のデータを変更せず、このウィンドウ内で値・ステータス・リンクを試せます。",
        ResetButton = "リセット",
        OrderTooltip = "評価順序を表示",
        SwitchToVerticalTooltip = "縦向きレイアウトに切り替え",
        SwitchToHorizontalTooltip = "横向きレイアウトに切り替え",
        ArrangeButton = "整列",
        ZoomOutTooltip = "縮小",
        ZoomResetTooltip = "ズームをリセット",
        ZoomInTooltip = "拡大",
        FitButton = "全体",
        FitTooltip = "すべてのノードをウィンドウに合わせる (F)",
        ReloadButton = "再読込",
        ReloadTooltip = "選択したソースからステータス定義を再読み込みします。",
        NoticeTitle = "シミュレーション専用",
        NoticeBody = "変更はこのウィンドウ内のみで保持され、元のデータは変更されません。",
        SourceTooltip = "ソースを選択します。ソースを切り替えると一時的な変更は破棄されます。",
        Groups = "グループ",
        GroupsHint = "グループをクリックして開閉します。ステータスを選ぶと個別の接続を表示します。",
        Overview = "全体表示",
        OverviewTooltip = "すべてのリンクと手動配置したノードを表示します。",
        Uncategorized = "未分類",
        TempPrefix = "仮 · ",
        ShowDirectLinksTooltipFormat = "{0} · 直接リンクを表示",
        NoMatchingStats = "一致するステータスがありません",
        DetailsFormat = "{0}\n{1}\n基礎 {2}   範囲 {3} ～ {4}",
        InputsButton = "入力",
        OutputsButton = "出力",
        ShowDirectLinksOnlyTooltip = "直接リンクのみ表示",
        DepthTooltipFormat = "深さ {0} · {1}",
        LoadErrorFormat = "ステータス定義を読み込めませんでした。{0}",
        ScopeExpandedFormat = "{0} · すべての入力と直接の出力",
        ScopeIncomingFormat = "{0} · 直接・間接の入力",
        ScopeOutgoingFormat = "{0} · 直接・間接の出力",
        ScopeNoLinksFormat = "{0} · リンクされたステータスなし",
        ScopeDirectLinksFormat = "{0} · 直接リンク",
        StatusSimulationFormat = "{0}  ·  右クリックでノードを追加  ·  + をドラッグして接続  ·  破線リンクを右クリックして削除",
        StatusReadOnlyFormat = "{0}  ·  {1}  ·  読み取り専用",
        BadgeFocus = "中心",
        BadgeDirect = "直接",
        BadgeStepsFormat = "{0}段階",
        BadgeTemp = "仮",
        Base = "基礎",
        BaseValueFormat = "基礎 {0}",
        Final = "最終",
        Inactive = "無効",
        Clamped = "範囲制限",
        DiminishingCoefficient = "減衰 k",
        MinShort = "最小",
        MaxShort = "最大",
        SimulationBaseTooltip = "シミュレーション基礎値 · Enter キーで適用",
        OutputPortTooltip = "別のノードにドラッグして一時リンクを作成します。",
        HiddenContributorTooltipFormat = "{0} は非表示でも計算に寄与します。",
        RulePerFormat = "{1}ごと {0}",
        WireEditDeleteTooltip = "クリックで編集 · 右クリックで削除",
        WireEditSimulationTooltip = "クリックしてシミュレーションで編集",
        MenuEditLink = "リンクを編集…",
        MenuDeleteLink = "リンクを削除",
        MenuDeleteTempStat = "仮ステータスを削除",
        MenuRemoveFromCanvas = "キャンバスから削除",
        MenuHideInView = "この表示から隠す",
        MenuNewTempStat = "新しい仮ステータス…",
        MenuAddNode = "ノードを追加",
        DeleteButton = "削除",
        CancelButton = "キャンセル",
        OkButton = "OK",
        CloseButton = "閉じる",
        SwitchSourceTitle = "ソースを切り替え",
        SwitchSourceMessage = "一時的な変更を破棄して新しいソースを読み込みますか？",
        SwitchSourceConfirm = "切り替え",
        ReloadTitle = "定義を再読み込み",
        ReloadMessage = "一時的な変更を破棄して選択したソースを再読み込みしますか？",
        ResetTitle = "シミュレーションをリセット",
        ResetMessage = "元のルールと初期値を復元し、すべての仮ステータスと一時リンクを削除しますか？",
        AddTempStatTitle = "仮ステータスを追加",
        AddButton = "追加",
        FieldName = "名前",
        FieldId = "ID",
        FieldCategory = "カテゴリ",
        FieldBaseValue = "基礎値",
        DeleteTempStatTitle = "仮ステータスを削除",
        DeleteTempStatMessageFormat = "{0} と関連する一時リンクを削除しますか？",
        ApplyInSimulationButton = "シミュレーションに適用",
        LinkInSimulationButton = "シミュレーションに接続",
        OriginalRuleLabel = "オリジナル",
        UseOriginalButton = "元ルールを使用",
        UseOriginalTooltip = "元のルールを入力します。適用するとシミュレーションでこのリンクのみ更新されます。",
        FieldPer = "単位",
        FieldAmount = "数値",
        FieldRate = "増減率 (%)",
        FieldOperation = "演算",
        EvaluationOrderTitle = "評価順序",
        OpFlat = "固定加算",
        OpPercent = "割合",
        OpMultiply = "乗算",
        OpDiminishing = "減衰",
        OpOverride = "上書き",
        OpMin = "最小値",
        OpMax = "最大値",
        HelpFlat = "元ステータスが単位に達するごとに数値を加算します。",
        HelpPercent = "割合を合算し、固定加算後の値にまとめて適用します。",
        HelpMultiply = "1段階の倍率を入力します。1.3 は段階ごとに30%増加し、2段階で1.6倍になります。別のリンクの倍率は掛け合わせます。",
        HelpDiminishing = "1段階ごとに 数値 / 100 が k に加算されます。k が大きいほど結果が入力値に近づきます。",
        HelpOverride = "上限・下限を適用する前に、結果を計算後の値で上書きします。",
        HelpMin = "最小値のうち最も大きい値を使用します。",
        HelpMax = "最大値のうち最も小さい値を使用します。",
        ExampleHeader = "<b>計算例</b>  ·  このリンクのみ",
        ExampleTargetBaseFormat = "{0} 基礎値",
        ExampleOnlyTooltipFormat = "{0} · 計算例専用",
        ExampleOverrideFormat = "{0} を {1} で上書き",
        ExampleClampedSuffixFormat = "  →  {0}  →  範囲制限",
        ErrorInvalidId = "ID は英字（A–Z、a–z）、数字、アンダースコア、ピリオド、ハイフンのみで入力してください。",
        ErrorEmptyName = "表示名を入力してください。",
        ErrorDuplicateIdFormat = "ステータス ID '{0}' はすでに登録されています。",
        ErrorPerPositive = "単位は 0 より大きい値を入力してください。",
        ErrorDiminishingNegative = "減衰の数値に負の値は指定できません。",
        ErrorFactorOne = "倍率 1 では変化しません。別の倍率を入力してください。",
        ErrorIntegerAmount = "整数のステータスには整数を入力してください。倍率は 0.01 刻みで入力できます。",
        ErrorNonzeroAmount = "この演算には 0 以外の数値を入力してください。",
        ErrorCycleFormat = "リンクルールに循環参照が発生します（{0}）。",
        ErrorRegistryRequired = "ソースは 1 つ以上のステータスを含むフリーズ済みレジストリを提供する必要があります。"
    };

    private static StatGraphText CreateSimplifiedChinese() => new()
    {
        Autonym = "简体中文",
        Nodes = "节点",
        Analysis = "分析",
        Curve = "成长曲线",
        Gain = "边际增益",
        Compare = "与原始值比较",
        Difference = "差值",
        InputRange = "基础值范围",
        RangeHint = "基础值范围跨度应为 1 至 {0}。",
        NoLinks = "无连接。请选择其他节点或在模拟中添加连接。",
        AnalysisHint = "拖动查看基础值。其他输入保持一致。  G · 节点",
        WindowTitle = "属性图",
        LanguageLabel = "语言",
        StatsButton = "属性",
        FormulaIdsTooltip = "在公式中切换属性名称和 ID",
        FoldCategoryTooltip = "展开或折叠分类",
        StatsTooltip = "显示或隐藏属性列表",
        ViewButton = "查看",
        AddInSimulationButton = "在模拟中添加",
        SwitchForAddNotice = "添加后会切换到模拟模式，原始数据不会改变。",
        OriginalButton = "原始",
        OriginalTooltip = "查看只读原始数据。模拟中的更改将被保留。",
        SimulationButton = "模拟",
        SimulationTooltip = "在不修改原始数据的情况下，在此窗口中测试数值、属性和链接。",
        ResetButton = "重置",
        OrderTooltip = "显示计算顺序",
        SwitchToVerticalTooltip = "切换为纵向布局",
        SwitchToHorizontalTooltip = "切换为横向布局",
        ArrangeButton = "排列",
        ZoomOutTooltip = "缩小",
        ZoomResetTooltip = "重置缩放",
        ZoomInTooltip = "放大",
        FitButton = "适配",
        FitTooltip = "将所有节点适配到窗口 (F)",
        ReloadButton = "重载",
        ReloadTooltip = "从所选数据源重新加载属性定义。",
        NoticeTitle = "仅限模拟",
        NoticeBody = "更改仅保留在此窗口中，不会修改原始数据。",
        SourceTooltip = "选择数据源。切换数据源将丢弃临时更改。",
        Groups = "分组",
        GroupsHint = "点击组可展开或折叠。选择属性可查看其连接。",
        Overview = "概览",
        OverviewTooltip = "显示所有链接和手动放置的节点。",
        Uncategorized = "未分类",
        TempPrefix = "临时 · ",
        ShowDirectLinksTooltipFormat = "{0} · 显示直接链接",
        NoMatchingStats = "没有匹配的属性",
        DetailsFormat = "{0}\n{1}\n基础 {2}   范围 {3} 至 {4}",
        InputsButton = "输入",
        OutputsButton = "输出",
        ShowDirectLinksOnlyTooltip = "仅显示直接链接",
        DepthTooltipFormat = "深度 {0} · {1}",
        LoadErrorFormat = "无法加载属性定义。{0}",
        ScopeExpandedFormat = "{0} · 全部输入和直接输出",
        ScopeIncomingFormat = "{0} · 直接与间接输入",
        ScopeOutgoingFormat = "{0} · 直接与间接输出",
        ScopeNoLinksFormat = "{0} · 无关联属性",
        ScopeDirectLinksFormat = "{0} · 直接链接",
        StatusSimulationFormat = "{0}  ·  右键添加节点  ·  拖动 + 创建链接  ·  右键点击虚线链接可删除",
        StatusReadOnlyFormat = "{0}  ·  {1}  ·  只读",
        BadgeFocus = "焦点",
        BadgeDirect = "直接",
        BadgeStepsFormat = "{0}级",
        BadgeTemp = "临时",
        Base = "基础",
        BaseValueFormat = "基础 {0}",
        Final = "最终",
        Inactive = "未生效",
        Clamped = "范围限制",
        DiminishingCoefficient = "递减 k",
        MinShort = "最小",
        MaxShort = "最大",
        SimulationBaseTooltip = "模拟基础值 · 按 Enter 应用",
        OutputPortTooltip = "拖动到其他节点以创建临时链接。",
        HiddenContributorTooltipFormat = "{0} 隐藏时仍会参与计算。",
        RulePerFormat = "每{1} {0}",
        WireEditDeleteTooltip = "点击编辑 · 右键删除",
        WireEditSimulationTooltip = "点击在模拟中编辑",
        MenuEditLink = "编辑链接…",
        MenuDeleteLink = "删除链接",
        MenuDeleteTempStat = "删除临时属性",
        MenuRemoveFromCanvas = "从画布移除",
        MenuHideInView = "在此视图中隐藏",
        MenuNewTempStat = "新建临时属性…",
        MenuAddNode = "添加节点",
        DeleteButton = "删除",
        CancelButton = "取消",
        OkButton = "确定",
        CloseButton = "关闭",
        SwitchSourceTitle = "切换数据源",
        SwitchSourceMessage = "是否丢弃临时更改并加载新数据源？",
        SwitchSourceConfirm = "切换",
        ReloadTitle = "重新加载定义",
        ReloadMessage = "是否丢弃临时更改并重新加载所选数据源？",
        ResetTitle = "重置模拟",
        ResetMessage = "是否恢复原始规则和初始值，并移除所有临时属性和链接？",
        AddTempStatTitle = "添加临时属性",
        AddButton = "添加",
        FieldName = "名称",
        FieldId = "ID",
        FieldCategory = "分类",
        FieldBaseValue = "基础值",
        DeleteTempStatTitle = "删除临时属性",
        DeleteTempStatMessageFormat = "是否删除 {0} 及其临时链接？",
        ApplyInSimulationButton = "在模拟中应用",
        LinkInSimulationButton = "在模拟中链接",
        OriginalRuleLabel = "原始",
        UseOriginalButton = "使用原始值",
        UseOriginalTooltip = "填入原始规则。点击应用仅更新模拟中的此链接。",
        FieldPer = "每单位",
        FieldAmount = "数值",
        FieldRate = "增减率 (%)",
        FieldOperation = "运算",
        EvaluationOrderTitle = "计算顺序",
        OpFlat = "固定加成",
        OpPercent = "百分比",
        OpMultiply = "倍率",
        OpDiminishing = "递减",
        OpOverride = "覆盖",
        OpMin = "最小值",
        OpMax = "最大值",
        HelpFlat = "源属性每达到一个完整单位，增加该数值。",
        HelpPercent = "先将百分比相加，再将总百分比应用到固定加成后的数值上。",
        HelpMultiply = "输入每一步的倍率。1.3 表示每步增加 30%，两步为 1.6 倍。不同链接的倍率相乘。",
        HelpDiminishing = "每一步将 数值 / 100 累加到 k。k 越大，结果越接近输入值。",
        HelpOverride = "在应用范围限制之前，用计算后的数值覆盖结果。",
        HelpMin = "取所有最小值中的最大者。",
        HelpMax = "取所有最大值中的最小者。",
        ExampleHeader = "<b>计算示例</b>  ·  仅此链接",
        ExampleTargetBaseFormat = "{0} 基础值",
        ExampleOnlyTooltipFormat = "{0} · 仅用于示例",
        ExampleOverrideFormat = "将 {0} 覆盖为 {1}",
        ExampleClampedSuffixFormat = "  →  {0}  →  范围限制",
        ErrorInvalidId = "ID 只能包含英文字母（A–Z、a–z）、数字、下划线、句点或连字符。",
        ErrorEmptyName = "请输入显示名称。",
        ErrorDuplicateIdFormat = "属性 ID “{0}”已存在。",
        ErrorPerPositive = "每单位必须大于 0。",
        ErrorDiminishingNegative = "递减数值不能为负数。",
        ErrorFactorOne = "倍率 1 不会产生变化。请输入其他倍率。",
        ErrorIntegerAmount = "整数属性请输入整数。倍率可按 0.01 的步长输入。",
        ErrorNonzeroAmount = "此运算需要输入非零数值。",
        ErrorCycleFormat = "链接规则形成了循环引用（{0}）。",
        ErrorRegistryRequired = "数据源必须提供至少包含一个属性的已冻结注册表。"
    };

    private static StatGraphText CreateTraditionalChinese() => new()
    {
        Autonym = "繁體中文",
        Nodes = "節點",
        Analysis = "分析",
        Curve = "成長曲線",
        Gain = "邊際增益",
        Compare = "與原始值比較",
        Difference = "差值",
        InputRange = "基礎值範圍",
        RangeHint = "基礎值範圍跨度應為 1 到 {0}。",
        NoLinks = "沒有連接。請選擇其他節點或在模擬中新增連接。",
        AnalysisHint = "拖曳查看基礎值。其他輸入保持一致。  G · 節點",
        WindowTitle = "屬性圖",
        LanguageLabel = "語言",
        StatsButton = "屬性",
        FormulaIdsTooltip = "在公式中切換屬性名稱和 ID",
        FoldCategoryTooltip = "展開或收合分類",
        StatsTooltip = "顯示或隱藏屬性清單",
        ViewButton = "檢視",
        AddInSimulationButton = "在模擬中新增",
        SwitchForAddNotice = "新增後會切換到模擬模式，原始資料不會改變。",
        OriginalButton = "原始",
        OriginalTooltip = "檢視唯讀原始資料。模擬中的變更將被保留。",
        SimulationButton = "模擬",
        SimulationTooltip = "在不修改原始資料的情況下，於此視窗中測試數值、屬性與連結。",
        ResetButton = "重設",
        OrderTooltip = "顯示計算順序",
        SwitchToVerticalTooltip = "切換為縱向版面",
        SwitchToHorizontalTooltip = "切換為橫向版面",
        ArrangeButton = "排列",
        ZoomOutTooltip = "縮小",
        ZoomResetTooltip = "重設縮放",
        ZoomInTooltip = "放大",
        FitButton = "適配",
        FitTooltip = "將所有節點適配至視窗 (F)",
        ReloadButton = "重載",
        ReloadTooltip = "從所選資料來源重新載入屬性定義。",
        NoticeTitle = "僅限模擬",
        NoticeBody = "變更僅保留於此視窗中，不會修改原始資料。",
        SourceTooltip = "選擇資料來源。切換資料來源將捨棄臨時變更。",
        Groups = "群組",
        GroupsHint = "點擊群組即可展開或收合。選取屬性可檢視其連結。",
        Overview = "概覽",
        OverviewTooltip = "顯示所有連結與手動放置的節點。",
        Uncategorized = "未分類",
        TempPrefix = "臨時 · ",
        ShowDirectLinksTooltipFormat = "{0} · 顯示直接連結",
        NoMatchingStats = "沒有符合的屬性",
        DetailsFormat = "{0}\n{1}\n基礎 {2}   範圍 {3} 至 {4}",
        InputsButton = "輸入",
        OutputsButton = "輸出",
        ShowDirectLinksOnlyTooltip = "僅顯示直接連結",
        DepthTooltipFormat = "深度 {0} · {1}",
        LoadErrorFormat = "無法載入屬性定義。{0}",
        ScopeExpandedFormat = "{0} · 所有輸入與直接輸出",
        ScopeIncomingFormat = "{0} · 直接與間接輸入",
        ScopeOutgoingFormat = "{0} · 直接與間接輸出",
        ScopeNoLinksFormat = "{0} · 無關聯屬性",
        ScopeDirectLinksFormat = "{0} · 直接連結",
        StatusSimulationFormat = "{0}  ·  右鍵新增節點  ·  拖曳 + 建立連結  ·  右鍵點擊虛線連結可刪除",
        StatusReadOnlyFormat = "{0}  ·  {1}  ·  唯讀",
        BadgeFocus = "焦點",
        BadgeDirect = "直接",
        BadgeStepsFormat = "{0}級",
        BadgeTemp = "臨時",
        Base = "基礎",
        BaseValueFormat = "基礎 {0}",
        Final = "最終",
        Inactive = "未生效",
        Clamped = "範圍限制",
        DiminishingCoefficient = "遞減 k",
        MinShort = "最小",
        MaxShort = "最大",
        SimulationBaseTooltip = "模擬基礎值 · 按 Enter 套用",
        OutputPortTooltip = "拖曳至其他節點以建立臨時連結。",
        HiddenContributorTooltipFormat = "{0} 隱藏時仍會參與計算。",
        RulePerFormat = "每{1} {0}",
        WireEditDeleteTooltip = "點擊編輯 · 右鍵刪除",
        WireEditSimulationTooltip = "點擊在模擬中編輯",
        MenuEditLink = "編輯連結…",
        MenuDeleteLink = "刪除連結",
        MenuDeleteTempStat = "刪除臨時屬性",
        MenuRemoveFromCanvas = "從畫布移除",
        MenuHideInView = "在此檢視中隱藏",
        MenuNewTempStat = "新增臨時屬性…",
        MenuAddNode = "新增節點",
        DeleteButton = "刪除",
        CancelButton = "取消",
        OkButton = "確定",
        CloseButton = "關閉",
        SwitchSourceTitle = "切換資料來源",
        SwitchSourceMessage = "是否捨棄臨時變更並載入新資料來源？",
        SwitchSourceConfirm = "切換",
        ReloadTitle = "重新載入定義",
        ReloadMessage = "是否捨棄臨時變更並重新載入所選資料來源？",
        ResetTitle = "重設模擬",
        ResetMessage = "是否還原原始規則與初始值，並移除所有臨時屬性與連結？",
        AddTempStatTitle = "新增臨時屬性",
        AddButton = "新增",
        FieldName = "名稱",
        FieldId = "ID",
        FieldCategory = "分類",
        FieldBaseValue = "基礎值",
        DeleteTempStatTitle = "刪除臨時屬性",
        DeleteTempStatMessageFormat = "是否刪除 {0} 及其臨時連結？",
        ApplyInSimulationButton = "在模擬中套用",
        LinkInSimulationButton = "在模擬中連結",
        OriginalRuleLabel = "原始",
        UseOriginalButton = "使用原始值",
        UseOriginalTooltip = "填入原始規則。點擊套用僅更新模擬中的此連結。",
        FieldPer = "每單位",
        FieldAmount = "數值",
        FieldRate = "增減率 (%)",
        FieldOperation = "運算",
        EvaluationOrderTitle = "計算順序",
        OpFlat = "固定加成",
        OpPercent = "百分比",
        OpMultiply = "倍率",
        OpDiminishing = "遞減",
        OpOverride = "覆寫",
        OpMin = "最小值",
        OpMax = "最大值",
        HelpFlat = "來源屬性每達到一個完整單位，增加該數值。",
        HelpPercent = "先將百分比相加，再將總百分比套用到固定加成後的數值上。",
        HelpMultiply = "輸入每一步的倍率。1.3 表示每步增加 30%，兩步為 1.6 倍。不同連結的倍率相乘。",
        HelpDiminishing = "每一步將 數值 / 100 累加至 k。k 越大，結果越接近輸入值。",
        HelpOverride = "在套用範圍限制之前，以計算後的數值覆寫結果。",
        HelpMin = "取所有最小值中的最大者。",
        HelpMax = "取所有最大值中的最小者。",
        ExampleHeader = "<b>計算範例</b>  ·  僅此連結",
        ExampleTargetBaseFormat = "{0} 基礎值",
        ExampleOnlyTooltipFormat = "{0} · 僅用於範例",
        ExampleOverrideFormat = "將 {0} 覆寫為 {1}",
        ExampleClampedSuffixFormat = "  →  {0}  →  範圍限制",
        ErrorInvalidId = "ID 僅能包含英文字母（A–Z、a–z）、數字、底線、句點或連字號。",
        ErrorEmptyName = "請輸入顯示名稱。",
        ErrorDuplicateIdFormat = "屬性 ID「{0}」已存在。",
        ErrorPerPositive = "每單位必須大於 0。",
        ErrorDiminishingNegative = "遞減數值不能為負數。",
        ErrorFactorOne = "倍率 1 不會產生變化。請輸入其他倍率。",
        ErrorIntegerAmount = "整數屬性請輸入整數。倍率可按 0.01 的間隔輸入。",
        ErrorNonzeroAmount = "此運算需要輸入非零數值。",
        ErrorCycleFormat = "連結規則形成了循環參照（{0}）。",
        ErrorRegistryRequired = "資料來源必須提供至少包含一個屬性的已凍結登錄表。"
    };
}
