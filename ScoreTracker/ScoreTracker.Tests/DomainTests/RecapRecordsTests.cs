using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class RecapRecordsTests
{
    private static readonly IReadOnlyDictionary<Type, object> Samples = new Dictionary<Type, object>
    {
        [typeof(int)] = 7, [typeof(double)] = .25, [typeof(bool)] = true, [typeof(string)] = "BanYa",
        [typeof(Guid)] = Guid.Parse("11111111-1111-1111-1111-111111111111"), [typeof(DateOnly)] = new DateOnly(2026, 8, 1),
        [typeof(ChartType)] = ChartType.Double, [typeof(PhoenixLetterGrade)] = PhoenixLetterGrade.AAPlus,
        [typeof(PlaysSince)] = new PlaysSince(176, 7), [typeof(IReadOnlyList<int>)] = new[] { 812, -40 },
        [typeof(IReadOnlyList<bool>)] = new[] { false, true },
        [typeof(IReadOnlyList<DateOnly>)] = new[] { new DateOnly(2026, 7, 9) },
        [typeof(IReadOnlyList<SoFar>)] = new[] { new SoFar(new DateOnly(2026, 7, 9), 12) },
        [typeof(IReadOnlyList<HardestOfADay>)] = new[] { new HardestOfADay(new DateOnly(2026, 7, 9), 22) },
        [typeof(IReadOnlyList<SetDay>)] = new[] { new SetDay(8, 11, DayOfWeek.Saturday) }
    };

    public static TheoryData<Type> EveryRecordThatSaysWhichOneItIs =>
        new(typeof(RecapDeck).Assembly.GetTypes().Where(type => !type.IsAbstract && KindOf(type) != null));

    private static Type? KindOf(Type record)
    {
        return new[] { typeof(Proof), typeof(WhatHappened) }.FirstOrDefault(record.IsSubclassOf);
    }

    private static object Made(Type record)
    {
        var constructor = record.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .Single(c => c.GetParameters().FirstOrDefault()?.ParameterType != record);
        return constructor.Invoke(constructor.GetParameters()
            .Select(p => Samples[Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType]).ToArray());
    }

    [Theory]
    [MemberData(nameof(EveryRecordThatSaysWhichOneItIs))]
    public void ARecordComesBackAsTheOneItWas(Type record)
    {
        var saved = Made(record);
        var write = typeof(RecapJson).GetMethod(nameof(RecapJson.Write))!.MakeGenericMethod(KindOf(record)!);
        var read = typeof(RecapJson).GetMethod(nameof(RecapJson.Read))!.MakeGenericMethod(KindOf(record)!);

        var json = (string)write.Invoke(null, new[] { saved })!;
        var back = read.Invoke(null, new object[] { json })!;

        Assert.StartsWith($"{{\"is\":\"{record.Name}\"", json);
        Assert.IsType(record, back);
        Assert.Equal(json, write.Invoke(null, new[] { back }));
        Assert.All(record.GetProperties().Where(p => p.CanWrite && p.GetValue(saved) != null),
            p => Assert.NotNull(p.GetValue(back)));
    }

    [Fact]
    public void EveryBadgeButTheOneForNoOtherHasAProof()
    {
        var proofs = typeof(BadgeProof).GetNestedTypes().Where(type => type.IsSubclassOf(typeof(BadgeProof)))
            .Select(type => ((BadgeProof)Made(type)).Badge).ToArray();

        Assert.Equal(Enum.GetValues<Badge2026>().Except(new[] { Badge2026.NoneOfTheAbove }).Order(), proofs.Order());
    }

    [Fact]
    public void AnAchievementOnACardIsCalledWhatTheAchievementIsCalled()
    {
        var proofs = typeof(AchievementProof).GetNestedTypes().Where(type => type.IsSubclassOf(typeof(AchievementProof)) && !type.IsAbstract)
            .Select(type => type.Name).ToArray();

        Assert.Equal(38, proofs.Length);
        Assert.Empty(proofs.Except(Enum.GetNames<Achievement2026>()));
    }

    [Fact]
    public void EveryKindOfYearHasItsStory()
    {
        var kinds = typeof(WhatHappened).GetNestedTypes().Select(type => ((WhatHappened)Made(type)).Kind);

        Assert.Equal(Enum.GetValues<KindOfYear2026>().Order(), kinds.Distinct().Order());
    }
}
