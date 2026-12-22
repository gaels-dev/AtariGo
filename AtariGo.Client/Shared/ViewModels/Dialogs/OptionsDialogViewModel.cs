using System.Windows.Input;

using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Features.Authentication.Services;

namespace AtariGo.Client.Shared.ViewModels.Dialogs
{
    public class OptionsDialogViewModel : DialogViewModelBase
    {
        private bool _isMusicEnabled;
        private bool _isSoundEffectsEnabled;
        private string? _selectedLanguage;
        private string _languageErrorMessage = string.Empty;

        public OptionsDialogViewModel(bool musicEnabled = true, bool soundEffectsEnabled = true)
            : base("Options")
        {
            _isMusicEnabled = musicEnabled;
            _isSoundEffectsEnabled = soundEffectsEnabled;

            string currentCulture = Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;
            _selectedLanguage = currentCulture switch
            {
                "es" => "Español",
                "de" => "Deutsch",
                _ => "English"
            };

            Languages = new List<string> { "Español", "English", "Deutsch" };
            SaveAndCloseCommand = new RelayCommand(SaveAndClose);
        }

        public bool IsMusicEnabled
        {
            get => _isMusicEnabled;
            set => SetProperty(ref _isMusicEnabled, value);
        }

        public bool IsSoundEffectsEnabled
        {
            get => _isSoundEffectsEnabled;
            set => SetProperty(ref _isSoundEffectsEnabled, value);
        }

        public string? SelectedLanguage
        {
            get => _selectedLanguage;
            set
            {
                if (SetProperty(ref _selectedLanguage, value))
                {
                    LanguageErrorMessage = string.Empty;
                    OnPropertyChanged(nameof(SelectedCultureCode));
                }
            }
        }

        public string LanguageErrorMessage
        {
            get => _languageErrorMessage;
            private set => SetProperty(ref _languageErrorMessage, value);
        }

        public string SelectedCultureCode => SelectedLanguage switch
        {
            "Español" => "es",
            "English" => "en",
            "Deutsch" => "de",
            _ => string.Empty
        };

        public IReadOnlyList<string> Languages
        {
            get;
        }

        public ICommand SaveAndCloseCommand
        {
            get;
        }

        private void SaveAndClose()
        {
            if (string.IsNullOrEmpty(SelectedCultureCode))
            {
                LanguageErrorMessage = AuthenticationMessages.GetText("Lang_Err_InvalidSelection");
                return;
            }
            LanguageErrorMessage = string.Empty;
            Close(true);
        }
    }
}
