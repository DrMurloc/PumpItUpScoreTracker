using System.Globalization;

namespace ScoreTracker.Components;

internal sealed class InReadersOrder : IComparer<object?>
{
    public static readonly InReadersOrder Of = new();

    public static object? KeyOf(object? value) => value switch
    {
        null or double.NaN => null,
        IComparable and not string => value,
        _ => value.ToString() is { Length: > 0 } words ? words : null
    };

    public int Compare(object? x, object? y) => x is string one && y is string other
        ? CultureInfo.CurrentCulture.CompareInfo.Compare(one, other, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering)
        : Comparer<object?>.Default.Compare(x, y);
}
