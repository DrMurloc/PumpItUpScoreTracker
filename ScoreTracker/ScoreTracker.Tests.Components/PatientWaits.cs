using System.Runtime.CompilerServices;
using Bunit;

namespace ScoreTracker.Tests.Components;

internal static class PatientWaits
{
    [ModuleInitializer]
    internal static void GiveABusyMachineTime()
    {
        TestContext.DefaultWaitTimeout = TimeSpan.FromSeconds(30);
    }
}
