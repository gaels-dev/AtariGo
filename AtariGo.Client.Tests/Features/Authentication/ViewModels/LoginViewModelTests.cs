using System.Globalization;
using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
[DoNotParallelize]
public sealed partial class LoginViewModelTests
{
    private const int NoCalls = 0;
    private const string InvalidCulture = "fr";
    private const string MexicanSpanishCulture = "es-MX";
    private const string SpanishCulture = "es";
    private const string TestPlayer = "Player";
    private const string LowercasePlayer = "player";
    private const string TestPassword = "password";
    private const string SecretPassword = "Secret8";
    private const string ValidPassword = "ValidPassword9";
    private const string SurrogatePrefix = "secret";
    private const string ValidCode = "012345";
    private const string BypassToken = "bypass";
    private const string PendingToken = "pending";
    private const string TestSessionToken = "test-session";
    private const string PrivateDetail = "Private detail";
    private const string TestDetail = "Test";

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
    public void ConfirmLanguageCommand_InvalidSelection_KeepsOverlayVisible(string? code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = code;

        model.ConfirmLanguageCommand.Execute(null);

        Assert.IsTrue(model.IsLanguageOverlayVisible);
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
    public void ConfirmLanguageCommand_InvalidSelection_ShowsErrorMessage(string? code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = code;

        model.ConfirmLanguageCommand.Execute(null);

        Assert.AreEqual(
            AuthenticationMessages.GetText("Lang_Err_InvalidSelection"),
            model.LanguageErrorMessage);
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
    public void ConfirmLanguageCommand_InvalidSelection_DoesNotNavigate(string? code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = code;

        model.ConfirmLanguageCommand.Execute(null);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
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
    public void ConfirmLanguageCommand_InvalidSelection_PreservesCurrentCulture(string? code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = code;

        model.ConfirmLanguageCommand.Execute(null);

        Assert.AreSame(_originalCulture, CultureInfo.CurrentCulture);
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
    public void ConfirmLanguageCommand_InvalidSelection_PreservesCurrentUiCulture(string? code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = code;

        model.ConfirmLanguageCommand.Execute(null);

        Assert.AreSame(_originalUiCulture, CultureInfo.CurrentUICulture);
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
    public void ConfirmLanguageCommand_InvalidSelection_PreservesDefaultCulture(string? code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = code;

        model.ConfirmLanguageCommand.Execute(null);

        Assert.AreSame(_originalDefaultCulture, CultureInfo.DefaultThreadCurrentCulture);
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
    public void ConfirmLanguageCommand_InvalidSelection_PreservesDefaultUiCulture(string? code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = code;

        model.ConfirmLanguageCommand.Execute(null);

        Assert.AreSame(_originalDefaultUiCulture, CultureInfo.DefaultThreadCurrentUICulture);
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
    public void ConfirmLanguageCommand_InvalidSelection_PreservesResourceCulture(string? code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = code;

        model.ConfirmLanguageCommand.Execute(null);

        Assert.AreSame(_originalResourceCulture, Resources.Culture);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void ConfirmLanguageCommand_CorrectedSelection_SetsCurrentCulture(string code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ApplyCorrectedLanguage(model, code);

        Assert.AreEqual(code, CultureInfo.CurrentCulture.Name);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void ConfirmLanguageCommand_CorrectedSelection_SetsCurrentUiCulture(string code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ApplyCorrectedLanguage(model, code);

        Assert.AreEqual(code, CultureInfo.CurrentUICulture.Name);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void ConfirmLanguageCommand_CorrectedSelection_SetsDefaultCulture(string code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ApplyCorrectedLanguage(model, code);

        Assert.AreEqual(code, CultureInfo.DefaultThreadCurrentCulture?.Name);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void ConfirmLanguageCommand_CorrectedSelection_SetsDefaultUiCulture(string code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ApplyCorrectedLanguage(model, code);

        Assert.AreEqual(code, CultureInfo.DefaultThreadCurrentUICulture?.Name);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void ConfirmLanguageCommand_CorrectedSelection_SetsResourceCulture(string code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ApplyCorrectedLanguage(model, code);

        Assert.AreEqual(code, Resources.Culture?.Name);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void ConfirmLanguageCommand_CorrectedSelection_HidesOverlay(string code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ApplyCorrectedLanguage(model, code);

        Assert.IsFalse(model.IsLanguageOverlayVisible);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void ConfirmLanguageCommand_CorrectedSelection_ClearsErrorMessage(string code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ApplyCorrectedLanguage(model, code);

        Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void ConfirmLanguageCommand_CorrectedSelection_RefreshesLoginView(string code)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ApplyCorrectedLanguage(model, code);

        CollectionAssert.AreEqual(
            new string[] { nameof(INavigationService.RefreshLoginView) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    [DataRow("es-MX", "es")]
    [DataRow("en-US", "en")]
    [DataRow("de-DE", "de")]
    [DataRow("fr-FR", "en")]
    [DataRow("", "en")]
    public void ChangeLanguageCommand_CurrentCulture_SelectsSupportedLanguage(
        string cultureName,
        string expected)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);

        model.ChangeLanguageCommand.Execute(null);

        Assert.AreEqual(expected, model.SelectedCultureCode);
    }

    [TestMethod]
    [DataRow("es-MX")]
    [DataRow("en-US")]
    [DataRow("de-DE")]
    [DataRow("fr-FR")]
    [DataRow("")]
    public void ChangeLanguageCommand_CurrentCulture_ShowsOverlay(string cultureName)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);

        model.ChangeLanguageCommand.Execute(null);

        Assert.IsTrue(model.IsLanguageOverlayVisible);
    }

    [TestMethod]
    [DataRow("es-MX")]
    [DataRow("en-US")]
    [DataRow("de-DE")]
    [DataRow("fr-FR")]
    [DataRow("")]
    public void ChangeLanguageCommand_CurrentCulture_LeavesErrorEmpty(string cultureName)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);

        model.ChangeLanguageCommand.Execute(null);

        Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
    }

    [TestMethod]
    public void CancelLanguageCommand_AfterError_HidesOverlay()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(MexicanSpanishCulture);
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = InvalidCulture;
        model.ConfirmLanguageCommand.Execute(null);

        model.CancelLanguageCommand.Execute(null);

        Assert.IsFalse(model.IsLanguageOverlayVisible);
    }

    [TestMethod]
    public void ChangeLanguageCommand_ReopenedSelector_ResetsSelection()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(MexicanSpanishCulture);
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ReopenLanguageSelectorAfterError(model);

        Assert.AreEqual(SpanishCulture, model.SelectedCultureCode);
    }

    [TestMethod]
    public void ChangeLanguageCommand_ReopenedSelector_ClearsError()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(MexicanSpanishCulture);
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ReopenLanguageSelectorAfterError(model);

        Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
    }

    [TestMethod]
    public void ChangeLanguageCommand_ReopenedSelector_ShowsOverlay()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(MexicanSpanishCulture);
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ReopenLanguageSelectorAfterError(model);

        Assert.IsTrue(model.IsLanguageOverlayVisible);
    }

    [TestMethod]
    public void ChangeLanguageCommand_ReopenedSelector_PreservesUiCulture()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(MexicanSpanishCulture);
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);
        ReopenLanguageSelectorAfterError(model);

        Assert.AreEqual(MexicanSpanishCulture, CultureInfo.CurrentUICulture.Name);
    }

    [TestMethod]
    public async Task SubmitCommand_DirectSuccessWithoutCode_DoesNotSetSessionContextAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromResult(new LoginAttemptResult
            {
                Status = LoginAttemptStatus.Success,
                SessionToken = BypassToken
            }));
        using LoginViewModel model = CreateModel(navigation, authentication, TestPlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, SecretPassword);

        Assert.IsNull(((RecordingNavigationProxy)navigation).SessionContext);
    }

    [TestMethod]
    public async Task SubmitCommand_DirectSuccessWithoutCode_DoesNotOpenDialogAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromResult(new LoginAttemptResult
            {
                Status = LoginAttemptStatus.Success,
                SessionToken = BypassToken
            }));
        using LoginViewModel model = CreateModel(navigation, authentication, TestPlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, SecretPassword);

        Assert.IsNull(model.CurrentDialogViewModel);
    }

    [TestMethod]
    [DataRow(StatusCode.DeadlineExceeded, "Login_Err_Unconfirmed")]
    [DataRow(StatusCode.Unavailable, "Login_Err_Unconfirmed")]
    public async Task SubmitCommand_TransportFailure_ShowsUnconfirmedMessageAsync(
        StatusCode statusCode,
        string expectedResourceKey)
    {
        INavigationService navigation = CreateNavigation();
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromException<LoginAttemptResult>(
                new RpcException(new Status(statusCode, TestDetail))));
        using LoginViewModel viewModel = CreateModel(navigation, authentication, LowercasePlayer);

        await CommandExecution.ExecuteAsync(viewModel.SubmitCommand, TestPassword);

        Assert.AreEqual(
            Resources.ResourceManager.GetString(
                expectedResourceKey,
                CultureInfo.CurrentUICulture),
            viewModel.LoginMessage);
    }

    [TestMethod]
    public async Task SubmitCommand_UnconfirmedResponse_ShowsSignInConnectionMessageAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromResult(new LoginAttemptResult
            {
                Status = LoginAttemptStatus.Unconfirmed
            }));
        using LoginViewModel model = CreateModel(navigation, authentication, LowercasePlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, TestPassword);

        Assert.AreEqual(
            AuthenticationMessages.GetText("Login_Err_Unconfirmed"),
            model.LoginMessage);
    }

    [TestMethod]
    [DataRow(0xD800)]
    [DataRow(0xDBFF)]
    [DataRow(0xDC00)]
    [DataRow(0xDFFF)]
    public async Task SubmitCommand_UnpairedSurrogate_DoesNotSendRequestAsync(int code)
    {
        INavigationService navigation = CreateNavigation();
        bool requested = false;
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
        {
            requested = true;
            return Task.FromResult(new LoginAttemptResult());
        });
        using LoginViewModel model = CreateModel(navigation, authentication, TestPlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, SurrogatePrefix + (char)code);

        Assert.IsFalse(requested);
    }

    [TestMethod]
    [DataRow(0xD800)]
    [DataRow(0xDBFF)]
    [DataRow(0xDC00)]
    [DataRow(0xDFFF)]
    public async Task SubmitCommand_UnpairedSurrogate_ShowsInvalidCredentialsMessageAsync(
        int code)
    {
        INavigationService navigation = CreateNavigation();
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromResult(new LoginAttemptResult()));
        using LoginViewModel model = CreateModel(navigation, authentication, TestPlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, SurrogatePrefix + (char)code);

        Assert.AreEqual(
            AuthenticationMessages.GetText("LoginVerification_Result_InvalidCredentials"),
            model.LoginMessage);
    }

    [TestMethod]
    [DataRow(0xD800)]
    [DataRow(0xDBFF)]
    [DataRow(0xDC00)]
    [DataRow(0xDFFF)]
    public async Task SubmitCommand_UnpairedSurrogate_DoesNotOpenDialogAsync(int code)
    {
        INavigationService navigation = CreateNavigation();
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromResult(new LoginAttemptResult()));
        using LoginViewModel model = CreateModel(navigation, authentication, TestPlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, SurrogatePrefix + (char)code);

        Assert.IsNull(model.CurrentDialogViewModel);
    }

    [TestMethod]
    [DataRow(0xD800)]
    [DataRow(0xDBFF)]
    [DataRow(0xDC00)]
    [DataRow(0xDFFF)]
    public async Task SubmitCommand_UnpairedSurrogate_DoesNotNavigateAsync(int code)
    {
        INavigationService navigation = CreateNavigation();
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromResult(new LoginAttemptResult()));
        using LoginViewModel model = CreateModel(navigation, authentication, TestPlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, SurrogatePrefix + (char)code);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    public async Task Dispose_PendingLoginSuccess_CancelsRequestTokenAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<LoginAttemptResult> pendingResponse = CreatePendingResult();
        CancellationToken requestToken = default;
        StubAuthenticationClient authentication = new StubAuthenticationClient(token =>
        {
            requestToken = token;
            return pendingResponse.Task;
        });
        using LoginViewModel viewModel = CreateModel(navigation, authentication, LowercasePlayer);
        Task command = CommandExecution.ExecuteAsync(viewModel.SubmitCommand, TestPassword);

        viewModel.Dispose();
        pendingResponse.SetResult(new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Success
        });
        await command;

        Assert.IsTrue(requestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingLoginSuccess_DoesNotNavigateToMainWindowAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<LoginAttemptResult> pendingResponse = CreatePendingResult();
        StubAuthenticationClient authentication = new StubAuthenticationClient(
            _ => pendingResponse.Task);
        using LoginViewModel viewModel = CreateModel(navigation, authentication, LowercasePlayer);
        Task command = CommandExecution.ExecuteAsync(viewModel.SubmitCommand, TestPassword);

        viewModel.Dispose();
        pendingResponse.SetResult(new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Success
        });
        await command;

        Assert.IsFalse(((RecordingNavigationProxy)navigation).Calls
            .Contains(nameof(INavigationService.NavigateToMainWindow)));
    }

    [TestMethod]
    public async Task SubmitCommand_ConfirmedCode_PreservesPlayerNameAsync()
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateModel(
            navigation,
            CreateChallengeAndSuccessClient(),
            TestPlayer);

        await ConfirmLoginCodeAsync(model);

        Assert.AreEqual(
            TestPlayer,
            ((RecordingNavigationProxy)navigation).SessionContext?.PlayerName);
    }

    [TestMethod]
    public async Task SubmitCommand_ConfirmedCode_PreservesSessionTokenAsync()
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateModel(
            navigation,
            CreateChallengeAndSuccessClient(),
            TestPlayer);

        await ConfirmLoginCodeAsync(model);

        Assert.AreEqual(
            TestSessionToken,
            ((RecordingNavigationProxy)navigation).SessionContext?.SessionToken);
    }

    [TestMethod]
    public async Task SubmitCommand_ConfirmedCode_SetsIsGuestToFalseAsync()
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateModel(
            navigation,
            CreateChallengeAndSuccessClient(),
            TestPlayer);

        await ConfirmLoginCodeAsync(model);

        Assert.IsFalse(((RecordingNavigationProxy)navigation).SessionContext!.IsGuest);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    public async Task SubmitCommand_DatabaseFailure_ShowsServerDiagnosticAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromException<LoginAttemptResult>(failure));
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateModel(navigation, authentication, TestPlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, ValidPassword);

        Assert.AreEqual(ClientFailureMessages.GetMessage(failure), model.LoginMessage);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    public async Task SubmitCommand_DatabaseFailure_KeepsCredentialsEditableAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromException<LoginAttemptResult>(failure));
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateModel(navigation, authentication, TestPlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, ValidPassword);

        Assert.IsTrue(model.CanEditCredentials);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    public async Task SubmitCommand_DatabaseFailure_DoesNotNavigateAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromException<LoginAttemptResult>(failure));
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateModel(navigation, authentication, TestPlayer);

        await CommandExecution.ExecuteAsync(model.SubmitCommand, ValidPassword);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    [DataRow(ClientFailureReason.SessionExpired, "Connection_Err_SessionExpired")]
    [DataRow(ClientFailureReason.CredentialRevoked, "Connection_Err_CredentialRevoked")]
    [DataRow(ClientFailureReason.GuestIdentityInvalid, "Connection_Err_GuestIdentityInvalid")]
    public void ShowSessionExpiredMessage_ConfirmedReason_PreservesSpecificMessage(
        ClientFailureReason reason,
        string resourceKey)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);

        model.ShowSessionExpiredMessage(reason);

        Assert.AreEqual(
            Resources.ResourceManager.GetString(resourceKey, CultureInfo.CurrentUICulture),
            model.LoginMessage);
    }

    private static INavigationService CreateNavigation()
    {
        return DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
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
        IAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromResult(new LoginAttemptResult()));
        IRegistrationClient registration = new StubRegistrationClient(_ =>
            Task.FromResult(new RegisterAccountResponse()));
        return new LoginViewModel(
            navigation,
            authentication,
            CreateDialogFactory(registration));
    }

    private static LoginViewModel CreateModel(
        INavigationService navigation,
        IAuthenticationClient authentication,
        string identifier)
    {
        IRegistrationClient registration = new StubRegistrationClient(_ =>
            Task.FromResult(new RegisterAccountResponse()));
        return new LoginViewModel(
            navigation,
            authentication,
            CreateDialogFactory(registration))
        {
            Identifier = identifier
        };
    }

    private static StubAuthenticationClient CreateChallengeAndSuccessClient()
    {
        StubAuthenticationClient authentication = new StubAuthenticationClient(_ =>
            Task.FromResult(new LoginAttemptResult
            {
                Status = LoginAttemptStatus.ChallengeRequired,
                ChallengeToken = PendingToken
            }));
        authentication.Verify = _ => Task.FromResult(new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Success,
            UserName = TestPlayer,
            SessionToken = TestSessionToken
        });
        return authentication;
    }

    private static TaskCompletionSource<LoginAttemptResult> CreatePendingResult()
    {
        return new TaskCompletionSource<LoginAttemptResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static RpcException CreateDatabaseFailure(string code)
    {
        return new RpcException(
            new Status(StatusCode.FailedPrecondition, PrivateDetail),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
    }

    private static void ApplyCorrectedLanguage(LoginViewModel model, string code)
    {
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = InvalidCulture;
        model.ConfirmLanguageCommand.Execute(null);
        model.SelectedCultureCode = code;
        model.ConfirmLanguageCommand.Execute(null);
    }

    private static void ReopenLanguageSelectorAfterError(LoginViewModel model)
    {
        model.ChangeLanguageCommand.Execute(null);
        model.SelectedCultureCode = InvalidCulture;
        model.ConfirmLanguageCommand.Execute(null);
        model.CancelLanguageCommand.Execute(null);
        model.ChangeLanguageCommand.Execute(null);
    }

    private static async Task ConfirmLoginCodeAsync(LoginViewModel model)
    {
        await CommandExecution.ExecuteAsync(model.SubmitCommand, TestPassword);
        LoginVerificationDialogViewModel verification =
            (LoginVerificationDialogViewModel)model.CurrentDialogViewModel!;
        verification.Code = ValidCode;
        await CommandExecution.ExecuteAsync(verification.ConfirmCommand, null);
    }
}