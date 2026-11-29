using System.Globalization;

namespace AtariGo.GameLogic.Models;

public sealed record GameState
{
    public const int BoardSize = 9;
    private const int CenterCoordinate = BoardSize / 2;

    public GameState()
    {
        Board = CreateInitialBoard();
        PositionHistory = [EncodeBoard(Board)];
    }

    public StoneColor[] Board { get; init; }
    public StoneColor CurrentTurn { get; init; } = StoneColor.Black;
    public int BlackCaptures
    {
        get; init;
    }
    public int WhiteCaptures
    {
        get; init;
    }
    public int CaptureGoal { get; init; } = 1;
    public int TurnNumber { get; init; } = 1;
    public StoneColor Winner
    {
        get; init;
    }
    public BoardPosition? LastMove
    {
        get; init;
    }
    public string[] PositionHistory { get; init; }

    internal static string EncodeBoard(StoneColor[] board)
    {
        return string.Concat(board.Select(stone => ((int)stone).ToString(
            CultureInfo.InvariantCulture)));
    }

    private static StoneColor[] CreateInitialBoard()
    {
        StoneColor[] board = new StoneColor[BoardSize * BoardSize];
        int upperRow = CenterCoordinate - 1;
        int rightColumn = CenterCoordinate + 1;
        board[CenterCoordinate * BoardSize + CenterCoordinate] = StoneColor.Black;
        board[upperRow * BoardSize + CenterCoordinate] = StoneColor.White;
        board[CenterCoordinate * BoardSize + rightColumn] = StoneColor.White;
        board[upperRow * BoardSize + rightColumn] = StoneColor.Black;
        return board;
    }
}
