using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.ChartIntelligence.Domain;

internal readonly record struct PooledChart(int Level, PhoenixLetterGrade Grade, ScoreContribution Parts);

internal sealed class PumbilityPoolCompositionBuilder
{
    private readonly Dictionary<string, Accumulator> _bands;
    private readonly MixEnum _mix;
    private int _pools;

    public PumbilityPoolCompositionBuilder(MixEnum mix)
    {
        _mix = mix;
        _bands = PumbilityPoolBands.For(mix).ToDictionary(b => b.Key, b => new Accumulator(b));
    }

    public void Add(IReadOnlyCollection<PooledChart> charts)
    {
        var total = charts.Sum(c => c.Parts.Base + c.Parts.FromGrade + c.Parts.FromPlate);
        var band = PumbilityPoolBands.BandFor(_mix, total);
        if (band == null) return;
        _pools++;
        _bands[band.Key].Add(charts);
    }

    public PumbilityPoolCompositionRecord Build(DateTimeOffset computedAt)
    {
        return new PumbilityPoolCompositionRecord(_mix, computedAt, _pools,
            PumbilityPoolBands.For(_mix).Select(b => _bands[b.Key].ToRecord()).ToArray());
    }

    private sealed class Accumulator
    {
        private readonly PumbilityPoolBand _band;
        private readonly Dictionary<PhoenixLetterGrade, int> _grades = new();
        private int _charts;
        private double _levelPart;
        private double _levelSum;
        private double _platePart;
        private int _players;
        private double _scorePart;

        public Accumulator(PumbilityPoolBand band)
        {
            _band = band;
        }

        public void Add(IReadOnlyCollection<PooledChart> charts)
        {
            _players++;
            foreach (var chart in charts)
            {
                _charts++;
                _levelSum += chart.Level;
                _levelPart += chart.Parts.Base;
                _scorePart += chart.Parts.FromGrade;
                _platePart += chart.Parts.FromPlate;
                _grades[chart.Grade] = _grades.GetValueOrDefault(chart.Grade) + 1;
            }
        }

        public PumbilityPoolBandRecord ToRecord()
        {
            return new PumbilityPoolBandRecord(_band.Key, _band.Title, _band.Floor, _band.Ceiling, _players, _charts,
                _levelSum, _levelPart, _scorePart, _platePart,
                new Dictionary<PhoenixLetterGrade, int>(_grades));
        }
    }
}
