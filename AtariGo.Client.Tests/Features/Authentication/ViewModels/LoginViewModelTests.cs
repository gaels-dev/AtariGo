using System.Globalization;
using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels
{
    [TestClass]
    [TestCategory("Unit")]
    [DoNotParallelize]
    public sealed partial class LoginViewModelTests
    {
        private CultureInfo _originalCulture = null!;
        private CultureInfo _originalUiCulture = null!;
        private CultureInfo? _originalDefaultCulture;
        private CultureInfo? _originalDefaultUiCulture;
        private CultureInfo? _originalResourceCulture;

        [TestInitialize]
        public void CaptureCultures()
        {
            _originalCulture = CultureInfo.CurrentCulture;
            _originalUiCulture = CultureInfo.CurrentUICulture;
            _originalDefaultCulture = CultureInfo.DefaultThreadCurrentCulture;
            _originalDefaultUiCulture = CultureInfo.DefaultThreadCurrentUICulture;
            _originalResourceCulture = Resources.Culture;
        }

        [TestCleanup]
        public void RestoreCultures()
        {
            CultureInfo.CurrentCulture = _originalCulture;
            CultureInfo.CurrentUICulture = _originalUiCulture;
            CultureInfo.DefaultThreadCurrentCulture = _originalDefaultCulture;
            CultureInfo.DefaultThreadCurrentUICulture = _originalDefaultUiCulture;
            Resources.Culture = _originalResourceCulture;
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow(" ")]
        [DataRow("fr")]
        [DataRow("en-US")]
        [DataRow("ES")]
        [DataRow("not_a_real_culture_!")]
        [DataRow("es\0")]
        [DataRow("' OR 1=1--")]
        public void ConfirmLanguageCommand_InvalidSelection_PreservesCultureAndShowsError(
            string? code)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = code;

            model.ConfirmLanguageCommand.Execute(null);

            Assert.IsTrue(model.IsLanguageOverlayVisible);
            Assert.AreEqual(AuthenticationMessages.GetText("Lang_Err_InvalidSelection"),
                model.LanguageErrorMessage);
            Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
            Assert.AreSame(_originalCulture, CultureInfo.CurrentCulture);
            Assert.AreSame(_originalUiCulture, CultureInfo.CurrentUICulture);
            Assert.AreSame(_originalDefaultCulture, CultureInfo.DefaultThreadCurrentCulture);
            Assert.AreSame(_originalDefaultUiCulture, CultureInfo.DefaultThreadCurrentUICulture);
            Assert.AreSame(_originalResourceCulture, Resources.Culture);
        }

        [TestMethod]
        [DataRow("es")]
        [DataRow("en")]
        [DataRow("de")]
        public void ConfirmLanguageCommand_CorrectedSelection_AppliesSupportedCulture(string code)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = "fr";
            model.ConfirmLanguageCommand.Execute(null);
            Assert.IsFalse(string.IsNullOrEmpty(model.LanguageErrorMessage));
            model.SelectedCultureCode = code;
            Assert.AreEqual(string.Empty, model.LanguageErrorMessage);

            model.ConfirmLanguageCommand.Execute(null);

            Assert.AreEqual(code, CultureInfo.CurrentCulture.Name);
            Assert.AreEqual(code, CultureInfo.CurrentUICulture.Name);
            Assert.AreEqual(code, CultureInfo.DefaultThreadCurrentCulture?.Name);
            Assert.AreEqual(code, CultureInfo.DefaultThreadCurrentUICulture?.Name);
            Assert.AreEqual(code, Resources.Culture?.Name);
            Assert.IsFalse(model.IsLanguageOverlayVisible);
            Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
            CollectionAssert.AreEqual(new[] { nameof(INavigationService.RefreshLoginView) },
                ((RecordingNavigationProxy)navigation).Calls.ToArray());
        }

        [TestMethod]
        [DataRow("es-MX", "es")]
        [DataRow("en-US", "en")]
        [DataRow("de-DE", "de")]
        [DataRow("fr-FR", "en")]
        [DataRow("", "en")]
        public void ChangeLanguageCommand_CurrentCulture_SelectsSupportedLanguage(
            string cultureName, string expected)
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            using LoginViewModel model = CreateLanguageModel(navigation);

            model.ChangeLanguageCommand.Execute(null);

            Assert.AreEqual(expected, model.SelectedCultureCode);
            Assert.IsTrue(model.IsLanguageOverlayVisible);
            Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
        }

        [TestMethod]
        public void ChangeLanguageCommand_ReopenedSelector_ClearsErrorAndResetsSelection()
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-MX");
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = "fr";
            model.ConfirmLanguageCommand.Execute(null);

            model.CancelLanguageCommand.Execute(null);
            Assert.IsFalse(model.IsLanguageOverlayVisible);
            model.ChangeLanguageCommand.Execute(null);

            Assert.AreEqual("es", model.SelectedCultureCode);
            Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
            Assert.IsTrue(model.IsLanguageOverlayVisible);
            Assert.AreEqual("es-MX", CultureInfo.CurrentUICulture.Name);
        }

        [TestMethod]
        public async Task SubmitCommand_DirectSuccessWithoutCode_DoesNotNavigateAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            var authentication = new StubAuthenticationClient(_ => Task.FromResult(
                new LoginAttemptResult
                {
                    Status = LoginAttemptStatus.Success,
                    SessionToken = "bypass"
                }));
            var registration = new StubRegistrationClient(_ =>
                Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(navigation, authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "Secret8");
            Assert.IsNull(((RecordingNavigationProxy)navigation).SessionContext);
            Assert.IsNull(model.CurrentDialogViewModel);
        }

        [TestMethod]
        [DataRow(StatusCode.DeadlineExceeded, "Login_Err_Unconfirmed")]
        [DataRow(StatusCode.Unavailable, "Login_Err_Unconfirmed")]
        public async Task SubmitCommand_TransportFailure_ShowsUnconfirmedMessageAsync(
            StatusCode statusCode,
            string expectedResourceKey)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            var authentication = new StubAuthenticationClient(_ =>
                Task.FromException<LoginAttemptResult>(
                    new RpcException(new Status(statusCode, "Test"))));
            var registration = new StubRegistrationClient(_ =>
                Task.FromResult(new RegisterAccountResponse()));
            using var viewModel = new LoginViewModel(navigation, authentication,
                CreateDialogFactory(registration));
            viewModel.Identifier = "player";

            await CommandExecution.ExecuteAsync(viewModel.SubmitCommand, "password");

            Assert.AreEqual(Resources.ResourceManager.GetString(
                expectedResourceKey, CultureInfo.CurrentUICulture), viewModel.LoginMessage);
        }

        [TestMethod]
        public async Task SubmitCommand_UnconfirmedResponse_ShowsSignInConnectionMessageAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
                Task.FromResult(new LoginAttemptResult
                {
                    Status = LoginAttemptStatus.Unconfirmed
                }));
            StubRegistrationClient registration = new StubRegistrationClient(_ =>
                Task.FromResult(new RegisterAccountResponse()));
            using LoginViewModel model = new LoginViewModel(navigation, authentication,
                CreateDialogFactory(registration));
            model.Identifier = "player";

            await CommandExecution.ExecuteAsync(model.SubmitCommand, "password");

            Assert.AreEqual(AuthenticationMessages.GetText("Login_Err_Unconfirmed"),
                model.LoginMessage);
        }

        [TestMethod]
        [DataRow(0xD800)]
        [DataRow(0xDBFF)]
        [DataRow(0xDC00)]
        [DataRow(0xDFFF)]
        public async Task SubmitCommand_UnpairedSurrogate_ShowsErrorWithoutRequestAsync(int code)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            bool requested = false;
            var authentication = new StubAuthenticationClient(_ =>
            {
                requested = true;
                return Task.FromResult(new LoginAttemptResult());
            });
            var registration = new StubRegistrationClient(_ =>
                Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(navigation, authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };

            await CommandExecution.ExecuteAsync(model.SubmitCommand, "secret" + (char)code);

            Assert.IsFalse(requested);
            Assert.AreEqual(AuthenticationMessages.GetText(
                "LoginVerification_Result_InvalidCredentials"), model.LoginMessage);
            Assert.IsNull(model.CurrentDialogViewModel);
            Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
        }

        [TestMethod]
        public async Task Dispose_PendingLoginSuccess_DoesNotNavigateToMainWindowAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            var pendingResponse = new TaskCompletionSource<LoginAttemptResult>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            CancellationToken requestToken = default;
            var authentication = new StubAuthenticationClient(token =>
            {
                requestToken = token;
                return pendingResponse.Task;
            });
            var registration = new StubRegistrationClient(_ =>
                Task.FromResult(new RegisterAccountResponse()));
            using var viewModel = new LoginViewModel(navigation, authentication,
                CreateDialogFactory(registration));
            viewModel.Identifier = "player";
            Task command = CommandExecution.ExecuteAsync(viewModel.SubmitCommand, "password");

            viewModel.Dispose();
            pendingResponse.SetResult(new LoginAttemptResult
            {
                Status = LoginAttemptStatus.Success
            });
            await command;

            Assert.IsTrue(requestToken.IsCancellationRequested);
            Assert.IsFalse(((RecordingNavigationProxy)navigation).Calls
                .Contains(nameof(INavigationService.NavigateToMainWindow)));
        }

        [TestMethod]
        public async Task SubmitCommand_ConfirmedCode_PreservesSessionContextDuringNavigationAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            var authentication = new StubAuthenticationClient(_ => Task.FromResult(
                new LoginAttemptResult
                {
                    Status = LoginAttemptStatus.ChallengeRequired,
                    ChallengeToken = "pending"
                }));
            authentication.Verify = _ => Task.FromResult(new LoginAttemptResult
            {
                Status = LoginAttemptStatus.Success,
                UserName = "Player",
                SessionToken = "test-session"
            });
            var registration = new StubRegistrationClient(_ =>
                Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(navigation, authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };

            await CommandExecution.ExecuteAsync(model.SubmitCommand, "password");
            Assert.IsNull(((RecordingNavigationProxy)navigation).SessionContext);
            Assert.IsInstanceOfType<LoginVerificationDialogViewModel>(model.CurrentDialogViewModel);
            LoginVerificationDialogViewModel verification =
                (LoginVerificationDialogViewModel)model.CurrentDialogViewModel;
            verification.Code = "012345";
            await CommandExecution.ExecuteAsync(verification.ConfirmCommand, null);

            RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
            Assert.IsNotNull(recorder.SessionContext);
            Assert.AreEqual("Player", recorder.SessionContext.PlayerName);
            Assert.AreEqual("test-session", recorder.SessionContext.SessionToken);
            Assert.IsFalse(recorder.SessionContext.IsGuest);
        }

        [TestMethod]
        [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
        [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
        public async Task SubmitCommand_DatabaseFailure_ShowsServerDiagnosticAsync(string code)
        {
            var failure = new RpcException(new Status(StatusCode.FailedPrecondition,
                "Private detail"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } });
            var authentication = new StubAuthenticationClient(_ =>
                Task.FromException<LoginAttemptResult>(failure));
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            var registration = new StubRegistrationClient(_ =>
                Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(navigation, authentication,
                CreateDialogFactory(registration)) { Identifier = "Player" };

            await CommandExecution.ExecuteAsync(model.SubmitCommand, "ValidPassword9");

            Assert.AreEqual(ClientFailureMessages.GetMessage(failure), model.LoginMessage);
            Assert.IsTrue(model.CanEditCredentials);
            Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
        }

        [TestMethod]
        [DataRow(ClientFailureReason.SessionExpired, "Connection_Err_SessionExpired")]
        [DataRow(ClientFailureReason.CredentialRevoked, "Connection_Err_CredentialRevoked")]
        [DataRow(ClientFailureReason.GuestIdentityInvalid, "Connection_Err_GuestIdentityInvalid")]
        public void ShowSessionExpiredMessage_ConfirmedReason_PreservesSpecificMessage(
            ClientFailureReason reason, string resourceKey)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            using LoginViewModel model = CreateLanguageModel(navigation);

            model.ShowSessionExpiredMessage(reason);

            Assert.AreEqual(Resources.ResourceManager.GetString(resourceKey,
                CultureInfo.CurrentUICulture), model.LoginMessage);
        }

        private static ILoginDialogFactory CreateDialogFactory(IRegistrationClient registration)
        {
            return new LoginDialogFactory(registration,
                new StubPasswordRecoveryClient(), new StubGuestIdentityClient());
        }

        private static LoginViewModel CreateLanguageModel(INavigationService navigation)
        {
            IAuthenticationClient authentication = new StubAuthenticationClient(_ =>
                Task.FromResult(new LoginAttemptResult()));
            IRegistrationClient registration = new StubRegistrationClient(_ =>
                Task.FromResult(new RegisterAccountResponse()));
            return new LoginViewModel(navigation, authentication,
                CreateDialogFactory(registration));
        }
    }
}
