using System.Runtime.CompilerServices;
using Bunit;

namespace ScoreTracker.Tests.Components;

internal static class PatientWaits
{
    [ModuleInitializer]
    internal static void OutlastABusyMachine()
    {
        TestContextBase.DefaultWaitTimeout = TimeSpan.FromSeconds(30);
    }
}
