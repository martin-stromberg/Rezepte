using Microsoft.Extensions.Logging;

namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// <see cref="ILogger{T}"/> test double that records every log entry so tests can assert
/// on emitted warnings, errors and messages.
/// </summary>
/// <typeparam name="T">The logger category type.</typeparam>
internal sealed class RecordingLogger<T> : ILogger<T>
{
    private readonly List<Entry> _entries = [];

    /// <summary>
    /// Gets the recorded log entries in emission order.
    /// </summary>
    public IReadOnlyList<Entry> Entries => _entries;

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        => _entries.Add(new Entry(logLevel, formatter(state, exception), exception));

    /// <summary>
    /// Returns <c>true</c> when an entry with the given level was recorded whose rendered
    /// message contains the given fragment.
    /// </summary>
    /// <param name="level">The expected log level.</param>
    /// <param name="messageFragment">A fragment the rendered message must contain.</param>
    /// <returns>Whether a matching entry exists.</returns>
    public bool Contains(LogLevel level, string messageFragment)
        => _entries.Any(e => e.Level == level && e.Message.Contains(messageFragment, StringComparison.Ordinal));

    /// <summary>
    /// A single recorded log entry.
    /// </summary>
    /// <param name="Level">The log level.</param>
    /// <param name="Message">The rendered message.</param>
    /// <param name="Exception">The logged exception, or <c>null</c>.</param>
    /// <returns>The result.</returns>
    internal sealed record Entry(LogLevel Level, string Message, Exception? Exception);
}
