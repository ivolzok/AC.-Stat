using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Tests.TestSupport;

internal sealed class RecordingLogger<T> : ILogger<T>
{
    internal sealed record Entry(
        LogLevel Level,
        string Message,
        IReadOnlyDictionary<string, object?> Properties);

    private readonly ConcurrentQueue<Entry> _entries = new();
    public Entry[] Entries => _entries.ToArray();
    internal Action<Entry>? OnEntry { get; init; }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var properties = state is IEnumerable<KeyValuePair<string, object?>> values
            ? values.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal)
            : new Dictionary<string, object?>(StringComparer.Ordinal);
        var entry = new Entry(logLevel, formatter(state, exception), properties);
        _entries.Enqueue(entry);
        OnEntry?.Invoke(entry);
    }
}
