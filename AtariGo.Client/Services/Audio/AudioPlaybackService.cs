using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace AtariGo.Client.Services.Audio;

public sealed class AudioPlaybackService : IDisposable
{
    private const string MenuMusicPath = "Assets/Audio/Music/menu_theme.wav";
    private const string GameMusicPath = "Assets/Audio/Music/game_theme.wav";
    private const string StoneSoundPath = "Assets/Audio/Sounds/stone_placed.wav";
    private const double MusicVolume = 0.35;
    private const double SoundVolume = 0.8;

    private readonly MediaPlayer _music = new MediaPlayer();
    private readonly MediaPlayer _sound = new MediaPlayer();
    private readonly HashSet<string> _failedFiles =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private string? _musicPath;
    private bool _isDisposed;

    public AudioPlaybackService()
    {
        _music.Volume = MusicVolume;
        _sound.Volume = SoundVolume;
        _music.MediaEnded += OnMusicEnded;
        _music.MediaFailed += OnMediaFailed;
        _sound.MediaFailed += OnMediaFailed;
    }

    public bool IsMusicEnabled { get; private set; } = true;

    public bool IsSoundEffectsEnabled { get; private set; } = true;

    public void SetGameMusic(bool isInGame)
    {
        string path = isInGame ? GameMusicPath : MenuMusicPath;
        if (_isDisposed || _musicPath == path)
        {
            return;
        }
        if (_musicPath is null)
        {
            OpenMedia(_sound, StoneSoundPath);
        }
        _musicPath = path;
        _music.Close();
        if (OpenMedia(_music, path) && IsMusicEnabled)
        {
            PlayMedia(_music, restart: false);
        }
    }

    public void SetOptions(bool musicEnabled, bool soundEffectsEnabled)
    {
        if (_isDisposed)
        {
            return;
        }
        bool musicChanged = IsMusicEnabled != musicEnabled;
        IsMusicEnabled = musicEnabled;
        IsSoundEffectsEnabled = soundEffectsEnabled;
        if (musicChanged)
        {
            if (musicEnabled)
            {
                PlayMedia(_music, restart: false);
            }
            else
            {
                _music.Pause();
            }
        }
        if (!soundEffectsEnabled)
        {
            _sound.Stop();
        }
    }

    public void PlayStoneSound()
    {
        if (!_isDisposed && IsSoundEffectsEnabled)
        {
            if (_sound.Source is null)
            {
                OpenMedia(_sound, StoneSoundPath);
            }
            PlayMedia(_sound, restart: true);
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }
        _isDisposed = true;
        _music.MediaEnded -= OnMusicEnded;
        _music.MediaFailed -= OnMediaFailed;
        _sound.MediaFailed -= OnMediaFailed;
        _music.Close();
        _sound.Close();
    }

    private bool OpenMedia(MediaPlayer player, string relativePath)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, relativePath));
        if (_failedFiles.Contains(path))
        {
            return false;
        }
        if (!File.Exists(path))
        {
            ReportFailure(path, "The audio file is missing or inaccessible.");
            return false;
        }
        try
        {
            player.Open(new Uri(path));
            return true;
        }
        catch (Exception exception) when (IsPlaybackFailure(exception))
        {
            ReportFailure(path, $"{exception.GetType().Name}: {exception.Message}");
            return false;
        }
    }

    private void PlayMedia(MediaPlayer player, bool restart)
    {
        string? path = player.Source?.LocalPath;
        if (path is null || _failedFiles.Contains(path))
        {
            return;
        }
        try
        {
            if (restart)
            {
                player.Position = TimeSpan.Zero;
            }
            player.Play();
        }
        catch (Exception exception) when (IsPlaybackFailure(exception))
        {
            ReportFailure(path, $"{exception.GetType().Name}: {exception.Message}");
        }
    }

    private void OnMusicEnded(object? sender, EventArgs eventArgs)
    {
        if (!_isDisposed && IsMusicEnabled)
        {
            PlayMedia(_music, restart: true);
        }
    }

    private void OnMediaFailed(object? sender, ExceptionEventArgs eventArgs)
    {
        if (!_isDisposed && sender is MediaPlayer player)
        {
            Exception exception = eventArgs.ErrorException;
            ReportFailure(player.Source?.LocalPath ?? "unavailable",
                $"{exception.GetType().Name}: {exception.Message}");
            player.Close();
        }
    }

    private void ReportFailure(string path, string reason)
    {
        if (_failedFiles.Add(path))
        {
            Trace.TraceError("Audio playback failed. File: {0}. Reason: {1}", path, reason);
        }
    }

    private static bool IsPlaybackFailure(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException or NotSupportedException
            or InvalidOperationException or COMException;
    }
}
