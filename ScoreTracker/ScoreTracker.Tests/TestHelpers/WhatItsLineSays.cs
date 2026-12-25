using System.Linq;
using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Tests.TestHelpers;

internal static class WhatItsLineSays
{
    public static T LineAlone<T>(this T door) where T : MoreDoor
    {
        var constructor = typeof(T).GetConstructors().Single(c => c.GetParameters().First().ParameterType != typeof(T));
        return (T)constructor.Invoke(constructor.GetParameters().Select(p => typeof(T).GetProperty(p.Name!)!.GetValue(door)).ToArray());
    }
}
