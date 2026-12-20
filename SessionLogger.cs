using System.Text;
namespace LarmPdf.Core;

public sealed class SessionLogger : IDisposable
{
    private readonly StreamWriter _writer;
    private readonly object _sync = new();
    public string LogPath { get; }

    public SessionLogger(string sessionId)
    {
        Directory.CreateDirectory(OutputStore.Logs);
        LogPath = Path.Combine(OutputStore.Logs, $"{sessionId}.log");
        _writer = new StreamWriter(new FileStream(LogPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false)) { AutoFlush = true };
    }

    public void Write(string category, string message)
    {
        lock (_sync) _writer.WriteLine($"{DateTimeOffset.Now:O} [{category}] {message}");
    }
    public void Dispose() => _writer.Dispose();
}
