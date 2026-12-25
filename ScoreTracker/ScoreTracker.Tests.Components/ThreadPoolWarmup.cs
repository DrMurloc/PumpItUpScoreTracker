using System.Runtime.CompilerServices;
using Bunit;

namespace ScoreTracker.Tests.Components;

internal static class ThreadPoolWarmup
{
    [ModuleInitializer]
    internal static void RaiseTheWorkerFloor()
    {
        ThreadPool.GetMinThreads(out _, out var completionPorts);
        ThreadPool.SetMinThreads(Math.Max(Environment.ProcessorCount * 4, 64), completionPorts);
    }

    [ModuleInitializer]
    internal static void LetAWaitOutlastABusyRenderer()
    {
        TestContext.DefaultWaitTimeout = TimeSpan.FromSeconds(15);
    }
}
