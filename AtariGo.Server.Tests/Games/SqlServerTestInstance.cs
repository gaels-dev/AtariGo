using System.Diagnostics;

namespace AtariGo.Server.Tests.Games;

internal static class SqlServerTestInstance
{
    private const string InstanceName = "AtariGoTests";

    private static readonly Lazy<Task> startup = new Lazy<Task>(InitializeAsync);

    public static Task EnsureStartedAsync()
    {
        return startup.Value;
    }

    private static async Task InitializeAsync()
    {
        await RunAsync("create");
        await RunAsync("start");
    }

    private static async Task RunAsync(string operation)
    {
        var start = new ProcessStartInfo("SqlLocalDB")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add(operation);
        start.ArgumentList.Add(InstanceName);
        using Process process = Process.Start(start)
            ?? throw new InvalidOperationException("SQL Server test setup could not start.");
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        await process.WaitForExitAsync(timeout.Token);
        string details = await output + await error;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException("SQL Server test setup failed: " + details);
        }
    }
}
