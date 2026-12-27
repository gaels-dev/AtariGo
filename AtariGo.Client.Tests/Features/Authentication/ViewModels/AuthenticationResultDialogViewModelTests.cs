using AtariGo.Client.Features.Authentication.ViewModels;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationResultDialogViewModelTests
{
    [TestMethod]
    [DataRow(false, 1)]
    [DataRow(true, 0)]
    public void CloseCommand_ResultDialog_AcceptsOnceUnlessDisposed(bool disposed, int expected)
    {
        int accepted = 0;
        using var model = new AuthenticationResultDialogViewModel("Result", "Completed",
            () => accepted++);
        if (disposed)
        {
            model.Dispose();
        }

        model.CloseCommand.Execute(null);
        model.CloseCommand.Execute(null);

        Assert.AreEqual(expected, accepted);
    }
}
