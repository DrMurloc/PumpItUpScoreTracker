using Testcontainers.MsSql;

namespace ScoreTracker.Tests.Integration.Fixtures;

internal static class SqlServerContainer
{
    private const string Image = "mcr.microsoft.com/mssql/server:2025-CU11-GDR1-ubuntu-22.04";

    private const int Tries = 3;

    public static async Task<MsSqlContainer> StartAsync()
    {
        for (var attempt = 1;; attempt++)
        {
            var container = new MsSqlBuilder(Image).Build();
            try
            {
                await container.StartAsync();
                return container;
            }
            catch (Exception died) when (attempt < Tries)
            {
                Console.WriteLine($"SQL Server did not start, try {attempt} of {Tries}: {died}");
                await container.DisposeAsync();
            }
        }
    }
}
