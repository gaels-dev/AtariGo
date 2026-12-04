using System.Globalization;
using System.Windows;
using AtariGo.Client.Models;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Client.Views.Dialogs;

namespace AtariGo.Client.Tests.Views;
[TestClass]
[TestCategory("Unit")]
public sealed class LoginVerificationDialogViewTests
{
    [STATestMethod]
    [DataRow("en", "AcceptsViewIsInitialized")]
    [DataRow("es", "AcceptsViewIsInitialized")]
    [DataRow("de", "AcceptsViewIsInitialized")]
    [DataRow("en", "AcceptsViewDesiredSizeHeight")]
    [DataRow("es", "AcceptsViewDesiredSizeHeight")]
    [DataRow("de", "AcceptsViewDesiredSizeHeight")]
    public void View_SupportedCulture_AcceptsExpectedConditions(
        string culture,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var pending = new LoginAttemptResult
            {
                Status = LoginAttemptStatus.ChallengeRequired,
                ChallengeToken = "pending"
            };
            var client = new StubAuthenticationClient(_ => Task.FromResult(pending));
            using var model = new LoginVerificationDialogViewModel(client, pending, _ =>
            {
            });
            var view = new LoginVerificationDialogView
            {
                DataContext = model
            };
            view.Measure(new Size(430, 600));
            view.Arrange(new Rect(0, 0, 430, 600));
            view.UpdateLayout();
            observations["AcceptsViewIsInitialized"] = view.IsInitialized;
            observations["AcceptsViewDesiredSizeHeight"] = view.DesiredSize.Height <= 600;
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [STATestMethod]
    [DataRow("en", "RejectsTitleStartsWithLoginVerificationStringComparison")]
    [DataRow("es", "RejectsTitleStartsWithLoginVerificationStringComparison")]
    [DataRow("de", "RejectsTitleStartsWithLoginVerificationStringComparison")]
    [DataRow("en", "RejectsMessageStartsWithLoginVerificationStringComparison")]
    [DataRow("es", "RejectsMessageStartsWithLoginVerificationStringComparison")]
    [DataRow("de", "RejectsMessageStartsWithLoginVerificationStringComparison")]
    public void View_SupportedCulture_RejectsExpectedConditions(
        string culture,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var pending = new LoginAttemptResult
            {
                Status = LoginAttemptStatus.ChallengeRequired,
                ChallengeToken = "pending"
            };
            var client = new StubAuthenticationClient(_ => Task.FromResult(pending));
            using var model = new LoginVerificationDialogViewModel(client, pending, _ =>
            {
            });
            var view = new LoginVerificationDialogView
            {
                DataContext = model
            };
            view.Measure(new Size(430, 600));
            view.Arrange(new Rect(0, 0, 430, 600));
            view.UpdateLayout();
            observations["RejectsTitleStartsWithLoginVerificationStringComparison"] = model.Title.StartsWith(
                "LoginVerification_",
                StringComparison.Ordinal);
            observations["RejectsMessageStartsWithLoginVerificationStringComparison"] = model.Message.StartsWith(
                "LoginVerification_",
                StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }
}