using System.ComponentModel;
using System.Data;
using System.Reflection;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models
{
    public sealed class ScoringConfiguration
    {
        private readonly DataTable _dataTable = new();

        public IDictionary<Guid, double>? ChartLevelSnapshot { get; set; }

        public IDictionary<DifficultyLevel, int> LevelRatings { get; set; } =
            DifficultyLevel.All.ToDictionary(l => l, l => l.BaseRating);

        public IDictionary<SongType, double> SongTypeModifiers { get; set; } = Enum
            .GetValues<SongType>()
            .ToDictionary(s => s, s => 1.0);

        public IDictionary<ChartType, double> ChartTypeModifiers { get; set; } = new Dictionary<ChartType, double>
        {
            { ChartType.Single, 1.0 },
            { ChartType.Double, 1.0 },
            { ChartType.CoOp, 1.0 },
            { ChartType.SinglePerformance, 0.0 },
            { ChartType.DoublePerformance, 0.0 },
            { ChartType.HalfDouble, 0.0 }
        };

        public IDictionary<PhoenixLetterGrade, double> LetterGradeModifiers { get; set; } =
            Enum.GetValues<PhoenixLetterGrade>().ToDictionary(l => l, l => l.GetModifier());

        public IDictionary<PhoenixPlate, double> PlateModifiers { get; set; } = Enum.GetValues<PhoenixPlate>()
            .ToDictionary(p => p, p => 1.0);

        public IDictionary<PhoenixLetterGrade, double>? SinglesLetterGradeModifiers { get; set; }

        public IDictionary<PhoenixPlate, double>? SinglesPlateModifiers { get; set; }

        public double PgLetterGradeModifier { get; set; } = PhoenixLetterGrade.SSSPlus.GetModifier();

        public double CoOpBaseRating { get; set; } = 2000;

        public double LetterGradeModifierFor(PhoenixLetterGrade grade, ChartType chartType)
        {
            return chartType == ChartType.Single && SinglesLetterGradeModifiers != null &&
                   SinglesLetterGradeModifiers.TryGetValue(grade, out var singles)
                ? singles
                : LetterGradeModifiers[grade];
        }

        public double PlateModifierFor(PhoenixPlate plate, ChartType chartType)
        {
            return chartType == ChartType.Single && SinglesPlateModifiers != null &&
                   SinglesPlateModifiers.TryGetValue(plate, out var singles)
                ? singles
                : PlateModifiers[plate];
        }

        public MixEnum Mix { get; set; } = MixEnum.Phoenix;

        public bool ZeroBelowLevelTen { get; set; }

        public bool SinglesLevelBump { get; set; }
        public int MinimumScore { get; set; } = 0;
        public IDictionary<Guid, double> ChartModifiers { get; set; } = new Dictionary<Guid, double>();
        public double StageBreakModifier { get; set; } = 1.0;
        public string CustomAlgorithm { get; set; } = string.Empty;
        public CalculationType Formula { get; set; } = CalculationType.Default;
        public bool AdjustToTime { get; set; } = true;
        public bool ContinuousLetterGradeScale { get; set; } = false;
        private static readonly TimeSpan BaseAverageTime = TimeSpan.FromMinutes(2);

        public double GetScorelessScore(Chart chart, bool includeLevelOverride = true)
        {
            return GetScorelessScore(chart.Id, chart.Level, chart.Type, chart.Song.Type, chart.Song.Duration,
                includeLevelOverride);
        }

        private double GetBaseRating(Guid chartId, ChartType chartType, DifficultyLevel level,
            bool includeLevelOverride)
        {
            double rating = chartType == ChartType.CoOp ? CoOpBaseRating : LevelRatings[level];
            if (chartType == ChartType.CoOp || ChartLevelSnapshot == null || !includeLevelOverride ||
                !ChartLevelSnapshot.TryGetValue(chartId, out var levelOverride) || level >= 29) return rating;

            var min = DifficultyLevel.From((int)Math.Floor(levelOverride));
            var max = DifficultyLevel.From((int)Math.Ceiling(levelOverride));
            rating = LevelRatings[min] +
                     (LevelRatings[max] - LevelRatings[min]) * (levelOverride - .5 - (int)min);

            return rating;
        }

        private double GetScorelessScore(Guid chartId, DifficultyLevel level, ChartType chartType, SongType songType,
            TimeSpan duration, bool includeLevelOverride)
        {
            var rating = GetBaseRating(chartId, chartType, level, includeLevelOverride);
            var result = rating
                         * ChartTypeModifiers[chartType]
                         * SongTypeModifiers[songType];
            if (ChartModifiers.TryGetValue(chartId, out var cMod)) result *= cMod;
            if (AdjustToTime) result *= duration / BaseAverageTime;

            return result;
        }

        public double GetScore(ChartType type, DifficultyLevel level, PhoenixScore score,
            bool includeLevelOverride = true)
        {
            return GetScore(Guid.Empty, level, type, SongType.Arcade, BaseAverageTime, false, score,
                PhoenixPlate.SuperbGame, includeLevelOverride);
        }

        public double GetScore(DifficultyLevel level, PhoenixScore score, bool includeLevelOverride = true)
        {
            return GetScore(Guid.Empty, level, ChartType.Single, SongType.Arcade, BaseAverageTime, false, score,
                PhoenixPlate.SuperbGame, includeLevelOverride);
        }

        public double GetScore(ChartType type, DifficultyLevel level, PhoenixScore score, PhoenixPlate plate,
            bool isBroken = false, bool includeLevelOverride = true)
        {
            return GetScore(Guid.Empty, level, type, SongType.Arcade, BaseAverageTime, isBroken, score, plate,
                includeLevelOverride);
        }

        private double GetScore(Guid chartId, DifficultyLevel level, ChartType chartType, SongType songType,
            TimeSpan duration, bool isBroken, PhoenixScore score, PhoenixPlate plate, bool includeLevelOverride)
        {
            if (score < MinimumScore) return 0;
            var letterGradeModifier = LetterGradeModifierFor(score, chartType);

            switch (Formula)
            {
                case CalculationType.Default:
                {
                    var result = GetScorelessScore(chartId, level, chartType, songType, duration, includeLevelOverride);
                    result *=
                        letterGradeModifier
                        * PlateModifierFor(plate, chartType);
                    if (ChartModifiers.TryGetValue(chartId, out var chartModifier)) result *= chartModifier;
                    if (isBroken) result *= StageBreakModifier;

                    return result;
                }
                case CalculationType.Avalanche:
                {
                    var result = GetScorelessScore(chartId, level, chartType, songType, duration, includeLevelOverride);
                    result *= PlateModifierFor(plate, chartType);
                    var scoreModifier = letterGradeModifier;
                    if (isBroken) scoreModifier -= StageBreakModifier;
                    return result * scoreModifier;
                }
                case CalculationType.GradePlusPlate:
                {
                    if (ZeroBelowLevelTen && chartType != ChartType.CoOp && (int)level < 10) return 0;
                    var result = GetScorelessScore(chartId, level, chartType, songType, duration,
                        includeLevelOverride);
                    if (SinglesLevelBump && chartType == ChartType.Single && result > 0)
                        result += (int)level + 1 > 24 ? 10 : 5;
                    result *= letterGradeModifier + PlateModifierFor(plate, chartType);
                    if (isBroken) result *= StageBreakModifier;

                    return result;
                }
                case CalculationType.Custom:
                default:
                {
                    var levelModifier = LevelRatings[level];
                    var chartTypeModifier = ChartTypeModifiers[chartType];
                    var songTypeModifier = SongTypeModifiers[songType];
                    var timeModifier = duration / BaseAverageTime;
                    var scoreModifier = letterGradeModifier;
                    var plateModifier = PlateModifierFor(plate, chartType);
                    var chartModifier = ChartModifiers.TryGetValue(chartId, out var chartModResult)
                        ? chartModResult
                        : 1.0;
                    var brokenModifier = isBroken ? StageBreakModifier : 1.0;
                    var formula = CustomAlgorithm.Replace("LVL", levelModifier.ToString())
                        .Replace("CTYP", chartTypeModifier.ToString())
                        .Replace("STYP", songTypeModifier.ToString())
                        .Replace("TIME", timeModifier.ToString())
                        .Replace("SCOR", score.ToString())
                        .Replace("PLAT", plateModifier.ToString())
                        .Replace("CHRT", chartModifier.ToString())
                        .Replace("LTTR", scoreModifier.ToString())
                        .Replace("BRKN", brokenModifier.ToString());
                    var result = _dataTable.Compute(formula, "");
                    switch (result)
                    {
                        case int intResult:
                            return intResult;
                        case double doubleResult:
                            return doubleResult;
                        case decimal decimalResult:
                            return (double)decimalResult;
                        default:
                            return (double)result;
                    }

                    break;
                }
            }
        }

        public double GetScore(Chart chart, PhoenixScore score, PhoenixPlate plate, bool isBroken,
            bool includeLevelOverride = true)
        {
            return GetScore(chart.Id, chart.Level, chart.Type, chart.Song.Type, chart.Song.Duration, isBroken, score,
                plate, includeLevelOverride);
        }

        private double LetterGradeModifierFor(PhoenixScore score, ChartType chartType)
        {
            var letterGrade = score.LetterGradeFor(Mix);
            var letterGradeModifier = LetterGradeModifierFor(letterGrade, chartType);
            if (ContinuousLetterGradeScale && score != 1000000)
            {
                double nextModifier;
                PhoenixScore nextThreshold;
                if (letterGrade != PhoenixLetterGrade.SSSPlus)
                {
                    var nextGrade = letterGrade + 1;
                    nextModifier = LetterGradeModifierFor(nextGrade, chartType);
                    nextThreshold = nextGrade.GetMinimumScoreFor(Mix);
                }
                else
                {
                    nextModifier = PgLetterGradeModifier;
                    nextThreshold = 1000000;
                }

                var threshold = letterGrade.GetMinimumScoreFor(Mix);
                var modifier = LetterGradeModifierFor(letterGrade, chartType);
                letterGradeModifier =
                    modifier + (nextModifier - modifier) * (score - threshold) / (nextThreshold - threshold);
            }
            else if (score == 1000000)
            {
                letterGradeModifier = PgLetterGradeModifier;
            }

            return letterGradeModifier;
        }

        public ScoreContribution Decompose(Chart chart, PhoenixScore score, PhoenixPlate plate,
            bool isBroken, bool includeLevelOverride = true)
        {
            if (score < MinimumScore) return default;

            var grade = LetterGradeModifierFor(score, chart.Type);
            var breakModifier = isBroken ? StageBreakModifier : 1.0;
            var plateModifier = PlateModifierFor(plate, chart.Type);

            switch (Formula)
            {
                case CalculationType.Default:
                {
                    var unit = GetScorelessScore(chart, includeLevelOverride) * breakModifier;
                    if (ChartModifiers.TryGetValue(chart.Id, out var chartModifier)) unit *= chartModifier;
                    return new ScoreContribution(unit, unit * (grade - 1), unit * grade * (plateModifier - 1));
                }
                case CalculationType.GradePlusPlate:
                {
                    if (ZeroBelowLevelTen && chart.Type != ChartType.CoOp && (int)chart.Level < 10)
                        return default;
                    var scoreless = GetScorelessScore(chart, includeLevelOverride);
                    if (SinglesLevelBump && chart.Type == ChartType.Single && scoreless > 0)
                        scoreless += (int)chart.Level + 1 > 24 ? 10 : 5;
                    var unit = scoreless * breakModifier;
                    return new ScoreContribution(unit, unit * (grade - 1), unit * plateModifier);
                }
                default:
                    throw new NotSupportedException(
                        $"{Formula} has no level/grade/plate decomposition");
            }
        }

        public double PlateHeadroom(Chart chart, PhoenixScore score, PhoenixPlate plate, bool isBroken = false,
            bool includeLevelOverride = true)
        {
            var best = PlateModifiers.Keys.MaxBy(p => PlateModifierFor(p, chart.Type));
            return Math.Max(0,
                GetScore(chart, score, best, isBroken, includeLevelOverride)
                - GetScore(chart, score, plate, isBroken, includeLevelOverride));
        }

        public enum CalculationType
        {
            [Description("All Modifiers Multiplied")]
            Default,

            [Description("All Modifiers Multiplied * (LetterModifier - BrokenModifier)")]
            Avalanche,
            Custom,

            [Description("Base * (LetterModifier + PlateModifier)")]
            GradePlusPlate
        }

        public static double CalculateFungScore(DifficultyLevel level, PhoenixScore score, ChartType? type = null)
        {
            var result = level + (score - 965000.0) / 17500.0;
            if (type == ChartType.Single && level >= 20) result *= Math.Pow(1.008, level - 19);
            return result;
        }

        public static ScoringConfiguration PumbilityScoring(MixEnum mix, bool includeCoOp)
        {
            return mix switch
            {
                MixEnum.Phoenix => PhoenixPumbilityScoring(includeCoOp),
                MixEnum.Phoenix2 => Phoenix2PumbilityScoring(includeCoOp),
                MixEnum.Rise => RisePumbilityScoring(includeCoOp),
                MixEnum.RiseArcade => Phoenix2PumbilityScoring(includeCoOp),
                _ => throw new ArgumentOutOfRangeException(nameof(mix), mix,
                    "No PUMBILITY formula exists for this mix")
            };
        }

        public static PhoenixPlate ExpectedPlateForScore(PhoenixScore score)
        {
            return (int)score switch
            {
                >= 1_000_000 => PhoenixPlate.PerfectGame,
                >= 996_000 => PhoenixPlate.UltimateGame,
                >= 972_000 => PhoenixPlate.MarvelousGame,
                >= 964_000 => PhoenixPlate.TalentedGame,
                _ => PhoenixPlate.FairGame
            };
        }

        private static ScoringConfiguration PhoenixPumbilityScoring(bool includeCoOp)
        {
            var config = new ScoringConfiguration
            {
                AdjustToTime = false,
                StageBreakModifier = 0.0
            };
            config.ChartTypeModifiers[ChartType.CoOp] = includeCoOp ? 1 : 0;
            return config;
        }

        public static int Phoenix2BaseRating(DifficultyLevel level)
        {
            return 130 + 5 * (int)level + 5 * Math.Max(0, (int)level - 24);
        }

        public static int Phoenix2PricedBase(ChartType type, DifficultyLevel level)
        {
            var baseRating = Phoenix2BaseRating(level);
            return type == ChartType.Single ? baseRating + ((int)level + 1 > 24 ? 10 : 5) : baseRating;
        }

        private static ScoringConfiguration Phoenix2PumbilityScoring(bool includeCoOp)
        {
            var config = new ScoringConfiguration
            {
                Mix = MixEnum.Phoenix2,
                ZeroBelowLevelTen = true,
                SinglesLevelBump = true,
                Formula = CalculationType.GradePlusPlate,
                AdjustToTime = false,
                StageBreakModifier = 0.0,
                PgLetterGradeModifier = 1.50,
                LevelRatings = DifficultyLevel.All.ToDictionary(l => l, Phoenix2BaseRating),
                CoOpBaseRating = 80
            };
            config.ChartTypeModifiers[ChartType.CoOp] = includeCoOp ? 1.0 : 0.0;

            config.LetterGradeModifiers[PhoenixLetterGrade.SSSPlus] = 1.50;
            config.LetterGradeModifiers[PhoenixLetterGrade.SSS] = 1.49;
            config.LetterGradeModifiers[PhoenixLetterGrade.SSPlus] = 1.48;
            config.LetterGradeModifiers[PhoenixLetterGrade.SS] = 1.47;
            config.LetterGradeModifiers[PhoenixLetterGrade.SPlus] = 1.46;
            config.LetterGradeModifiers[PhoenixLetterGrade.S] = 1.45;
            config.LetterGradeModifiers[PhoenixLetterGrade.AAAPlus] = 1.43;
            config.LetterGradeModifiers[PhoenixLetterGrade.AAA] = 1.41;
            config.LetterGradeModifiers[PhoenixLetterGrade.AAPlus] = 1.39;
            config.LetterGradeModifiers[PhoenixLetterGrade.AA] = 1.37;
            config.LetterGradeModifiers[PhoenixLetterGrade.APlus] = 1.35;
            config.LetterGradeModifiers[PhoenixLetterGrade.A] = 1.30;
            config.LetterGradeModifiers[PhoenixLetterGrade.B] = 1.25;
            config.LetterGradeModifiers[PhoenixLetterGrade.C] = 1.20;
            config.LetterGradeModifiers[PhoenixLetterGrade.D] = 1.10;
            config.LetterGradeModifiers[PhoenixLetterGrade.F] = 1.00;

            config.SinglesLetterGradeModifiers = new Dictionary<PhoenixLetterGrade, double>
            {
                [PhoenixLetterGrade.AA] = 1.36,
                [PhoenixLetterGrade.APlus] = 1.33,
                [PhoenixLetterGrade.A] = 1.28,
                [PhoenixLetterGrade.B] = 1.20,
                [PhoenixLetterGrade.C] = 1.10,
                [PhoenixLetterGrade.D] = 1.00,
                [PhoenixLetterGrade.F] = 0.90
            };

            config.PlateModifiers[PhoenixPlate.RoughGame] = 0.000;
            config.PlateModifiers[PhoenixPlate.FairGame] = 0.002;
            config.PlateModifiers[PhoenixPlate.TalentedGame] = 0.004;
            config.PlateModifiers[PhoenixPlate.MarvelousGame] = 0.006;
            config.PlateModifiers[PhoenixPlate.SuperbGame] = 0.008;
            config.PlateModifiers[PhoenixPlate.ExtremeGame] = 0.012;
            config.PlateModifiers[PhoenixPlate.UltimateGame] = 0.016;
            config.PlateModifiers[PhoenixPlate.PerfectGame] = 0.020;

            config.SinglesPlateModifiers = new Dictionary<PhoenixPlate, double>
            {
                [PhoenixPlate.ExtremeGame] = 0.014,
                [PhoenixPlate.UltimateGame] = 0.017
            };
            return config;
        }

        private static ScoringConfiguration RisePumbilityScoring(bool includeCoOp)
        {
            var config = Phoenix2PumbilityScoring(includeCoOp);
            config.ChartTypeModifiers[ChartType.HalfDouble] = 1.0;
            return config;
        }

        public static ScoringConfiguration PumbilityPlus => CreateScoring();

        private static ScoringConfiguration CreateScoring()
        {
            var result = new ScoringConfiguration
            {
                ContinuousLetterGradeScale = true
            };
            result.LetterGradeModifiers[PhoenixLetterGrade.AAA] = 1.0;
            result.LetterGradeModifiers[PhoenixLetterGrade.AAPlus] = .9;
            result.LetterGradeModifiers[PhoenixLetterGrade.AA] = .75;
            result.LetterGradeModifiers[PhoenixLetterGrade.APlus] = .50;
            result.LetterGradeModifiers[PhoenixLetterGrade.A] = 0;
            result.LetterGradeModifiers[PhoenixLetterGrade.B] = 0;
            result.LetterGradeModifiers[PhoenixLetterGrade.C] = 0;
            result.LetterGradeModifiers[PhoenixLetterGrade.D] = 0;
            result.LetterGradeModifiers[PhoenixLetterGrade.F] = 0;
            result.ChartTypeModifiers[ChartType.CoOp] = 1.0;
            result.AdjustToTime = false;
            result.PgLetterGradeModifier = 1.6;
            result.LevelRatings[1] = 10;
            result.LevelRatings[2] = 20;
            result.LevelRatings[3] = 30;
            result.LevelRatings[4] = 40;
            result.LevelRatings[5] = 50;
            result.LevelRatings[6] = 60;
            result.LevelRatings[7] = 70;
            result.LevelRatings[8] = 80;
            result.LevelRatings[9] = 90;
            return result;
        }
    }
}

public static class ScoringConfigHelpers
{
    public static string GetDescription(this ScoringConfiguration.CalculationType enumValue)
    {
        return typeof(ScoringConfiguration.CalculationType).GetField(enumValue.ToString())
            ?.GetCustomAttribute<DescriptionAttribute>()
            ?.Description ?? string.Empty;
    }
}