using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Tests.ArchitectureTests;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class EventsTests
{
    private const string Script = "ScoreTracker/ScoreTracker.Components/wwwroot/piu.js";

    private static readonly IReadOnlyList<EventHandlerAttribute> Events = typeof(EventHandlers).GetCustomAttributes<EventHandlerAttribute>().ToArray();

    [Fact]
    public void TheScriptRegistersEveryEventAComponentCanHear()
    {
        var registered = Regex.Match(SourceTree.ReadAllText(Script), @"const EVENTS = \[(?<names>[^\]]*)\]").Groups["names"].Value;

        Assert.Equal(Events.Select(e => e.AttributeName["on".Length..]).Order(), registered.Split(',').Select(name => name.Trim(' ', '\'')).Order());
    }

    [Fact]
    public void WhatAnEventBringsHasATypeAndAComponentCanKeepItToItself()
    {
        Assert.All(Events, e =>
        {
            Assert.NotEqual(typeof(EventArgs), e.EventArgsType);
            Assert.NotEmpty(e.EventArgsType.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly));
            Assert.True(e.EnableStopPropagation && e.EnablePreventDefault, $"{e.AttributeName}: Razor leaves @{e.AttributeName}:stopPropagation in the page as it is unless both are on");
        });
    }
}
