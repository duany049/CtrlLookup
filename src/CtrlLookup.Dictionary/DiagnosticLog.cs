namespace CtrlLookup.Dictionary;

/// <summary>Bounded, in-memory diagnostics shared by the lookup worker and the tray dialog.</summary>
public sealed class DiagnosticLog
{
    public const int Capacity = 200;
    private readonly Queue<string> _entries = new(Capacity);

    // Pass only fixed messages and safe metadata such as HTTP status codes. Never pass selected
    // text, settings values, server bodies or exception messages (which can contain URLs).
    public void Write(string message)
    {
        lock (_entries)
        {
            if (_entries.Count == Capacity) _entries.Dequeue();
            _entries.Enqueue($"{DateTimeOffset.Now:HH:mm:ss}  {message}");
        }
    }

    public string[] Snapshot()
    {
        lock (_entries) return _entries.ToArray();
    }
}
