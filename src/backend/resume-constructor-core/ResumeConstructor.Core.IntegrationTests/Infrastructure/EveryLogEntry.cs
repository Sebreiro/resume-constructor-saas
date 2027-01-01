using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// A logger provider that keeps every entry of a host whole, at every level: what a test of secrecy reads. A
/// test adds it to the services of its host as an <see cref="ILoggerProvider"/>. It takes the scopes of the
/// host, so the values of the scopes around an entry are part of its text, as a log that writes scopes would
/// hold them. It keeps what reaches it: which levels a category writes is decided by the settings of the host
/// and by the rules the host sets in code. <see cref="CapturedLogs"/> is the other capture of the tests: it
/// keeps the named values of an entry apart, for a test that reads one value.
/// </summary>
internal sealed class EveryLogEntry : ILoggerProvider, ISupportExternalScope
{
    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName)
    {
        return new CategoryLogger(owner: this, category: categoryName);
    }

    /// <inheritdoc />
    public void SetScopeProvider(IExternalScopeProvider scopeProvider)
    {
        _scopes = scopeProvider;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _entries.Clear();
    }

    /// <summary>Gets the entries written so far, oldest first.</summary>
    internal IReadOnlyList<LoggedEntry> Entries
    {
        get { return [.. _entries]; }
    }

    private const string Separator = " | ";

    private readonly ConcurrentQueue<LoggedEntry> _entries = new();
    private IExternalScopeProvider? _scopes;

    private static void AppendValues(StringBuilder text, object? state)
    {
        if (state is not IEnumerable<KeyValuePair<string, object?>> pairs)
        {
            text.Append(value: Separator).Append(value: state);
            return;
        }

        foreach (KeyValuePair<string, object?> pair in pairs)
        {
            text.Append(value: Separator)
                    .Append(value: pair.Key)
                    .Append(value: '=')
                    .Append(value: Convert.ToString(value: pair.Value, provider: CultureInfo.InvariantCulture));
        }
    }

    private void Add<TState>(
            string category,
            LogLevel level,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
    {
        var text = new StringBuilder();
        text.Append(value: category).Append(value: Separator).Append(value: formatter(state, exception));
        AppendValues(text: text, state: state);
        if (exception is not null)
        {
            text.Append(value: Separator).Append(value: exception);
        }

        _scopes?.ForEachScope(
                callback: static (scope, builder) => AppendValues(text: builder, state: scope),
                state: text);
        _entries.Enqueue(item: new LoggedEntry(
                category: category,
                level: level,
                eventId: eventId.Id,
                text: text.ToString()));
    }

    private sealed class CategoryLogger : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
        {
            _owner.Add(
                    category: _category,
                    level: logLevel,
                    eventId: eventId,
                    state: state,
                    exception: exception,
                    formatter: formatter);
        }

        internal CategoryLogger(EveryLogEntry owner, string category)
        {
            _owner = owner;
            _category = category;
        }

        private readonly EveryLogEntry _owner;
        private readonly string _category;
    }
}
