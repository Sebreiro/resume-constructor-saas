---
phase: 01-local-run-and-interface-languages
plan: 04
subsystem: architecture-rules
tags: [dotnet, architecture-tests, ef-core, migrations, generated-code, docs, decision-record]

# Dependency graph
requires:
  - phase: 01-local-run-and-interface-languages
    provides: "Plan 01: the projects Application.Abstractions, Application, DAL.Abstractions and DAL, the scaffolded Baseline migration and the .editorconfig section that marks DAL/Migrations as generated code"
provides:
  - "SourceFileTests that allow generated code only in ResumeConstructor.Core.DAL/Migrations/, as the three kinds of file EF Core scaffolds"
  - "PackageReferenceTests: EF Core packages only in DAL, the SQLite namespace only in DatabaseProvider and the test host factory"
  - "Decision record 0004 Scaffolded migrations are generated code"
  - "docs/README.md of Application.Abstractions, Application, DAL.Abstractions and DAL"
  - "Allowed dependencies lists of API, CompositionRoot and IntegrationTests with the real project names"
  - "The backend index and the code architecture doc name the layers that exist"
affects: [01-06, 01-07, 01-09, 01-15, persistence, architecture-tests, backend-docs]

# Actuals: chars/4 over the realized diff
actuals:
  tokens: 11734
  tasks: 3
  commits: 5
plan_head_before: 4c0b67f1fa0a534239107c6da0c0c442920e7bbc
plan_head_after: fce0799e83136b1aea8696e5158481bb385ba257

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "One constant of SourceFileTests names the migrations folder; the tests of generated names, headers and pragmas skip only the files directly in it"
    - "A guard test states the whole allowed state as one expected list, so a second setting or a second project shows as an extra item"
    - "A test that searches source text for a namespace holds it as a regular expression, so the test file does not match itself"
    - "A reason for a project reference is written on its list item of Allowed dependencies, with no other dotted name on that line"

key-files:
  created:
    - src/backend/docs/decisions/0004-scaffolded-migrations-are-generated-code.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Projects/PackageReferenceTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Sources/SourceFileTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.API.Abstractions/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md
    - src/backend/docs/code-style.md
    - src/backend/docs/code-architecture.md
    - src/backend/AGENTS.md

key-decisions:
  - "Only the files directly in ResumeConstructor.Core.DAL/Migrations/ are exempt from the tests of generated names, headers and pragmas; a file in a folder below it is checked like any hand-written file and also fails the folder test"
  - "The .editorconfig test compares every line that names generated_code, without regard to case, with one expected line: the setting of the migrations section in the solution's file"
  - "The three changed tests of SourceFileTests were renamed, so each name states the rule as it now is"
  - "The EF Core test also reads Directory.*.props and Directory.*.targets, because the shared build files add package references to every project"
  - "The SQLite test fails on any line outside a comment that names Microsoft.Data.Sqlite, a qualified name included, not only on a using directive"
  - "The code architecture doc states the public migration classes as the one exception to 'an implementation project has one public type'"

patterns-established:
  - "Generated code: one folder, one .editorconfig section, one record, and a test that fails on anything else in the folder"
  - "Project document of a layer: Responsibility, Allowed dependencies as one list item per project, a sentence for what the layer never references, Rules that say what the layer may not do"

requirements-completed: [I18N-01]

coverage:
  - id: D1
    description: "Generated code is allowed only in ResumeConstructor.Core.DAL/Migrations/ as the three kinds of file EF Core scaffolds; a generated name, a generated header, a pragma or a second generated_code setting anywhere else still fails, and so does any other file below the folder"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "cd src/backend/resume-constructor-core && dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class \"*SourceFileTests\" \"*TestNameTests\" (7 tests)"
        status: pass
      - kind: other
        ref: "known-bad probe with four scratch files: SourceFileTests failed in 4 tests and named each scratch file; the files were deleted afterwards"
        status: pass
    human_judgment: false
  - id: D2
    description: "Only ResumeConstructor.Core.DAL references an EF Core package, and only DatabaseProvider and the test host factory name the SQLite namespace; an architecture test fails on either"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "cd src/backend/resume-constructor-core && dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --filter-class \"*PackageReferenceTests\" (2 tests)"
        status: pass
      - kind: other
        ref: "known-bad probes: a scratch PackageReference in the API project file, a scratch GlobalPackageReference in Directory.Packages.props and a scratch using directive each made the matching test fail; all three were removed"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every project of the solution has docs/README.md with Responsibility, Allowed dependencies and Rules, and every project reference is named in the list of its own document"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "ResumeConstructor.Core.ArchitectureTests/Projects/ProjectDocumentationTests.cs#Projects_InTheSolution_HaveDocsWithTheRequiredSections and #ProjectReferences_InTheSolution_AreAllowedByTheProjectDocs, in the run of the Projects and Documentation namespaces (15 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Decision record 0004 states the changed generated-code rule, its limits and the public migration class; the DAL document and the code style doc say the same, and the record is linked from the backend index"
    requirement: "I18N-01"
    verification:
      - kind: other
        ref: "ResumeConstructor.Core.ArchitectureTests/Documentation: DecisionRecordTests, MarkdownLinkTests and AgentIndexTests pass"
        status: pass
    human_judgment: true
    rationale: "The tests prove the form of the record and its links. That the record, the code style doc and the DAL document say the same thing in words was read once and is not asserted by a test."
  - id: D5
    description: "The backend index and the code architecture doc name the four new projects, and no document says any more that the Application layer is still to be created"
    verification:
      - kind: other
        ref: "grep over the repository docs for 'once it exists' and 'Neither project exists': the only match left is the list of the ArchitectureTests document, which this plan does not own"
        status: pass
    human_judgment: true
    rationale: "Wording of documents; no test reads it."

# Metrics
duration: 21min
completed: 2026-12-30
status: complete
---

# Phase 1 Plan 04: Backend rules and documents for the new layers Summary

**The generated-code rule is narrower by exactly the folder `ResumeConstructor.Core.DAL/Migrations/`, with its
test, its doc and record 0004; a new architecture test keeps EF Core packages and the SQLite namespace inside DAL;
and every project of the solution has its document, so the 33 architecture tests pass again**

## Performance

- **Duration:** 21 min
- **Started:** 2026-12-30T15:17:03Z
- **Completed:** 2026-12-30T15:38:00Z
- **Tasks:** 3
- **Files modified:** 15 (6 created, 9 changed)

## Accomplishments

- `SourceFileTests` skips exactly the files directly in `ResumeConstructor.Core.DAL/Migrations/` in its tests of
  generated names, generated headers and pragmas. The `.editorconfig` test accepts the one `generated_code`
  setting that plan 01 wrote and nothing else. A new test, `MigrationsFolder_InTheDalProject_HoldsOnlyScaffoldedFiles`,
  fails on any file below the folder that is not a migration, its designer file or the one model snapshot.
- Decision record 0004 states the change, its limits and the public migration class. The code style doc
  ("Generated code", "Exemptions"), the DAL document and the code architecture doc say the same.
- `PackageReferenceTests` proves that only DAL references an EF Core package and that only `DatabaseProvider` and
  `ResumeApiFactory` name `Microsoft.Data.Sqlite`.
- The four new projects have `docs/README.md`. The documents of API, API.Abstractions, CompositionRoot and
  IntegrationTests name the real projects, the service status route and its contract types.
- The backend index lists the four projects and links record 0004; the code architecture doc names the layers
  that exist and the EF Core rule.
- `ProjectDocumentationTests` and `SourceFileTests`, which plan 01 left failing on purpose, pass. No check was
  weakened beyond the one folder that record 0004 names.

## Task Commits

1. **Task 1: Allow generated code only in the migrations folder, with record 0004** - `e6c4f27` (feat)
2. **Task 2: The documents of the four new projects, and the test that keeps EF Core inside DAL** -
   `467b723` (test), `7df62e0` (docs), `fce0799` (test, a refinement found in the last review)
3. **Task 3: The documents of the existing projects, the layer text and the backend index follow** -
   `d21126b` (docs)

## Files Created/Modified

Paths are under `src/backend/`.

- `resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Sources/SourceFileTests.cs` - the constant
  `MigrationsFolder`, the helpers `HandWrittenFiles`, `IsInMigrationsFolder`, `MigrationsFolderFileNames` and
  `GeneratedCodeMentions`, three changed tests and one new test
- `resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Projects/PackageReferenceTests.cs` - the two
  new tests
- `resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/docs/README.md` - the `Projects/` and
  `Sources/` rows
- `docs/decisions/0004-scaffolded-migrations-are-generated-code.md` - the record
- `docs/code-style.md` - "Generated code" rewritten, the pragma sentence of "Exemptions"
- `docs/code-architecture.md` - the projects that exist, the EF Core rule, the exception for migration classes
- `AGENTS.md` - four rows of the Projects table, the layers still to come, one dependency rule, the link to 0004
- `resume-constructor-core/ResumeConstructor.Core.{Application.Abstractions,Application,DAL.Abstractions,DAL}/docs/README.md` -
  new
- `resume-constructor-core/ResumeConstructor.Core.{API,API.Abstractions,CompositionRoot,IntegrationTests}/docs/README.md` -
  the real project names, the service status endpoint, the folder rule of the tests

## Decisions Made

- **Only the files directly in the folder are exempt.** The `.editorconfig` glob `Migrations/*.cs` does not reach
  a folder below it, so the tests do not either: a file in `Migrations/Sub/` is checked for generated signs and
  also fails the folder test.
- **The `.editorconfig` test is one expected list.** Every line of every `.editorconfig` that names
  `generated_code` is collected with its file and its section, and the list must equal the one line of the
  migrations section. The name is compared without regard to case, because the compiler reads the key that way.
- **Test names follow the rule.** `SourceFiles_OutsideTheMigrationsFolder_AreNotMarkedAsGenerated`,
  `SourceFiles_OutsideTheMigrationsFolder_DoNotDisableWarningsWithPragma` and
  `EditorConfigFiles_InTheRepository_MarkOnlyTheMigrationsFolderAsGenerated` replace the three old names. No
  document named the old ones.
- **The EF Core test reads the shared build files too.** `Directory.Build.props` and `Directory.Packages.props`
  already add package references to every project, so a reference there would reach every layer.
- **The SQLite test reads every line outside a comment.** It fails on a using directive, an alias, a static
  using and a qualified name. The allowed files are named by their path in the solution, not by file name.
- **The banned APIs still apply in the migrations folder.** Record 0004 says so; it was checked once with a
  scratch `Console` call in the baseline migration, which gave `RS0030`, and the file was restored.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] The `.editorconfig` test compares `generated_code` without regard to case**
- **Found during:** Task 1
- **Issue:** The old test searched for the lower-case text only. The compiler reads the key in any casing, so
  `Generated_Code = true` in another section would have marked code as generated and passed the test.
- **Fix:** The search ignores case; the expected line is still the exact text of the one allowed setting.
- **Files modified:** `SourceFileTests.cs`
- **Verification:** the probe with a scratch `.editorconfig` that held `Generated_Code = true` failed the test.
- **Committed in:** `e6c4f27`

**2. [Rule 2 - Missing critical] The EF Core test also reads the shared build files**
- **Found during:** Task 2
- **Issue:** The plan names project files only. `Directory.Build.props` and `Directory.Packages.props` add
  package references to every project, so an EF Core reference there would pass a test of project files.
- **Fix:** The test reads `Directory.*.props` and `Directory.*.targets` of the solution folder as well, for
  `PackageReference` and `GlobalPackageReference`.
- **Files modified:** `PackageReferenceTests.cs`
- **Verification:** a scratch `GlobalPackageReference` in `Directory.Packages.props` failed the test.
- **Committed in:** `467b723`, narrowed to the two file kinds in `fce0799`

**3. [Rule 1 - Bug] The first form of that pattern would have read any file named `Directory.*` as XML**
- **Found during:** the review after Task 3
- **Issue:** `Directory.*` also matches a file such as `Directory.Build.rsp`, which is not XML; the test would
  have ended with a parse error instead of a result.
- **Fix:** two patterns, `Directory.*.props` and `Directory.*.targets`.
- **Files modified:** `PackageReferenceTests.cs`
- **Verification:** the class and the probe on `Directory.Packages.props` were run again.
- **Committed in:** `fce0799`

### Other differences

- **The SQLite test is wider than "a using directive".** It fails on any line outside a comment that names the
  namespace. Every using directive is still caught.
- **Three tests were renamed** (see Decisions Made).
- **Documents beyond the task lists, all in files the plan names:** the code architecture doc states the
  migration classes as the exception to "one public type" in the type rules and in the review checklist; the
  backend index has one more dependency rule (only DAL references EF Core); the API document has a short section
  on the service status endpoint, and the contract document a table of the two routes with their types.
- **Checks beyond the verify commands:** the whole `ArchitectureTests` project was run twice (33 tests, about one
  second), because the plan's success criterion is that its tests pass again; and the DAL project was built once
  for the banned-API probe. No other test project was run.

---

**Total deviations:** 3 auto-fixed (2 missing critical, 1 bug)
**Impact on plan:** each one makes a test stricter or more robust. No rule, test or check was weakened, and no
project file, lock file or `.editorconfig` was changed.

## TDD

Tasks 1 and 2 are marked for test-first work. Both are about tests of rules, so "red" has two forms here.

- **Task 1, red on the committed tree.** Before any change the class was run: `SourceFileTests` failed in three
  tests, on the two scaffolded files with a header and a pragma and on the `.editorconfig` section of plan 01.
  The record for the target `SourceFiles_InTheSolution_AreNotMarkedAsGenerated` returned `RED_EVIDENCE_OK`. The
  failing tests were already committed by the foundation, so the task has no separate test commit: its one
  commit is the change that makes them pass.
- **Task 1, the new test.** `MigrationsFolder_InTheDalProject_HoldsOnlyScaffoldedFiles` passes on the committed
  tree, because the folder already holds only scaffolded files. It was seen failing on scratch files (`Notes.cs`
  and `Sub/20261230150136_Hidden.Designer.cs`), and that record returned `RED_EVIDENCE_OK` too. The same run
  failed the three changed tests on a scratch header, a scratch pragma and a second `generated_code` setting.
- **Task 2.** Both tests of `PackageReferenceTests` pass on the committed tree: they guard a state that plan 01
  built. They were written first and seen failing on a scratch `PackageReference` in the API project file and a
  scratch using directive; the record for `PackageReferences_InProductProjects_NameEfCoreOnlyInDal` returned
  `RED_EVIDENCE_OK`.

Semantic assessment of each record: the target test ran and failed on its own assertion, naming exactly the
files of the violation; there was no load, build or fixture fault. The records were kept in the ignored folder
`.gsd/tdd-evidence/01-04/`. Every scratch file and scratch line was removed, and `git status` was clean after
each probe.

## Verification

| Check | Result |
|-------|--------|
| `SourceFileTests` and `TestNameTests` before the change (red) | 3 of 6 failed, on the scaffolded files and the `.editorconfig` section |
| Task 1 verify: `--filter-class "*SourceFileTests" "*TestNameTests"` | passed, 7 of 7 |
| Probe: scratch header and pragma outside the folder, `Notes.cs` and a file in a subfolder inside it, a second `.editorconfig` | 4 tests failed and named each scratch file |
| Task 2 verify: `--filter-class "*PackageReferenceTests"` | passed, 2 of 2 |
| Probe: scratch `PackageReference` in the API project file, scratch using directive, scratch `GlobalPackageReference` | each made its test fail |
| Task 3 verify: `--filter-namespace ...Projects ...Documentation` | passed, 15 of 15 |
| The whole `ArchitectureTests` project | passed, 33 of 33 |
| `grep -c` counts of the acceptance criteria (test name, links to 0004, `PackageReferenceTests` in the docs, DAL references) | all 1 or more |
| `.editorconfig` | unchanged, one `generated_code` setting |
| Project files, lock files, `Directory.*` files | unchanged |
| Record 0004 | one `Status:` line; Context, Decision and Consequences |
| The four new documents | each has Responsibility, Allowed dependencies and Rules; none names a planning file |

The whole backend suite was not run; the caller runs it once at the end of the phase.

## Threat Model

- T-01-32: `MigrationsFolder_InTheDalProject_HoldsOnlyScaffoldedFiles` fails on any file below the folder that
  EF Core does not scaffold; the other tests of `SourceFileTests` still fail on generated signs everywhere else;
  record 0004 states the limits. Proved with scratch files.
- T-01-33: `PackageReferenceTests` fails on an EF Core package reference in any other product project or in a
  shared build file, and on the SQLite namespace outside `DatabaseProvider.cs` and the test factory. Proved with
  scratch changes.
- T-01-SC: no package was installed, and no project file and no lock file was changed.

No surface outside the threat model was added.

## Issues Encountered

- The test runner takes `--report-xunit-junit` for a JUnit report, not `--report-junit`; the first run for the
  red record ended with exit code 5 (unknown option) and ran no test. It was run again with the right option.
- The first build of each changed test class failed on a style rule (`SCR0007`, a line of 121 characters, and
  `SCR0009`, the indent of a wrapped argument). Both were fixed in the code.

## Notes for the next plans

- The list items of Allowed dependencies in the documents of API, CompositionRoot and IntegrationTests now hold
  real names only. A plan that adds a project reference adds its list item in the same change, or
  `ProjectDocumentationTests` fails.
- A new test folder of the integration tests needs no change of their document: the rule states the principle.
- A plan that adds a file to `ResumeConstructor.Core.DAL/Migrations/` other than a scaffolded one fails
  `SourceFileTests`. A second migration needs no change of a rule.
- A source file that names `Microsoft.Data.Sqlite` outside `DatabaseProvider.cs` and `ResumeApiFactory.cs` fails
  `PackageReferenceTests`; the two paths are a list in that class.
- The ArchitectureTests document still says "any other product project whose types a test inspects, once that
  test exists" in its Allowed dependencies. This plan does not own that sentence, and the tests pass with it.
- Backend record 0003 does not exist yet, so the decision records list of the backend index goes from 0002 to
  0004 until the plan that writes 0003 adds its line.

## For the owner

Nothing new needs the owner. Two points of this plan rest on entries that `.planning/QUESTIONS.md` already lists:

- Entry 3: the migration files are the one exemption from "no source file looks generated". Record 0004 also
  keeps the scaffolded migration class `public`, as EF Core writes it, as the one public type of DAL besides the
  registration class.
- Entry 12: the documents of `Application` and `DAL` say that they use the ASP.NET Core framework reference and
  add no package for the service collection, hosted service and health check types.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- The backend rules and documents match the code of plan 01, so plans 06 and 07 start from passing architecture
  tests and add to documents that already name the four projects.
- No blocker.

## Self-Check: PASSED

- The six created files named above exist on disk.
- The commits `e6c4f27`, `467b723`, `7df62e0`, `d21126b` and `fce0799` are ancestors of HEAD, and the evaluation
  scope of plan 01-04 resolves to exactly these five.
- The key links are present: `generated_code` in `SourceFileTests`, the link to record 0004 in the backend index,
  and `ResumeConstructor.Core.DAL.Abstractions` in the document of the integration tests.
- The acceptance criteria of the three tasks and the three verify commands were run again after the last commit
  through the run of the whole `ArchitectureTests` project (33 passed).

---
*Phase: 01-local-run-and-interface-languages*
*Completed: 2026-12-30*
