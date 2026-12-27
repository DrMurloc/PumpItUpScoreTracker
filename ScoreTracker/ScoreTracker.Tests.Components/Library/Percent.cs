using System.Globalization;
using AngleSharp.Dom;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

internal static class Percent
{
    public static double Of(IElement element, string variable)
    {
        var value = element.GetAttribute("style")!.Split(';').Single(each => each.StartsWith($"{variable}:", StringComparison.Ordinal))[(variable.Length + 1)..];
        Assert.EndsWith("%", value);
        return double.Parse(value[..^1], CultureInfo.InvariantCulture);
    }
}
