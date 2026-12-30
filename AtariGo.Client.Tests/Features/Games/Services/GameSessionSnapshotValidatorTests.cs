using AtariGo.Client.Features.Games.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GameSessionSnapshotValidatorTests
{
    private const long ExpectedGameId = 1;
    private const long DefaultSnapshotVersion = 1;
    private const int FirstCellIndex = 0;
    private const int SecondCellIndex = 1;
    private const int InvalidRow = -1;
    private const int InvalidChatLength = 0;
    private const string InvalidStoneColor = "Invalid";
    private const string GameField = "Game";
    private const string SizeField = "Size";
    private const string CountField = "Count";
    private const string DuplicateField = "Duplicate";
    private const string PositionField = "Position";
    private const string ColorField = "Color";
    private const string ChatField = "Chat";

    [TestMethod]
    public void IsValid_CompleteSnapshotForExpectedGame_ReturnsTrue()
    {
        GameSessionSnapshot snapshot = GameSessionTestData.Snapshot(DefaultSnapshotVersion);

        bool valid = GameSessionSnapshotValidator.IsValid(snapshot, ExpectedGameId);

        Assert.IsTrue(valid);
    }

    [TestMethod]
    [DataRow(GameField)]
    [DataRow(SizeField)]
    [DataRow(CountField)]
    [DataRow(DuplicateField)]
    [DataRow(PositionField)]
    [DataRow(ColorField)]
    [DataRow(ChatField)]
    public void IsValid_InvalidSnapshot_ReturnsFalse(string invalidField)
    {
        GameSessionSnapshot snapshot = CreateInvalidSnapshot(invalidField);

        bool valid = GameSessionSnapshotValidator.IsValid(snapshot, ExpectedGameId);

        Assert.IsFalse(valid);
    }

    private static GameSessionSnapshot CreateInvalidSnapshot(string field)
    {
        GameSessionSnapshot snapshot = GameSessionTestData.Snapshot(DefaultSnapshotVersion);
        switch (field)
        {
            case GameField:
                snapshot.GameId++;
                break;
            case SizeField:
                snapshot.BoardSize++;
                break;
            case CountField:
                snapshot.Cells.RemoveAt(FirstCellIndex);
                break;
            case DuplicateField:
                snapshot.Cells[SecondCellIndex] = snapshot.Cells[FirstCellIndex].Clone();
                break;
            case PositionField:
                snapshot.Cells[FirstCellIndex].Row = InvalidRow;
                break;
            case ColorField:
                snapshot.PlayerStoneColor = InvalidStoneColor;
                break;
            case ChatField:
                snapshot.MaximumChatMessageLength = InvalidChatLength;
                break;
        }
        return snapshot;
    }
}