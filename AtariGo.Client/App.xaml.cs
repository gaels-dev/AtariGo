using System.Globalization;
using System.Windows;
using System.Windows.Threading;

using AtariGo.Client.Shared.Services.Audio;
using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Client.Shared.Services.Transport;

namespace AtariGo.Client
{
    public partial class App : Application
    {
        private const int InvalidConfigurationExitCode = 1;
        private const int UnexpectedFailureExitCode = 2;

        private ClientDiagnostics? _diagnostics;
        private GrpcClientConnection? _grpcConnection;
        private readonly UnhandledFailureHandler _unhandledFailureHandler = new();

        public AudioPlaybackService AudioPlayback { get; } = new AudioPlaybackService();

        private static string GetLocalizedMessage(string resourceKey)
        {
            return AtariGo.Client.Properties.Resources.ResourceManager.GetString(
                resourceKey,
                CultureInfo.CurrentUICulture) ?? resourceKey;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            _diagnostics = ClientDiagnostics.TryStart();
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            try
            {
                _grpcConnection = GrpcClientConnection.Shared;
            }
            catch (ArgumentException exception)
            {
                ClientDiagnostics.ReportFailure(exception, "Configure gRPC connection");
                MessageBox.Show(
                    GetLocalizedMessage("Connection_Err_InvalidAddress"),
                    GetLocalizedMessage("Connection_Title_ConfigurationError"),
                    MessageBoxButton.OK);
                Shutdown(InvalidConfigurationExitCode);
                return;
            }

            AudioPlayback.SetGameMusic(isInGame: false);
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                AudioPlayback.Dispose();
                _grpcConnection?.Dispose();
            }
            catch (Exception exception)
            {
                ClientDiagnostics.ReportFailure(exception, "Close Atari Go");
            }
            finally
            {
                DispatcherUnhandledException -= OnDispatcherUnhandledException;
                _diagnostics?.Dispose();
                base.OnExit(e);
            }
        }

        private void OnDispatcherUnhandledException(object sender,
            DispatcherUnhandledExceptionEventArgs eventArgs)
        {
            eventArgs.Handled = true;
            _unhandledFailureHandler.Handle(eventArgs.Exception, ShowUnexpectedFailure,
                ShutdownAfterUnexpectedFailure);
        }

        private void ShowUnexpectedFailure()
        {
            MessageBox.Show(GetLocalizedMessage("Connection_Err_RequestFailed"), "Atari Go",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void ShutdownAfterUnexpectedFailure()
        {
            Shutdown(UnexpectedFailureExitCode);
        }
    }
}
