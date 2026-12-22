using System.Diagnostics;
using System.Globalization;
using System.Threading.Channels;

namespace AtariGo.Server.Infrastructure.Diagnostics;

public sealed class ServerLogFileWriter : IAsyncDisposable
{
    private const int QueueCapacity = 512;
    private const int WriteBufferSize = 4096;
    private readonly string _path;
    private readonly Channel<string> _entries = Channel.CreateBounded<string>(QueueCapacity);
    private readonly Task _writeTask;
    private int _hasReportedQueueFailure;

    public ServerLogFileWriter(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        string timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmssfff",
            CultureInfo.InvariantCulture);
        _path = Path.Combine(directory, $"server-{timestamp}-{Environment.ProcessId}.log");
        _writeTask = WriteEntriesAsync();
    }

    public void Enqueue(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!_entries.Writer.TryWrite(entry)
            && Interlocked.Exchange(ref _hasReportedQueueFailure, 1) == 0)
        {
            WriteFallback("Server log file could not accept an entry. Check the console.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        _entries.Writer.TryComplete();
        await _writeTask.ConfigureAwait(false);
    }

    private async Task WriteEntriesAsync()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            await using var writer = new StreamWriter(new FileStream(_path, FileMode.CreateNew,
                FileAccess.Write, FileShare.Read, WriteBufferSize, FileOptions.Asynchronous));
            await foreach (string entry in _entries.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                await writer.WriteLineAsync(entry).ConfigureAwait(false);
                await writer.FlushAsync().ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Interlocked.Exchange(ref _hasReportedQueueFailure, 1);
            _entries.Writer.TryComplete();
            WriteFallback($"Server log file write failed: {exception.GetType().Name}.");
        }
    }

    private static void WriteFallback(string message)
    {
        try
        {
            Console.Error.WriteLine(message);
        }
        catch (IOException)
        {
            Debug.WriteLine(message);
        }
    }
}
