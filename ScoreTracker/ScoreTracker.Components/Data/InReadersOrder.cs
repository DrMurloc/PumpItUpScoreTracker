using System.Globalization;

namespace ScoreTracker.Components;

internal sealed class InReadersOrder : IComparer<object?>
{
    public static readonly InReadersOrder Of = new();

    public int Compare(object? x, object? y) => x is string one && y is string other
        ? CultureInfo.CurrentCulture.CompareInfo.Compare(one, other, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering)
        : Comparer<object?>.Default.Compare(x, y);
}
