using System.Diagnostics;
using System.Globalization;
using System.Windows;

using AtariGo.Client.Services.Audio;
using AtariGo.Client.Services.Diagnostics;
using AtariGo.Client.Services.Transport;

namespace AtariGo.Client
{
    public partial class App : Application
    {
        private const int InvalidConfigurationExitCode = 1;

        private ClientDiagnostics? _diagnostics;
        private GrpcClientConnection? _grpcConnection;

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
            try
            {
                _grpcConnection = GrpcClientConnection.Shared;
            }
            catch (ArgumentException exception)
            {
                Trace.TraceError("Invalid gRPC configuration: {0}", exception.Message);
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
            finally
            {
                _diagnostics?.Dispose();
                base.OnExit(e);
            }
        }
    }
}
