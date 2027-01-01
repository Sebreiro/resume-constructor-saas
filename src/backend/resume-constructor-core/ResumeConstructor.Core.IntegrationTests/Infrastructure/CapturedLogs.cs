using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// A logger provider that keeps every log entry of a test host in memory, so a test can read what the host
/// logged. A test adds it to the services of the host as an <see cref="ILoggerProvider"/>.
/// </summary>
internal sealed class CapturedLogs : ILoggerProvider
{
    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName)
    {
        return new CategoryLogger(entries: _entries, category: categoryName);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _entries.Clear();
    }

    /// <summary>Finds the entries written so far by the loggers of one category, oldest first.</summary>
    /// <param name="category">The logger category.</param>
    /// <returns>The entries of the category.</returns>
    internal IReadOnlyList<CapturedLogEntry> InCategory(string category)
    {
        return
        [
            .. _entries.Where(predicate: entry => string.Equals(
                    a: entry.Category,
                    b: category,
                    comparisonType: StringComparison.Ordinal)),
        ];
    }

    /// <summary>
    /// Finds the entries written so far by the loggers of one namespace, oldest first: the loggers whose category
    /// is the namespace or starts with it and a dot.
    /// </summary>
    /// <param name="rootNamespace">The namespace, such as the root namespace of a project.</param>
    /// <returns>The entries of every category in the namespace.</returns>
    internal IReadOnlyList<CapturedLogEntry> InNamespace(string rootNamespace)
    {
        return
        [
            .. _entries.Where(predicate: entry => string.Equals(
                    a: entry.Category,
                    b: rootNamespace,
                    comparisonType: StringComparison.Ordinal)
                    || entry.Category.StartsWith(value: $"{rootNamespace}.", comparisonType: StringComparison.Ordinal)),
        ];
    }

    /// <summary>
    /// Finds the request lines written so far, oldest first: the entries of the request log, which holds one
    /// line for a request, with its method, its path and its status code.
    /// </summary>
    /// <returns>The request lines.</returns>
    internal IReadOnlyList<CapturedLogEntry> RequestLines()
    {
        return InCategory(category: RequestLogCategory);
    }

    /// <summary>
    /// Forgets every entry written so far. A host writes while it starts: right after its start the identity
    /// adapter loads the configuration of its provider, which on a test host is a request or two to the host
    /// itself, each with its request line, and a warning when the provider is not reached. A test that counts
    /// what its own calls wrote first takes a client or the services of its host, which starts the host and
    /// returns only after that load has ended, and then calls this method.
    /// </summary>
    internal void ForgetTheStart()
    {
        _entries.Clear();
    }

    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";

    private readonly ConcurrentQueue<CapturedLogEntry> _entries = new();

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
            _entries.Enqueue(item: new CapturedLogEntry(
                    category: _category,
                    level: logLevel,
                    eventId: eventId.Id,
                    values: Values(state: state)));
        }

        internal CategoryLogger(ConcurrentQueue<CapturedLogEntry> entries, string category)
        {
            _entries = entries;
            _category = category;
        }

        private readonly ConcurrentQueue<CapturedLogEntry> _entries;
        private readonly string _category;

        private static KeyValuePair<string, string?>[] Values<TState>(TState state)
        {
            if (state is not IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                return [];
            }

            return
            [
                .. pairs.Select(selector: pair => KeyValuePair.Create(
                        key: pair.Key,
                        value: Convert.ToString(value: pair.Value, provider: CultureInfo.InvariantCulture))),
            ];
        }
    }
}
