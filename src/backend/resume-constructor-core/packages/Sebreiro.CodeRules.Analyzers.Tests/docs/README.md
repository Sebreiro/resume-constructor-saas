# Sebreiro.CodeRules.Analyzers.Tests

## Responsibility

The tests of `Sebreiro.CodeRules.Analyzers`, an xUnit v3 test executable. Each analyzer has one test class that
runs it in memory on small C# sources and checks the exact diagnostics it reports, or that it reports none. The CI
fast job measures the analyzer's coverage from this run.

`Verification/` holds the shared helpers. `AnalyzerVerifier` runs `SCR0001` to `SCR0012` through the Roslyn
analyzer testing library. `StructureVerifier` and `CompilationVerifier` run `SCR0013` to `SCR0015` on a compilation
of several files with `.editorconfig` options, which those rules need.

## Allowed dependencies

- `Sebreiro.CodeRules.Analyzers`

This is a normal project reference, so the tests can create the analyzers. The project also gets the analyzer-only
edge from `Directory.Build.targets`, like every other project.

## Rules

- Tests follow every production rule, use Shouldly and are named `Method_State_Expected`. A test whose name would
  have two parts takes the prefix `Analyze_`, for example `Analyze_GeneratedCode_IsSkipped`.
- Each rule has tests that a bad sample is reported and that the agreed exemptions and a good sample pass.
- The tests cover at least 90% of the analyzer's lines and 80% of its branches.
- It is product-agnostic like every project under `packages/`.
- Every rule in [code style](../../../../docs/code-style.md) and [testing](../../../../docs/testing.md) applies.

## How to run

From the repository root:

`dotnet test --project src/backend/resume-constructor-core/packages/Sebreiro.CodeRules.Analyzers.Tests/Sebreiro.CodeRules.Analyzers.Tests.csproj -c Release`
