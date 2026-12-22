using System.Reflection;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shell.Services;
using AtariGo.Client.Tests.Features.Games.Services;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shell.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GameScreenFactoryTests
{
    [TestMethod]
    public async Task CreatePublicGame_PreparedSession_TransfersOwnershipToBoardAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        Task running = context.Session.RunAsync(1, CancellationToken.None);
        GameScreenFactory factory = CreateFactory();
        ClientSessionContext player = new ClientSessionContext { IsGuest = true };
        PublicMatchNavigationContext navigationContext = CreatePublicContext(context);

        // Act
        using GameBoardViewModel gameBoard = factory.CreatePublicGame(player, navigationContext);
        gameBoard.Dispose();
        await running.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.IsTrue(stream.IsDisposed);
    }

    [TestMethod]
    public async Task CreatePublicGame_InvalidGameId_ReleasesPreparedSessionAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        Task running = context.Session.RunAsync(1, CancellationToken.None);
        GameScreenFactory factory = CreateFactory();
        ClientSessionContext player = new ClientSessionContext { IsGuest = true };
        PublicMatchNavigationContext navigationContext = CreatePublicContext(context);
        navigationContext.Game.GameId = 0;
        bool failedSessionReleased = false;

        // Act
        try
        {
            using GameBoardViewModel gameBoard = factory.CreatePublicGame(
                player, navigationContext);
        }
        catch (ArgumentOutOfRangeException)
        {
            await running.WaitAsync(TimeSpan.FromSeconds(5));
            failedSessionReleased = stream.IsDisposed;
        }

        // Assert
        Assert.IsTrue(failedSessionReleased);
    }

    private static GameScreenFactory CreateFactory()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        return new GameScreenFactory(navigation);
    }

    private static PublicMatchNavigationContext CreatePublicContext(
        GameplaySessionTestContext context)
    {
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 1,
            StoneColor = "Black",
            OpponentName = "White",
            CaptureGoal = 1
        };
        return new PublicMatchNavigationContext(game, true, "Black")
        {
            PreparedSession = context.Session
        };
    }
}
