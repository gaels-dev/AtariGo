using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Moderation.Support;

internal static class ModerationTestData
{
    public const int ReporterTurnOrder = 1;
    private const int TargetTurnOrder = 2;
    private const int DefaultCaptureGoal = 1;
    private const int GameTimeSeconds = 600;
    private const int TurnTimeSeconds = 30;

    public static async Task<(User Target, List<User> Reporters, List<Game> Games)> SeedAsync(
        AtariGoDbContext context, int reporterCount)
    {
        DateTime now = DateTime.UtcNow;
        User target = new User
        {
            UserName = "Target", Email = "target@example.test",
            State = DatabaseValues.AccountStates.Active, RegistrationDate = now
        };
        List<User> reporters = new List<User>();
        List<Game> games = new List<Game>();
        for (int index = 0; index < reporterCount; index++)
        {
            User reporter = new User
            {
                UserName = "Reporter" + index,
                Email = "reporter" + index + "@example.test",
                State = DatabaseValues.AccountStates.Active, RegistrationDate = now
            };
            reporters.Add(reporter);
            games.Add(CreateReportableGame(reporter, target));
        }
        context.Games.AddRange(games);
        await context.SaveChangesAsync();
        return (target, reporters, games);
    }

    public static Game CreateReportableGame(User reporter, User target)
    {
        DateTime now = DateTime.UtcNow;
        Game game = new Game
        {
            GameConfiguration = new GameConfiguration
            {
                CaptureGoal = DefaultCaptureGoal, GameTimeSeconds = GameTimeSeconds,
                TurnTimeSeconds = TurnTimeSeconds
            },
            GameType = DatabaseValues.GameTypes.Public,
            State = DatabaseValues.GameStates.InProgress, StartedAt = now
        };
        game.GamePlayers.Add(new GamePlayer
        {
            User = reporter, StoneColor = DatabaseValues.StoneColors.Black,
            TurnOrder = ReporterTurnOrder,
            Result = "Pending", JoinedAt = now
        });
        game.GamePlayers.Add(new GamePlayer
        {
            User = target, StoneColor = DatabaseValues.StoneColors.White,
            TurnOrder = TargetTurnOrder,
            Result = "Pending", JoinedAt = now
        });
        return game;
    }
}
