using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;
using Xunit;

namespace Sebreiro.CodeRules.Analyzers.Tests.Verification;

/// <summary>
/// Compiles in-memory C# sources against the assemblies of the running .NET runtime and runs one analyzer over
/// them. Several files, files marked as generated code and analyzer options are supported, which the structure
/// rules need. Any unexpected compiler warning or error, analyzer diagnostic, severity or source location fails.
/// </summary>
internal static class CompilationVerifier
{
    internal static ImmutableArray<MetadataReference> References()
    {
        return _references.Value;
    }

    internal static async Task VerifyAsync(string source, Expected[] expected,
            IEnumerable<MetadataReference>? additionalReferences = null, DiagnosticAnalyzer? analyzer = null,
            OutputKind outputKind = OutputKind.DynamicallyLinkedLibrary, bool generated = false,
            string? message = null, string sourcePath = "Subject.cs",
            IReadOnlyDictionary<string, string>? options = null, IReadOnlyList<SubjectFile>? otherFiles = null)
    {
        ImmutableArray<MetadataReference> references = References().AddRange(items: additionalReferences ?? []);
        IReadOnlyList<SubjectFile> others = otherFiles ?? [];
        HashSet<string> generatedPaths = GeneratedPaths(sourcePath: sourcePath, generated: generated,
                others: others);
        var compilation = CSharpCompilation.Create(assemblyName: "CompilerProof",
                syntaxTrees: [Parse(text: source, path: sourcePath), ..others.Select(selector: file => Parse(
                        text: file.Text, path: file.Path))],
                references: references, options: new CSharpCompilationOptions(outputKind: outputKind,
                        nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: true)
                        .WithSyntaxTreeOptionsProvider(provider: new SubjectTreeOptions(
                                generatedPaths: generatedPaths)));
        ImmutableArray<Diagnostic> diagnostics = compilation.GetDiagnostics(cancellationToken: TestContext
                .Current.CancellationToken);
        if (analyzer is not null)
        {
            diagnostics = diagnostics.AddRange(items: await compilation.WithAnalyzers(analyzers: [analyzer],
                    options: new AnalyzerOptions(additionalFiles: [],
                            optionsProvider: new SubjectConfigProvider(generatedPaths: generatedPaths,
                                    options: options)))
                    .GetAnalyzerDiagnosticsAsync(cancellationToken: TestContext.Current.CancellationToken)
                    .ConfigureAwait(continueOnCapturedContext: false));
        }

        Match(diagnostics: diagnostics, expected: expected);
        if (message is not null && !diagnostics.Any(predicate: d => StringComparer.Ordinal.Equals(x: d
                .GetMessage(formatProvider: System.Globalization.CultureInfo.InvariantCulture), y: message)))
        {
            throw new InvalidOperationException(message: "Expected diagnostic message missing: " + message);
        }

        if (!expected.Any(predicate: d => d.Severity == DiagnosticSeverity.Error))
        {
            using var output = new MemoryStream();
            EmitResult emitted = compilation.Emit(peStream: output, cancellationToken: TestContext.Current
                    .CancellationToken);
            if (!emitted.Success)
            {
                throw new InvalidOperationException(message: "Emit failed: " + string.Join(separator: "; ",
                        values: emitted.Diagnostics));
            }
        }
    }

    internal static void Match(IEnumerable<Diagnostic> diagnostics, Expected[] expected)
    {
        Expected[] actual = [..diagnostics.Where(predicate: d => d.Severity is DiagnosticSeverity.Warning
                or DiagnosticSeverity.Error).Select(selector: d =>
                {
            FileLinePositionSpan span = d.Location.GetLineSpan();
            return new Expected(id: d.Id, severity: d.Severity, file: span.Path ?? "", line: span
                    .StartLinePosition.Line + 1, column: span.StartLinePosition.Character + 1, endLine: span
                            .EndLinePosition.Line + 1, endColumn: span.EndLinePosition.Character + 1);
                }).OrderBy(keySelector: d => d.ToString(), comparer: StringComparer.Ordinal)];
        Expected[] wanted = [.. expected.OrderBy(keySelector: d => d.ToString(), comparer: StringComparer.Ordinal)];
        if (!actual.SequenceEqual(other: wanted))
        {
            throw new InvalidOperationException(message: "DIAGNOSTIC_MISMATCH expected=" + string.Join(
                    separator: "; ", values: wanted.Select(selector: d => d.ToString())) + " actual=" + string
                            .Join(separator: "; ", values: actual.Select(selector: d => d.ToString())));
        }
    }

    private static readonly Lazy<ImmutableArray<MetadataReference>> _references = new(
            valueFactory: LoadReferences);

    private static ImmutableArray<MetadataReference> LoadReferences()
    {
        string paths = AppContext.GetData(name: "TRUSTED_PLATFORM_ASSEMBLIES") as string
                ?? throw new InvalidOperationException(message: "The runtime lists no platform assemblies");
        return [.. paths.Split(separator: Path.PathSeparator, options: StringSplitOptions.RemoveEmptyEntries)
                .Select(selector: path => (MetadataReference)MetadataReference.CreateFromFile(path: path))];
    }

    private static SyntaxTree Parse(string text, string path)
    {
        return CSharpSyntaxTree.ParseText(text: text, options: new CSharpParseOptions(
                languageVersion: LanguageVersion.CSharp14), path: path, cancellationToken: TestContext
                        .Current.CancellationToken);
    }

    private static HashSet<string> GeneratedPaths(string sourcePath, bool generated,
            IReadOnlyList<SubjectFile> others)
    {
        var paths = new HashSet<string>(comparer: StringComparer.Ordinal);
        if (generated)
        {
            paths.Add(item: sourcePath);
        }

        foreach (SubjectFile file in others.Where(predicate: other => other.Generated))
        {
            paths.Add(item: file.Path);
        }

        return paths;
    }

    /// <summary>One complete expected source diagnostic; coordinates are one-based.</summary>
    internal sealed record Expected
    {
        public string Id { get; init; }
        public DiagnosticSeverity Severity { get; init; }
        public string File { get; init; }
        public int Line { get; init; }
        public int Column { get; init; }
        public int EndLine { get; init; }
        public int EndColumn { get; init; }

        internal Expected(string id, DiagnosticSeverity severity, string file, int line, int column,
                int endLine, int endColumn)
        {
            Id = id;
            Severity = severity;
            File = file;
            Line = line;
            Column = column;
            EndLine = endLine;
            EndColumn = endColumn;
        }
    }

    /// <summary>One more source file of a subject compilation; it may be marked as generated code.</summary>
    internal sealed class SubjectFile
    {
        public string Path { get; init; }
        public string Text { get; init; }
        public bool Generated { get; init; }

        internal SubjectFile(string path, string text, bool generated = false)
        {
            Path = path;
            Text = text;
            Generated = generated;
        }
    }

    private sealed class SubjectConfigProvider : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions => _plain;

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree)
        {
            return _generatedPaths.Contains(item: tree.FilePath) ? _generated : _plain;
        }

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile)
        {
            return _plain;
        }

        internal SubjectConfigProvider(HashSet<string> generatedPaths, IReadOnlyDictionary<string, string>? options)
        {
            _generatedPaths = generatedPaths;
            _plain = new SubjectConfigOptions(generated: false, options: options);
            _generated = new SubjectConfigOptions(generated: true, options: options);
        }

        private readonly HashSet<string> _generatedPaths;
        private readonly SubjectConfigOptions _plain;
        private readonly SubjectConfigOptions _generated;
    }

    private sealed class SubjectConfigOptions : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [NotNullWhen(returnValue: true)] out string? value)
        {
            if (_generated && StringComparer.Ordinal.Equals(x: key, y: "generated_code"))
            {
                value = "true";
                return true;
            }

            if (_options is not null && _options.TryGetValue(key: key, value: out string? found))
            {
                value = found;
                return true;
            }

            value = null;
            return false;
        }

        internal SubjectConfigOptions(bool generated, IReadOnlyDictionary<string, string>? options)
        {
            _generated = generated;
            _options = options;
        }

        private readonly bool _generated;
        private readonly IReadOnlyDictionary<string, string>? _options;
    }

    private sealed class SubjectTreeOptions : SyntaxTreeOptionsProvider
    {
        public override GeneratedKind IsGenerated(SyntaxTree tree, System.Threading.CancellationToken cancellationToken)
        {
            return _generatedPaths.Contains(item: tree.FilePath) ? GeneratedKind.MarkedGenerated
                    : GeneratedKind.NotGenerated;
        }

        public override bool TryGetDiagnosticValue(SyntaxTree tree, string diagnosticId,
                System.Threading.CancellationToken cancellationToken, out ReportDiagnostic severity)
        {
            severity = ReportDiagnostic.Default;
            return false;
        }

        public override bool TryGetGlobalDiagnosticValue(string diagnosticId,
                System.Threading.CancellationToken cancellationToken, out ReportDiagnostic severity)
        {
            severity = ReportDiagnostic.Default;
            return false;
        }

        internal SubjectTreeOptions(HashSet<string> generatedPaths)
        {
            _generatedPaths = generatedPaths;
        }

        private readonly HashSet<string> _generatedPaths;
    }
}
