using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Sebreiro.CodeRules.Analyzers.Tests.Verification;

/// <summary>
/// Runs one structure-rule subject through <see cref="CompilationVerifier"/>. Expected diagnostics are written as
/// markup in the sources, for example <c>{|SCR0013:Name|}</c>, with exact spans.
/// </summary>
internal static class StructureVerifier
{
    /// <summary>
    /// Verifies that <typeparamref name="TAnalyzer"/> reports exactly the diagnostics marked up in the primary
    /// source and in every other file. The analyzer options are served to every tree.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer under test.</typeparam>
    /// <param name="source">The primary source, compiled as <c>Subject.cs</c>.</param>
    /// <param name="options">The analyzer options of every tree, or <see langword="null"/> for none.</param>
    /// <param name="otherFiles">More files of the same compilation, or <see langword="null"/> for none.</param>
    /// <param name="generated">Whether the primary source is generated code.</param>
    /// <param name="message">A message one diagnostic must carry, or <see langword="null"/>.</param>
    /// <returns>A task that completes when the verification has run.</returns>
    internal static async Task VerifyAsync<TAnalyzer>(
            string source,
            IReadOnlyDictionary<string, string>? options = null,
            IReadOnlyList<CompilationVerifier.SubjectFile>? otherFiles = null,
            bool generated = false,
            string? message = null)
            where TAnalyzer : DiagnosticAnalyzer, new()
    {
        (string text, CompilationVerifier.Expected[] primary) = ParseMarkup(source: source, path: "Subject.cs");
        var expected = new List<CompilationVerifier.Expected>(collection: primary);
        var files = new List<CompilationVerifier.SubjectFile>();
        foreach (CompilationVerifier.SubjectFile file in otherFiles ?? [])
        {
            (string clean, CompilationVerifier.Expected[] more) = ParseMarkup(source: file.Text, path: file.Path);
            files.Add(item: new CompilationVerifier.SubjectFile(
                    path: file.Path,
                    text: clean,
                    generated: file.Generated));
            expected.AddRange(collection: more);
        }

        await CompilationVerifier.VerifyAsync(
                source: text,
                expected: [.. expected],
                analyzer: new TAnalyzer(),
                generated: generated,
                message: message,
                options: options,
                otherFiles: files).ConfigureAwait(continueOnCapturedContext: false);
    }

    private static (string Text, CompilationVerifier.Expected[] Expected) ParseMarkup(string source, string path)
    {
        var clean = new StringBuilder();
        var marks = new List<(string Id, int Start, int End)>();
        for (int i = 0; i < source.Length;)
        {
            if (!source.AsSpan(start: i).StartsWith(value: "{|", comparisonType: StringComparison.Ordinal))
            {
                clean.Append(value: source[i++]);
                continue;
            }

            int colon = source.IndexOf(value: ':', startIndex: i);
            int close = source.IndexOf(value: "|}", startIndex: colon, comparisonType: StringComparison.Ordinal);
            if (colon < 0 || close < 0)
            {
                throw new InvalidOperationException(message: "Invalid expected diagnostic markup");
            }

            string id = source[(i + 2)..colon];
            int start = clean.Length;
            clean.Append(value: source.AsSpan(start: colon + 1, length: close - colon - 1));
            marks.Add(item: (id, start, clean.Length));
            i = close + 2;
        }

        string text = clean.ToString();
        TextLineCollection lines = SourceText.From(text: text).Lines;
        var expected = new List<CompilationVerifier.Expected>();
        foreach ((string Id, int Start, int End) mark in marks)
        {
            LinePosition start = lines.GetLinePosition(position: mark.Start);
            LinePosition end = lines.GetLinePosition(position: mark.End);
            expected.Add(item: new CompilationVerifier.Expected(id: mark.Id, severity: DiagnosticSeverity.Error,
                    file: path, line: start.Line + 1, column: start.Character + 1, endLine: end.Line
                            + 1, endColumn: end.Character + 1));
        }

        return (text, [.. expected]);
    }
}
