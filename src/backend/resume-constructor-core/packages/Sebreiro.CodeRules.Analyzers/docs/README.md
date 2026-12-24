# Sebreiro.CodeRules.Analyzers

## Responsibility

A reusable Roslyn analyzer package with the code rules that no built-in analyzer enforces exactly as written. It
targets `netstandard2.0`, as a Roslyn analyzer must. Every other project of the solution gets it as an analyzer
only, through one item in `Directory.Build.targets`, and every rule fails the build at `Error`. It holds no product
code and knows nothing about the product.

## Allowed dependencies

None.

It does not analyze its own build: the analyzer-only edge in `Directory.Build.targets` skips this project, because
a project cannot load the analyzer it is still compiling. Its source follows the same rules by review.

## Rules

| ID | Analyzer | Rule |
|----|----------|------|
| `SCR0001` | `NamedArgumentAnalyzer` | Every argument is named |
| `SCR0002` | `BodyCommentAnalyzer` | No comments inside member bodies |
| `SCR0003` | `PrimaryConstructorAnalyzer` | No primary constructors and no positional records |
| `SCR0004` | `RegionDirectiveAnalyzer` | No `#region` directives |
| `SCR0005` | `NullForgivingAnalyzer` | No null-forgiving operator |
| `SCR0006` | `BodyLengthAnalyzer` | A member body has at most 60 lines |
| `SCR0007` | `LineLengthAnalyzer` | A line has at most 120 characters |
| `SCR0008` | `MemberOrderAnalyzer` | Members are ordered by access, then by kind; nested types come last |
| `SCR0009` | `ContinuationIndentAnalyzer` | Continuation lines are indented by 8 spaces |
| `SCR0010` | `UsingOrderAnalyzer` | Usings are in order, `System` first |
| `SCR0011` | `ThisQualificationAnalyzer` | No `this.` qualification |
| `SCR0012` | `LocalNewDeclarationAnalyzer` | A local created with `new` uses `var` |
| `SCR0013` | `SizeLimitAnalyzer` | A file, a type, its method count and its field count stay within the limits |
| `SCR0014` | `PartialTypeAnalyzer` | A type is partial only when a source generator completes it |
| `SCR0015` | `NestedTypeAnalyzer` | A nested type is private |

`SCR0013` to `SCR0015` run only where `.editorconfig` sets `sebreiro_structure_rules = true`. `SCR0013` reads its
limits from `sebreiro_max_file_lines`, `sebreiro_max_type_lines`, `sebreiro_max_type_methods` and
`sebreiro_max_type_fields`.

Rules for the code of this project:

- It is product-agnostic: no reference and no name of a product, and it packs with `dotnet pack`.
- Every analyzer skips generated code.
- `SCR0014` and `SCR0015` also allow what the Godot engine requires of a type that derives from
  `Godot.GodotObject`. Those branches do nothing in a solution without Godot; they stay so that one package serves
  every repository that uses these rules.
- Its tests cover at least 90% of its lines and 80% of its branches, and CI fails below either value.
- Every rule in [code style](../../../../docs/code-style.md) applies to its source.

## Where the rules come from

`SCR0001` to `SCR0012` are the analyzers of the LangProj repository, unchanged. `SCR0013` to `SCR0015` are the
structure rules of the KingdomZombies repository. `SCR0014` is changed here: KingdomZombies allows a partial type
only for Godot classes, and this package also allows one when another part of the type is generated code, so that
`[LoggerMessage]` and `[GeneratedRegex]` work.
[0001 Inherited conventions](../../../../../../docs/architecture/decisions/0001-inherited-conventions.md) records
the mapping.

## Release tracking

`AnalyzerReleases.Unshipped.md` lists every rule ID with its category, severity and analyzer, and
`AnalyzerReleases.Shipped.md` lists the released ones. Both are additional files of the build, so the
release-tracking analyzer (`RS2008`) fails the build when a descriptor and the files disagree. A new ID goes into
`AnalyzerReleases.Unshipped.md` in the same change as its descriptor.

## Roslyn pin

`Microsoft.CodeAnalysis.CSharp` is pinned to `5.0.0` in `Directory.Packages.props`. An analyzer compiled against a
newer Roslyn than the SDK's compiler does not load, and the build then runs without the SCR rules. Raise the pin
only after the SDK in `global.json`.

## How to add a rule

1. State the rule in [code style](../../../../docs/code-style.md) with its ID.
2. Add an analyzer class here with the next free `SCRnnnn` ID, category `Sebreiro.CodeRules` and severity `Error`,
   and add the ID to `AnalyzerReleases.Unshipped.md`.
3. Add its in-memory tests to `Sebreiro.CodeRules.Analyzers.Tests`, one test class per analyzer.
4. Build the whole solution: existing code that breaks the new rule is fixed in the same change.
