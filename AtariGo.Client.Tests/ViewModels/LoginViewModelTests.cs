using System.Globalization;
using System.Reflection;
using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Properties;
using AtariGo.Client.Services;
using AtariGo.Client.Services.Authentication;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels
{
    [TestClass]
    [TestCategory("Unit")]
    [DoNotParallelize]
    public sealed partial class LoginViewModelTests
    {
        private CultureInfo _originalCulture = null !;

        private CultureInfo _originalUiCulture = null !;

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
        public void ConfirmLanguageCommand_InvalidSelection_AcceptsModelIsLanguageOverlayVisible(
            string? code)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = code;
            model.ConfirmLanguageCommand.Execute(null);
            Assert.IsTrue(model.IsLanguageOverlayVisible);
            _ = AuthenticationMessages.GetText("Lang_Err_InvalidSelection");
        }


        [TestMethod]
        [DataRow(null, "MatchesModelLanguageErrorMessage")]
        [DataRow("", "MatchesModelLanguageErrorMessage")]
        [DataRow(" ", "MatchesModelLanguageErrorMessage")]
        [DataRow("fr", "MatchesModelLanguageErrorMessage")]
        [DataRow("en-US", "MatchesModelLanguageErrorMessage")]
        [DataRow("ES", "MatchesModelLanguageErrorMessage")]
        [DataRow("not_a_real_culture_!", "MatchesModelLanguageErrorMessage")]
        [DataRow("es\0", "MatchesModelLanguageErrorMessage")]
        [DataRow("' OR 1=1--", "MatchesModelLanguageErrorMessage")]
        [DataRow(null, "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow("", "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow(" ", "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow("fr", "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow("en-US", "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow("ES", "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow("not_a_real_culture_!", "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow("es\0", "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow("' OR 1=1--", "MatchesRecordingNavigationProxyNavigationCallsCount")]
        public void ConfirmLanguageCommand_InvalidSelection_MatchesExpectedValues(
            string? code,
            string observationName)
        {
            var observations = new Dictionary<string, (object? Value0, object? Value1)>();
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = code;
            model.ConfirmLanguageCommand.Execute(null);
            observations["MatchesModelLanguageErrorMessage"] = (
                (object? )(AuthenticationMessages.GetText("Lang_Err_InvalidSelection")),
                (object? )(model.LanguageErrorMessage));
            observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
                (object? )(0),
                (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
            (
                object? expectedObservation,
                object? actualObservation) = observations[observationName];
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow(null, "KeepsCultureInfoCurrentCulture")]
        [DataRow("", "KeepsCultureInfoCurrentCulture")]
        [DataRow(" ", "KeepsCultureInfoCurrentCulture")]
        [DataRow("fr", "KeepsCultureInfoCurrentCulture")]
        [DataRow("en-US", "KeepsCultureInfoCurrentCulture")]
        [DataRow("ES", "KeepsCultureInfoCurrentCulture")]
        [DataRow("not_a_real_culture_!", "KeepsCultureInfoCurrentCulture")]
        [DataRow("es\0", "KeepsCultureInfoCurrentCulture")]
        [DataRow("' OR 1=1--", "KeepsCultureInfoCurrentCulture")]
        [DataRow(null, "KeepsCultureInfoCurrentUICulture")]
        [DataRow("", "KeepsCultureInfoCurrentUICulture")]
        [DataRow(" ", "KeepsCultureInfoCurrentUICulture")]
        [DataRow("fr", "KeepsCultureInfoCurrentUICulture")]
        [DataRow("en-US", "KeepsCultureInfoCurrentUICulture")]
        [DataRow("ES", "KeepsCultureInfoCurrentUICulture")]
        [DataRow("not_a_real_culture_!", "KeepsCultureInfoCurrentUICulture")]
        [DataRow("es\0", "KeepsCultureInfoCurrentUICulture")]
        [DataRow("' OR 1=1--", "KeepsCultureInfoCurrentUICulture")]
        [DataRow(null, "KeepsCultureInfoDefaultThreadCurrentCulture")]
        [DataRow("", "KeepsCultureInfoDefaultThreadCurrentCulture")]
        [DataRow(" ", "KeepsCultureInfoDefaultThreadCurrentCulture")]
        [DataRow("fr", "KeepsCultureInfoDefaultThreadCurrentCulture")]
        [DataRow("en-US", "KeepsCultureInfoDefaultThreadCurrentCulture")]
        [DataRow("ES", "KeepsCultureInfoDefaultThreadCurrentCulture")]
        [DataRow("not_a_real_culture_!", "KeepsCultureInfoDefaultThreadCurrentCulture")]
        [DataRow("es\0", "KeepsCultureInfoDefaultThreadCurrentCulture")]
        [DataRow("' OR 1=1--", "KeepsCultureInfoDefaultThreadCurrentCulture")]
        [DataRow(null, "KeepsCultureInfoDefaultThreadCurrentUICulture")]
        [DataRow("", "KeepsCultureInfoDefaultThreadCurrentUICulture")]
        [DataRow(" ", "KeepsCultureInfoDefaultThreadCurrentUICulture")]
        [DataRow("fr", "KeepsCultureInfoDefaultThreadCurrentUICulture")]
        [DataRow("en-US", "KeepsCultureInfoDefaultThreadCurrentUICulture")]
        [DataRow("ES", "KeepsCultureInfoDefaultThreadCurrentUICulture")]
        [DataRow("not_a_real_culture_!", "KeepsCultureInfoDefaultThreadCurrentUICulture")]
        [DataRow("es\0", "KeepsCultureInfoDefaultThreadCurrentUICulture")]
        [DataRow("' OR 1=1--", "KeepsCultureInfoDefaultThreadCurrentUICulture")]
        [DataRow(null, "KeepsResourcesCulture")]
        [DataRow("", "KeepsResourcesCulture")]
        [DataRow(" ", "KeepsResourcesCulture")]
        [DataRow("fr", "KeepsResourcesCulture")]
        [DataRow("en-US", "KeepsResourcesCulture")]
        [DataRow("ES", "KeepsResourcesCulture")]
        [DataRow("not_a_real_culture_!", "KeepsResourcesCulture")]
        [DataRow("es\0", "KeepsResourcesCulture")]
        [DataRow("' OR 1=1--", "KeepsResourcesCulture")]
        public void ConfirmLanguageCommand_InvalidSelection_AreSameExpectedValues(
            string? code,
            string observationName)
        {
            var observations = new Dictionary<string, (global::System.Globalization.CultureInfo? Value0, global::System.Globalization.CultureInfo? Value1)>(
                );
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = code;
            model.ConfirmLanguageCommand.Execute(null);
            _ = AuthenticationMessages.GetText("Lang_Err_InvalidSelection");
            observations["KeepsCultureInfoCurrentCulture"] = (
                _originalCulture,
                CultureInfo.CurrentCulture);
            observations["KeepsCultureInfoCurrentUICulture"] = (
                _originalUiCulture,
                CultureInfo.CurrentUICulture);
            observations["KeepsCultureInfoDefaultThreadCurrentCulture"] = (
                _originalDefaultCulture,
                CultureInfo.DefaultThreadCurrentCulture);
            observations["KeepsCultureInfoDefaultThreadCurrentUICulture"] = (
                _originalDefaultUiCulture,
                CultureInfo.DefaultThreadCurrentUICulture);
            observations["KeepsResourcesCulture"] = (_originalResourceCulture, Resources.Culture);
            (
                global::System.Globalization.CultureInfo? expectedObservation,
                global::System.Globalization.CultureInfo? actualObservation) = observations[observationName];
            Assert.AreSame(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow("es", "RejectsIsNullOrEmptyModelLanguageErrorMessage")]
        [DataRow("en", "RejectsIsNullOrEmptyModelLanguageErrorMessage")]
        [DataRow("de", "RejectsIsNullOrEmptyModelLanguageErrorMessage")]
        [DataRow("es", "RejectsModelIsLanguageOverlayVisible")]
        [DataRow("en", "RejectsModelIsLanguageOverlayVisible")]
        [DataRow("de", "RejectsModelIsLanguageOverlayVisible")]
        public void ConfirmLanguageCommand_CorrectedSelection_RejectsExpectedConditions(
            string code,
            string observationName)
        {
            var observations = new Dictionary<string, bool?>();
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = "fr";
            model.ConfirmLanguageCommand.Execute(null);
            observations["RejectsIsNullOrEmptyModelLanguageErrorMessage"] = string.IsNullOrEmpty(
                model.LanguageErrorMessage);
            model.SelectedCultureCode = code;
            model.ConfirmLanguageCommand.Execute(null);
            observations["RejectsModelIsLanguageOverlayVisible"] = model.IsLanguageOverlayVisible;
            {
                _ = new[]
                {
                    nameof(INavigationService.RefreshLoginView)
                };
            }

            bool? actualObservation = observations[observationName];
            Assert.IsFalse(actualObservation);
        }


        [TestMethod]
        [DataRow("es", "MatchesModelLanguageErrorMessage")]
        [DataRow("en", "MatchesModelLanguageErrorMessage")]
        [DataRow("de", "MatchesModelLanguageErrorMessage")]
        [DataRow("es", "MatchesCultureInfoCurrentCultureName")]
        [DataRow("en", "MatchesCultureInfoCurrentCultureName")]
        [DataRow("de", "MatchesCultureInfoCurrentCultureName")]
        [DataRow("es", "MatchesCultureInfoCurrentUICultureName")]
        [DataRow("en", "MatchesCultureInfoCurrentUICultureName")]
        [DataRow("de", "MatchesCultureInfoCurrentUICultureName")]
        [DataRow("es", "MatchesCultureInfoDefaultThreadCurrentCultureName")]
        [DataRow("en", "MatchesCultureInfoDefaultThreadCurrentCultureName")]
        [DataRow("de", "MatchesCultureInfoDefaultThreadCurrentCultureName")]
        [DataRow("es", "MatchesCultureInfoDefaultThreadCurrentUICultureName")]
        [DataRow("en", "MatchesCultureInfoDefaultThreadCurrentUICultureName")]
        [DataRow("de", "MatchesCultureInfoDefaultThreadCurrentUICultureName")]
        [DataRow("es", "MatchesResourcesCultureName")]
        [DataRow("en", "MatchesResourcesCultureName")]
        [DataRow("de", "MatchesResourcesCultureName")]
        [DataRow("es", "MatchesModelLanguageErrorMessage2")]
        [DataRow("en", "MatchesModelLanguageErrorMessage2")]
        [DataRow("de", "MatchesModelLanguageErrorMessage2")]
        public void ConfirmLanguageCommand_CorrectedSelection_MatchesExpectedValues(
            string code,
            string observationName)
        {
            var observations = new Dictionary<string, (object? Value0, object? Value1)>();
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = "fr";
            model.ConfirmLanguageCommand.Execute(null);
            _ = string.IsNullOrEmpty(model.LanguageErrorMessage);
            model.SelectedCultureCode = code;
            observations["MatchesModelLanguageErrorMessage"] = (
                (object? )(string.Empty),
                (object? )(model.LanguageErrorMessage));
            model.ConfirmLanguageCommand.Execute(null);
            observations["MatchesCultureInfoCurrentCultureName"] = (
                (object? )(code),
                (object? )(CultureInfo.CurrentCulture.Name));
            observations["MatchesCultureInfoCurrentUICultureName"] = (
                (object? )(code),
                (object? )(CultureInfo.CurrentUICulture.Name));
            observations["MatchesCultureInfoDefaultThreadCurrentCultureName"] = (
                (object? )(code),
                (object? )(CultureInfo.DefaultThreadCurrentCulture?.Name));
            observations["MatchesCultureInfoDefaultThreadCurrentUICultureName"] = (
                (object? )(code),
                (object? )(CultureInfo.DefaultThreadCurrentUICulture?.Name));
            observations["MatchesResourcesCultureName"] = (
                (object? )(code),
                (object? )(Resources.Culture?.Name));
            observations["MatchesModelLanguageErrorMessage2"] = (
                (object? )(string.Empty),
                (object? )(model.LanguageErrorMessage));
            {
                _ = new[]
                {
                    nameof(INavigationService.RefreshLoginView)
                };
            }

            (
                object? expectedObservation,
                object? actualObservation) = observations[observationName];
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow("es")]
        [DataRow("en")]
        [DataRow("de")]
        public void
            ConfirmLanguageCommand_CorrectedSelection_MatchesRecordingNavigationProxyNavigationCallsToArray3(
            string code)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = "fr";
            model.ConfirmLanguageCommand.Execute(null);
            _ = string.IsNullOrEmpty(model.LanguageErrorMessage);
            model.SelectedCultureCode = code;
            model.ConfirmLanguageCommand.Execute(null);
            CollectionAssert.AreEqual(
                new[] { nameof(INavigationService.RefreshLoginView) },
                ((RecordingNavigationProxy)navigation).Calls.ToArray());
        }


        [TestMethod]
        [DataRow("es-MX", "es", "MatchesModelSelectedCultureCode")]
        [DataRow("en-US", "en", "MatchesModelSelectedCultureCode")]
        [DataRow("de-DE", "de", "MatchesModelSelectedCultureCode")]
        [DataRow("fr-FR", "en", "MatchesModelSelectedCultureCode")]
        [DataRow("", "en", "MatchesModelSelectedCultureCode")]
        [DataRow("es-MX", "es", "MatchesModelLanguageErrorMessage")]
        [DataRow("en-US", "en", "MatchesModelLanguageErrorMessage")]
        [DataRow("de-DE", "de", "MatchesModelLanguageErrorMessage")]
        [DataRow("fr-FR", "en", "MatchesModelLanguageErrorMessage")]
        [DataRow("", "en", "MatchesModelLanguageErrorMessage")]
        public void ChangeLanguageCommand_CurrentCulture_MatchesExpectedValues(
            string cultureName,
            string expected,
            string observationName)
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            (object? expectedObservation, object? actualObservation) = observationName switch
            {
                "MatchesModelSelectedCultureCode" => (
                    (object? )(expected),
                    (object? )(model.SelectedCultureCode)),
                "MatchesModelLanguageErrorMessage" => (
                    (object? )(string.Empty),
                    (object? )(model.LanguageErrorMessage)),
                _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow("es-MX", "es")]
        [DataRow("en-US", "en")]
        [DataRow("de-DE", "de")]
        [DataRow("fr-FR", "en")]
        [DataRow("", "en")]
        public void ChangeLanguageCommand_CurrentCulture_AcceptsModelIsLanguageOverlayVisible(
            string cultureName,
            string expected)
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            Assert.IsTrue(model.IsLanguageOverlayVisible);
        }


        [TestMethod]
        public void ChangeLanguageCommand_ReopenedSelector_RejectsModelIsLanguageOverlayVisible()
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-MX");
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = "fr";
            model.ConfirmLanguageCommand.Execute(null);
            model.CancelLanguageCommand.Execute(null);
            Assert.IsFalse(model.IsLanguageOverlayVisible);
            model.ChangeLanguageCommand.Execute(null);
        }


        [TestMethod]
        [DataRow("MatchesModelSelectedCultureCode")]
        [DataRow("MatchesModelLanguageErrorMessage")]
        [DataRow("MatchesCultureInfoCurrentUICultureName")]
        public void ChangeLanguageCommand_ReopenedSelector_MatchesExpectedValues(
            string observationName)
        {
            var observations = new Dictionary<string, (object? Value0, object? Value1)>();
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-MX");
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = "fr";
            model.ConfirmLanguageCommand.Execute(null);
            model.CancelLanguageCommand.Execute(null);
            model.ChangeLanguageCommand.Execute(null);
            observations["MatchesModelSelectedCultureCode"] = (
                (object? )("es"),
                (object? )(model.SelectedCultureCode));
            observations["MatchesModelLanguageErrorMessage"] = (
                (object? )(string.Empty),
                (object? )(model.LanguageErrorMessage));
            observations["MatchesCultureInfoCurrentUICultureName"] = (
                (object? )("es-MX"),
                (object? )(CultureInfo.CurrentUICulture.Name));
            (
                object? expectedObservation,
                object? actualObservation) = observations[observationName];
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        public void ChangeLanguageCommand_ReopenedSelector_AcceptsModelIsLanguageOverlayVisible()
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-MX");
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ChangeLanguageCommand.Execute(null);
            model.SelectedCultureCode = "fr";
            model.ConfirmLanguageCommand.Execute(null);
            model.CancelLanguageCommand.Execute(null);
            model.ChangeLanguageCommand.Execute(null);
            Assert.IsTrue(model.IsLanguageOverlayVisible);
        }


        [TestMethod]
        [DataRow("OmitsRecordingNavigationProxyNavigationSessionContext")]
        [DataRow("OmitsModelCurrentDialogViewModel")]
        public async Task SubmitCommand_DirectSuccessWithoutCode_OmitsExpectedValuesAsync(
            string observationName)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var authentication = new StubAuthenticationClient(
                _ => Task.FromResult(
                    new LoginAttemptResult {
                        Status = LoginAttemptStatus.Success,
                        SessionToken = "bypass" }));
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "Secret8");
            object? actualObservation = observationName switch
            {
                "OmitsRecordingNavigationProxyNavigationSessionContext" => ((RecordingNavigationProxy)navigation).SessionContext,
                "OmitsModelCurrentDialogViewModel" => model.CurrentDialogViewModel,
                _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
            Assert.IsNull(actualObservation);
        }


        [TestMethod]
        [DataRow(StatusCode.DeadlineExceeded, "LoginVerification_Result_Unconfirmed")]
        [DataRow(StatusCode.Unavailable, "LoginVerification_Result_Unconfirmed")]
        public async Task SubmitCommand_TransportFailure_ShowsUnconfirmedMessageAsync(
            StatusCode statusCode,
            string expectedResourceKey)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var authentication = new StubAuthenticationClient(
                _ => Task.FromException<LoginAttemptResult>(
                    new RpcException(new Status(statusCode, "Test"))));
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var viewModel = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration));
            viewModel.Identifier = "player";
            await CommandExecution.ExecuteAsync(viewModel.SubmitCommand, "password");
            Assert.AreEqual(
                Resources.ResourceManager.GetString(
                    expectedResourceKey,
                    CultureInfo.CurrentUICulture),
                viewModel.LoginMessage);
        }


        [TestMethod]
        [DataRow(0xD800)]
        [DataRow(0xDBFF)]
        [DataRow(0xDC00)]
        [DataRow(0xDFFF)]
        public async Task SubmitCommand_UnpairedSurrogate_RejectsRequestedAsync(int code)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            bool requested = false;
            var authentication = new StubAuthenticationClient(_ =>
            {
                requested = true;
                return Task.FromResult(new LoginAttemptResult());
            });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "secret" + (char)code);
            Assert.IsFalse(requested);
            _ = AuthenticationMessages.GetText("LoginVerification_Result_InvalidCredentials");
        }


        [TestMethod]
        [DataRow(0xD800, "MatchesModelLoginMessage")]
        [DataRow(0xDBFF, "MatchesModelLoginMessage")]
        [DataRow(0xDC00, "MatchesModelLoginMessage")]
        [DataRow(0xDFFF, "MatchesModelLoginMessage")]
        [DataRow(0xD800, "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow(0xDBFF, "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow(0xDC00, "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow(0xDFFF, "MatchesRecordingNavigationProxyNavigationCallsCount")]
        public async Task SubmitCommand_UnpairedSurrogate_MatchesExpectedValuesAsync(
            int code,
            string observationName)
        {
            var observations = new Dictionary<string, (object? Value0, object? Value1)>();
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var authentication = new StubAuthenticationClient(_ =>
            {
                return Task.FromResult(new LoginAttemptResult());
            });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "secret" + (char)code);
            observations["MatchesModelLoginMessage"] = (
                (object? )(AuthenticationMessages.GetText(
                    "LoginVerification_Result_InvalidCredentials")),
                (object? )(model.LoginMessage));
            observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
                (object? )(0),
                (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
            (
                object? expectedObservation,
                object? actualObservation) = observations[observationName];
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow(0xD800)]
        [DataRow(0xDBFF)]
        [DataRow(0xDC00)]
        [DataRow(0xDFFF)]
        public async Task SubmitCommand_UnpairedSurrogate_OmitsModelCurrentDialogViewModelAsync(
            int code)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var authentication = new StubAuthenticationClient(_ =>
            {
                return Task.FromResult(new LoginAttemptResult());
            });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "secret" + (char)code);
            _ = AuthenticationMessages.GetText("LoginVerification_Result_InvalidCredentials");
            Assert.IsNull(model.CurrentDialogViewModel);
        }


        [TestMethod]
        public async Task
            Dispose_PendingLoginSuccess_AcceptsRequestTokenIsCancellationRequestedAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var pendingResponse = new TaskCompletionSource<LoginAttemptResult>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            CancellationToken requestToken = default;
            var authentication = new StubAuthenticationClient(token =>
            {
                requestToken = token;
                return pendingResponse.Task;
            });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var viewModel = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration));
            viewModel.Identifier = "player";
            Task command = CommandExecution.ExecuteAsync(viewModel.SubmitCommand, "password");
            viewModel.Dispose();
            pendingResponse.SetResult(
                new LoginAttemptResult { Status = LoginAttemptStatus.Success });
            await command;
            Assert.IsTrue(requestToken.IsCancellationRequested);
            _ = ((RecordingNavigationProxy)navigation).Calls.Contains(
                nameof(INavigationService.NavigateToMainWindow));
        }


        [TestMethod]
        public async Task
            Dispose_PendingLoginSuccess_RejectsContainsNameofINavigationServiceNavigateToMainWindowAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var pendingResponse = new TaskCompletionSource<LoginAttemptResult>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            CancellationToken requestToken = default;
            var authentication = new StubAuthenticationClient(token =>
            {
                requestToken = token;
                return pendingResponse.Task;
            });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var viewModel = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration));
            viewModel.Identifier = "player";
            Task command = CommandExecution.ExecuteAsync(viewModel.SubmitCommand, "password");
            viewModel.Dispose();
            pendingResponse.SetResult(
                new LoginAttemptResult { Status = LoginAttemptStatus.Success });
            await command;
            Assert.IsFalse(
                ((RecordingNavigationProxy)navigation).Calls.Contains(
                    nameof(INavigationService.NavigateToMainWindow)));
        }


        [TestMethod]
        public async Task
            SubmitCommand_ConfirmedCode_OmitsRecordingNavigationProxyNavigationSessionContextAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var authentication = new StubAuthenticationClient(
                _ => Task.FromResult(
                    new LoginAttemptResult {
                        Status = LoginAttemptStatus.ChallengeRequired,
                        ChallengeToken = "pending" }));
            authentication.Verify = _ => Task.FromResult(
                new LoginAttemptResult {
                    Status = LoginAttemptStatus.Success,
                    UserName = "Player",
                    SessionToken = "test-session" });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "password");
            Assert.IsNull(((RecordingNavigationProxy)navigation).SessionContext);
            LoginVerificationDialogViewModel verification = (LoginVerificationDialogViewModel)model.CurrentDialogViewModel!;
            verification!.Code = "012345";
            await CommandExecution.ExecuteAsync(verification.ConfirmCommand, null);
            RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        }


        [TestMethod]
        public async Task SubmitCommand_ConfirmedCode_HasTypeModelCurrentDialogViewModelAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var authentication = new StubAuthenticationClient(
                _ => Task.FromResult(
                    new LoginAttemptResult {
                        Status = LoginAttemptStatus.ChallengeRequired,
                        ChallengeToken = "pending" }));
            authentication.Verify = _ => Task.FromResult(
                new LoginAttemptResult {
                    Status = LoginAttemptStatus.Success,
                    UserName = "Player",
                    SessionToken = "test-session" });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "password");
            Assert.IsInstanceOfType<LoginVerificationDialogViewModel>(model.CurrentDialogViewModel);
            LoginVerificationDialogViewModel verification = (LoginVerificationDialogViewModel)model.CurrentDialogViewModel;
            verification.Code = "012345";
            await CommandExecution.ExecuteAsync(verification.ConfirmCommand, null);
            RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        }


        [TestMethod]
        public async Task SubmitCommand_ConfirmedCode_HasRecorderSessionContextAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var authentication = new StubAuthenticationClient(
                _ => Task.FromResult(
                    new LoginAttemptResult {
                        Status = LoginAttemptStatus.ChallengeRequired,
                        ChallengeToken = "pending" }));
            authentication.Verify = _ => Task.FromResult(
                new LoginAttemptResult {
                    Status = LoginAttemptStatus.Success,
                    UserName = "Player",
                    SessionToken = "test-session" });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "password");
            LoginVerificationDialogViewModel verification = (LoginVerificationDialogViewModel)model.CurrentDialogViewModel!;
            verification!.Code = "012345";
            await CommandExecution.ExecuteAsync(verification.ConfirmCommand, null);
            RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
            Assert.IsNotNull(recorder.SessionContext);
        }


        [TestMethod]
        [DataRow("MatchesRecorderSessionContextPlayerName")]
        [DataRow("MatchesRecorderSessionContextSessionToken")]
        public async Task SubmitCommand_ConfirmedCode_MatchesExpectedValuesAsync(
            string observationName)
        {
            var observations = new Dictionary<string, (object? Value0, object? Value1)>();
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var authentication = new StubAuthenticationClient(
                _ => Task.FromResult(
                    new LoginAttemptResult {
                        Status = LoginAttemptStatus.ChallengeRequired,
                        ChallengeToken = "pending" }));
            authentication.Verify = _ => Task.FromResult(
                new LoginAttemptResult {
                    Status = LoginAttemptStatus.Success,
                    UserName = "Player",
                    SessionToken = "test-session" });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "password");
            LoginVerificationDialogViewModel verification = (LoginVerificationDialogViewModel)model.CurrentDialogViewModel!;
            verification!.Code = "012345";
            await CommandExecution.ExecuteAsync(verification.ConfirmCommand, null);
            RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
            observations["MatchesRecorderSessionContextPlayerName"] = (
                (object? )("Player"),
                (object? )(recorder.SessionContext!.PlayerName));
            observations["MatchesRecorderSessionContextSessionToken"] = (
                (object? )("test-session"),
                (object? )(recorder.SessionContext!.SessionToken));
            (
                object? expectedObservation,
                object? actualObservation) = observations[observationName];
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        public async Task SubmitCommand_ConfirmedCode_RejectsRecorderSessionContextIsGuestAsync()
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var authentication = new StubAuthenticationClient(
                _ => Task.FromResult(
                    new LoginAttemptResult {
                        Status = LoginAttemptStatus.ChallengeRequired,
                        ChallengeToken = "pending" }));
            authentication.Verify = _ => Task.FromResult(
                new LoginAttemptResult {
                    Status = LoginAttemptStatus.Success,
                    UserName = "Player",
                    SessionToken = "test-session" });
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "password");
            LoginVerificationDialogViewModel verification = (LoginVerificationDialogViewModel)model.CurrentDialogViewModel!;
            verification!.Code = "012345";
            await CommandExecution.ExecuteAsync(verification.ConfirmCommand, null);
            RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
            Assert.IsFalse(recorder.SessionContext!.IsGuest);
        }


        [TestMethod]
        [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesModelLoginMessage")]
        [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesModelLoginMessage")]
        [DataRow(
            GrpcFailureCodes.DatabaseSchemaMissing,
            "MatchesRecordingNavigationProxyNavigationCallsCount")]
        [DataRow(
            GrpcFailureCodes.DatabaseUnavailable,
            "MatchesRecordingNavigationProxyNavigationCallsCount")]
        public async Task SubmitCommand_DatabaseFailure_MatchesExpectedValuesAsync(
            string code,
            string observationName)
        {
            var observations = new Dictionary<string, (object? Value0, object? Value1)>();
            var failure = new RpcException(
                new Status(StatusCode.FailedPrecondition, "Private detail"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } });
            var authentication = new StubAuthenticationClient(
                _ => Task.FromException<LoginAttemptResult>(failure));
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "ValidPassword9");
            observations["MatchesModelLoginMessage"] = (
                (object? )(ClientFailureMessages.GetMessage(failure)),
                (object? )(model.LoginMessage));
            observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
                (object? )(0),
                (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
            (
                object? expectedObservation,
                object? actualObservation) = observations[observationName];
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
        [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
        public async Task SubmitCommand_DatabaseFailure_AcceptsModelCanEditCredentialsAsync(
            string code)
        {
            var failure = new RpcException(
                new Status(StatusCode.FailedPrecondition, "Private detail"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } });
            var authentication = new StubAuthenticationClient(
                _ => Task.FromException<LoginAttemptResult>(failure));
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            var registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            using var model = new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration))
            {
                Identifier = "Player"
            };
            await CommandExecution.ExecuteAsync(model.SubmitCommand, "ValidPassword9");
            _ = ClientFailureMessages.GetMessage(failure);
            Assert.IsTrue(model.CanEditCredentials);
        }


        [TestMethod]
        [DataRow(ClientFailureReason.SessionExpired, "Connection_Err_SessionExpired")]
        [DataRow(ClientFailureReason.CredentialRevoked, "Connection_Err_CredentialRevoked")]
        public void ShowSessionExpiredMessage_ConfirmedReason_PreservesSpecificMessage(
            ClientFailureReason reason,
            string resourceKey)
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            using LoginViewModel model = CreateLanguageModel(navigation);
            model.ShowSessionExpiredMessage(reason);
            Assert.AreEqual(
                Resources.ResourceManager.GetString(resourceKey, CultureInfo.CurrentUICulture),
                model.LoginMessage);
        }


        private static ILoginDialogFactory CreateDialogFactory(IRegistrationClient registration)
        {
            return new LoginDialogFactory(
                registration,
                new StubPasswordRecoveryClient(),
                new StubGuestIdentityClient());
        }


        private static LoginViewModel CreateLanguageModel(INavigationService navigation)
        {
            IAuthenticationClient authentication = new StubAuthenticationClient(
                _ => Task.FromResult(new LoginAttemptResult()));
            IRegistrationClient registration = new StubRegistrationClient(
                _ => Task.FromResult(new RegisterAccountResponse()));
            return new LoginViewModel(
                navigation,
                authentication,
                CreateDialogFactory(registration));
        }
    }
}