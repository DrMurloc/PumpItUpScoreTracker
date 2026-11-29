using System.Runtime.CompilerServices;

namespace ScoreTracker.Tests.Components;

internal static class ThreadPoolWarmup
{
    [ModuleInitializer]
    internal static void RaiseTheWorkerFloor()
    {
        ThreadPool.GetMinThreads(out _, out var completionPorts);
        ThreadPool.SetMinThreads(Math.Max(Environment.ProcessorCount * 4, 64), completionPorts);
    }
}
