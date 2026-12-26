using AtariGo.Client.Shared.ViewModels.Dialogs;

namespace AtariGo.Client.Tests.Shared.ViewModels.Dialogs;

[TestClass]
[TestCategory("Unit")]
public sealed class ConfirmActionDialogViewModelTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Close_ResolvedConfirmation_IgnoresFurtherResponses(bool confirmed)
    {
        // Arrange
        using ConfirmActionDialogViewModel dialog = new ConfirmActionDialogViewModel(
            "Confirmation", "Continue?");
        List<bool?> responses = new List<bool?>();
        dialog.DialogClosed += responses.Add;
        dialog.Close(confirmed);

        // Act
        DialogViewModelBase previousReference = dialog;
        previousReference.Close(!confirmed);
        dialog.ConfirmCommand.Execute(null);
        dialog.CancelCommand.Execute(null);
        dialog.CloseCommand.Execute(null);
        dialog.Dispose();

        // Assert
        CollectionAssert.AreEqual(new bool?[] { confirmed }, responses);
    }

    [TestMethod]
    public void Dispose_UnansweredConfirmation_RejectsLateResponses()
    {
        // Arrange
        ConfirmActionDialogViewModel dialog = new ConfirmActionDialogViewModel(
            "Confirmation", "Continue?");
        List<bool?> responses = new List<bool?>();
        dialog.DialogClosed += responses.Add;

        // Act
        dialog.Dispose();
        DialogViewModelBase previousReference = dialog;
        previousReference.Close(true);
        dialog.ConfirmCommand.Execute(null);
        dialog.Dispose();

        // Assert
        CollectionAssert.AreEqual(new bool?[] { false }, responses);
    }
}
