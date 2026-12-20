namespace ScoreTracker.Catalog.Domain;

internal static class PiuCenterMetrics
{
    public const string Source = "PiuCenter";

    public const string DataVersion = "data_version";
    public const string Nps = "nps";

    public const string TapRows = "tap_rows";
    public const string HoldRows = "hold_rows";
    public const string HoldTicks = "hold_ticks";
    public const string SustainTime = "sustain_time";
    public const string TimeUnderTension = "time_under_tension";
    public const string DifficultyPrediction = "difficulty_prediction";

    public const string Top3Prefix = "top3:";
    public const string BadgeFractionPrefix = "badge_fraction:";
    public const string LastSegmentPrefix = "last_segment_badge:";
    public const string LastSegmentIsPeak = "last_segment_is_peak";
    public const string PracticeRankPrefix = "practice_rank:";
    public const string RarePrefix = "rare:";

    public const string CruxLevel = "crux_level";
    public const string CruxPeakiness = "crux_peakiness";
    public const string CruxPosition = "crux_position";
    public const string CruxDuration = "crux_duration";
    public const string CruxEnps = "crux_enps";
    public const string CruxBadgePrefix = "crux_badge:";

    public const string PadShareMid4 = "pad_share_mid4";
    public const string PadShareMid6 = "pad_share_mid6";
    public const string StanceDiagonal = "stance_diagonal";
    public const string StanceSideOn = "stance_side_on";
    public const string StanceCrossed = "stance_crossed";
    public const string BracketRowShare = "bracket_row_share";

    public const string RepeatedPanelShare = "repeated_panel_share";

    public const string ChartSpan = "chart_span";

    public const string HoldShare = "hold_share";

    public const string PackIsPhoenix = "pack_is_phoenix";
}
