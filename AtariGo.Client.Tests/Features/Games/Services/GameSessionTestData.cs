using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

internal static class GameSessionTestData
{
    private const long DefaultGameId = 1;
    private const int BoardSize = 9;
    private const int CaptureGoal = 1;
    private const int TurnTimeSeconds = 30;
    private const int RemainingTimeMilliseconds = 30000;
    private const int MaxChatMessageLength = 100;
    private const int InitialRowTop = 3;
    private const int InitialRowBottom = 4;
    private const int InitialColumnLeft = 4;
    private const int InitialColumnRight = 5;
    private const string BlackName = "Black";
    private const string WhiteName = "White";
    private const string InProgressStatus = "InProgress";

    public static GameSessionSnapshot Snapshot(long version)
    {
        GameSessionSnapshot snapshot = new GameSessionSnapshot
        {
            GameId = DefaultGameId,
            BoardSize = BoardSize,
            CaptureGoal = CaptureGoal,
            TurnTimeSeconds = TurnTimeSeconds,
            PlayerName = BlackName,
            OpponentName = WhiteName,
            PlayerStoneColor = BlackName,
            OpponentStoneColor = WhiteName,
            OpponentConnected = true,
            MaximumChatMessageLength = MaxChatMessageLength,
            Status = InProgressStatus,
            Version = version,
            CurrentTurn = GameStoneState.Black,
            BlackRemainingMilliseconds = RemainingTimeMilliseconds,
            WhiteRemainingMilliseconds = RemainingTimeMilliseconds
        };
        for (int row = 0; row < snapshot.BoardSize; row++)
        {
            for (int column = 0; column < snapshot.BoardSize; column++)
            {
                snapshot.Cells.Add(new GameBoardCell
                {
                    Row = row,
                    Column = column,
                    Stone = GameStoneState.Empty
                });
            }
        }
        snapshot.Cells[CellIndex(InitialRowTop, InitialColumnLeft)].Stone = GameStoneState.White;
        snapshot.Cells[CellIndex(InitialRowTop, InitialColumnRight)].Stone = GameStoneState.Black;
        snapshot.Cells[CellIndex(InitialRowBottom, InitialColumnLeft)].Stone =
            GameStoneState.Black;
        snapshot.Cells[CellIndex(InitialRowBottom, InitialColumnRight)].Stone =
            GameStoneState.White;
        return snapshot;
    }

    private static int CellIndex(int row, int column)
    {
        return (row * BoardSize) + column;
    }
}