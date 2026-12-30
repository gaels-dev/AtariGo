using System.Diagnostics;
using System.IO;

using AtariGo.Client.Shared.Services.Diagnostics;

namespace AtariGo.Client.Tests.Features.Games.Services;

[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public sealed class GameplaySessionLoggingTests
{
    private const int CloseTimeoutSeconds = 5;
    private const string GracefulCloseMessage = "Game session closed gracefully.";
    private const string GameIdMarker = "GameId";

    [TestMethod]
    public async Task CloseAsync_GracefulClose_LogsGracefulMessageAsync()
    {
        string log = await CaptureGracefulCloseLogAsync();

        StringAssert.Contains(log, GracefulCloseMessage);
    }

    [TestMethod]
    public async Task CloseAsync_GracefulClose_OmitsGameIdFromLogAsync()
    {
        string log = await CaptureGracefulCloseLogAsync();

        Assert.IsFalse(log.Contains(GameIdMarker, StringComparison.Ordinal));
    }

    private static async Task<string> CaptureGracefulCloseLogAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        string path = Path.GetTempFileName();
        using ClientFileTraceListener listener = new ClientFileTraceListener(path);
        Trace.Listeners.Add(listener);
        try
        {
            await context.Session.CloseAsync(CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(CloseTimeoutSeconds));
            listener.Close();
            return File.ReadAllText(path);
        }
        finally
        {
            Trace.Listeners.Remove(listener);
            listener.Close();
            File.Delete(path);
        }
    }
}
