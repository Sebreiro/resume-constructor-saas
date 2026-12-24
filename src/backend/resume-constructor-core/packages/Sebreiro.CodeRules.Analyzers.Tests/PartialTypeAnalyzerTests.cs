using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Sebreiro.CodeRules.Analyzers.Tests.Verification;
using Xunit;

namespace Sebreiro.CodeRules.Analyzers.Tests;

/// <summary>
/// In-memory proofs of SCR0014: <c>partial</c> is allowed on a type with a part in generated code, on a type that
/// derives from <c>Godot.GodotObject</c> and on a type that contains, at any depth, a nested type that does; every
/// other <c>partial</c> keyword is reported. The rule runs only where <c>sebreiro_structure_rules</c> is true and
/// skips generated code.
/// </summary>
public sealed class PartialTypeAnalyzerTests
{
    /// <summary>
    /// Every kind of type with no generated part and no Godot ancestor is reported on its <c>partial</c> keyword.
    /// </summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_PartialTypesWithoutGenerator_Report()
    {
        return VerifyAsync(source: PlainKinds);
    }

    /// <summary>The same types are reported when the Godot stub is part of the compilation.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_PartialTypesWithGodotStubPresent_StillReport()
    {
        return VerifyAsync(source: PlainKinds, otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>The message names the type and says what is missing.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_Message_NamesTheType()
    {
        return VerifyAsync(
                source: "{|SCR0014:partial|} class Lone\n{\n}\n",
                message: "Type 'Lone' is partial but no source generator completes it");
    }

    /// <summary>
    /// A type with a part in a generated file may be partial, as a logging class completed by the logging source
    /// generator is; so may its container, whose other part the generator writes too.
    /// </summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_TypesWithGeneratedPart_AreAllowed()
    {
        return VerifyAsync(
                source: """
                        internal static partial class HostLog
                        {
                        }

                        public partial class Holder
                        {
                            private partial class Inner
                            {
                            }
                        }

                        public {|SCR0014:partial|} class Lone
                        {
                        }
                        """,
                otherFiles:
                [
                    new CompilationVerifier.SubjectFile(
                            path: "Generated.g.cs",
                            text: """
                                    internal static partial class HostLog
                                    {
                                    }

                                    public partial class Holder
                                    {
                                        private partial class Inner
                                        {
                                        }
                                    }
                                    """,
                            generated: true),
                ]);
    }

    /// <summary>
    /// A file name that ends in <c>.g.cs</c> marks a part as generated without any analyzer option, as the output
    /// of a source generator is named.
    /// </summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_PartInGeneratedFileName_IsAllowed()
    {
        return VerifyAsync(
                source: "internal static partial class HostLog\n{\n}\n",
                otherFiles:
                [
                    new CompilationVerifier.SubjectFile(
                            path: "LoggerMessage.g.cs",
                            text: "internal static partial class HostLog\n{\n}\n"),
                ]);
    }

    /// <summary>A type deriving from the Godot object type, directly or indirectly, may be partial.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_GodotDerivedTypes_AreAllowed()
    {
        return VerifyAsync(
                source: """
                        using Godot;

                        public partial class Direct : Node
                        {
                        }

                        public partial class Indirect : Direct
                        {
                        }

                        public partial class Root : GodotObject
                        {
                        }
                        """,
                otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>
    /// A container of a Godot type may be partial at depth one and at depth three; a sibling with no Godot type
    /// below it stays reported.
    /// </summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_ContainersOfGodotTypes_AreAllowed()
    {
        return VerifyAsync(
                source: """
                        using Godot;

                        public partial class Holder
                        {
                            private partial class View : Node
                            {
                            }
                        }

                        public partial class Outer
                        {
                            public partial class Mid
                            {
                                public partial class Deep
                                {
                                    private class Leaf : Node
                                    {
                                    }
                                }
                            }
                        }

                        internal {|SCR0014:partial|} class Plain
                        {
                        }

                        public {|SCR0014:partial|} class Sibling
                        {
                            public {|SCR0014:partial|} class Inner
                            {
                            }
                        }
                        """,
                otherFiles: [StructureRuleFixtures.GodotStub]);
    }

    /// <summary>A type without the <c>partial</c> modifier is never reported.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_NonPartialTypes_AreSilent()
    {
        return VerifyAsync(source: """
                public class A
                {
                    public class B
                    {
                    }
                }

                public struct S
                {
                }

                public interface I
                {
                }

                public record R
                {
                }

                public record struct RS
                {
                }
                """);
    }

    /// <summary>Two non-Godot parts in two files are reported once each, on their own keyword.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public Task Analyze_TwoPartsInTwoFiles_ReportEachKeyword()
    {
        return VerifyAsync(
                source: "public {|SCR0014:partial|} class Split\n{\n}\n",
                otherFiles:
                [
                    new CompilationVerifier.SubjectFile(
                            path: "SubjectPart2.cs",
                            text: "public {|SCR0014:partial|} class Split\n{\n    public void M()\n    {\n    }\n}\n"),
                ]);
    }

    /// <summary>Without the gate key, with the key false and in generated code nothing is reported.</summary>
    /// <returns>A task that completes when the verification has run.</returns>
    [Fact]
    public async Task Analyze_GateOffOrGenerated_ReportsNothing()
    {
        const string Source = "public partial class Lone\n{\n}\n";
        await StructureVerifier.VerifyAsync<PartialTypeAnalyzer>(
                source: Source);
        await StructureVerifier.VerifyAsync<PartialTypeAnalyzer>(
                source: Source,
                options: new Dictionary<string, string>(comparer: StringComparer.Ordinal)
                {
                    ["sebreiro_structure_rules"] = "false",
                });
        await StructureVerifier.VerifyAsync<PartialTypeAnalyzer>(
                source: Source,
                options: StructureRuleFixtures.Enabled,
                generated: true);
    }

    private const string PlainKinds = """
            public {|SCR0014:partial|} class A
            {
            }

            public {|SCR0014:partial|} struct B
            {
            }

            public {|SCR0014:partial|} interface C
            {
            }

            public {|SCR0014:partial|} record D
            {
            }

            public {|SCR0014:partial|} record struct E
            {
            }
            """;

    private static Task VerifyAsync(
            string source,
            IReadOnlyList<CompilationVerifier.SubjectFile>? otherFiles = null,
            string? message = null)
    {
        return StructureVerifier.VerifyAsync<PartialTypeAnalyzer>(
                source: source,
                options: StructureRuleFixtures.Enabled,
                otherFiles: otherFiles,
                message: message);
    }
}
