using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.Extensions.Logging;
using Shouldly;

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

    /// <summary>The text between two parts of the text of an entry.</summary>
    internal const string Separator = " | ";

    /// <summary>Gets the entries written so far, oldest first.</summary>
    internal IReadOnlyList<LoggedEntry> Entries
    {
        get { return [.. _entries]; }
    }

    /// <summary>
    /// Expects that no entry holds a secret. A failure names the secret and the entry that holds it, and prints
    /// neither the value nor the text. A secret without a value would be found nowhere, so it fails too.
    /// </summary>
    /// <param name="entries">The entries to look through; an empty list proves nothing and fails.</param>
    /// <param name="secrets">The values that no entry may hold.</param>
    internal static void ShouldHoldNone(IReadOnlyList<LoggedEntry> entries, IReadOnlyList<LoggedSecret> secrets)
    {
        entries.Count.ShouldBeGreaterThan(expected: 0);
        secrets.Count.ShouldBeGreaterThan(expected: 0);
        string[] withoutAValue =
        [
            .. secrets.Where(predicate: secret => string.IsNullOrWhiteSpace(value: secret.Value))
                    .Select(selector: secret => secret.Name),
        ];
        withoutAValue.ShouldBeEmpty();
        string[] found =
        [
            .. secrets.SelectMany(selector: secret => entries
                    .Where(predicate: entry => entry.Holds(secret: secret))
                    .Select(selector: entry => $"{secret.Name} in {entry.Describe()}")),
        ];
        found.ShouldBeEmpty();
    }

    /// <summary>
    /// Finds the entries written so far by the loggers of one namespace, oldest first: the loggers whose
    /// category starts with the namespace and a dot.
    /// </summary>
    /// <param name="rootNamespace">The namespace, such as the root namespace of a project.</param>
    /// <returns>The entries of every category in the namespace.</returns>
    internal IReadOnlyList<LoggedEntry> InNamespace(string rootNamespace)
    {
        return
        [
            .. _entries.Where(predicate: entry => entry.Category.StartsWith(
                    value: rootNamespace + ".",
                    comparisonType: StringComparison.Ordinal)),
        ];
    }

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
