---
phase: 05-library-sections
plan: 06
subsystem: domain
tags: [dotnet, domain, library, validation, dates, formatted-text]

requires:
  - phase: 05-library-sections
    provides: ValueReader with the shared rules of dates, links and texts (plan 01)
  - phase: 05-library-sections
    provides: RootValues, ChildValues, the general add and edit, the pinned kinds (plan 04)
provides:
  - Summary, Education, SpokenLanguage, Project, Certification, SkillGroup, Skill, CustomSection and CustomItem
  - The checked values of each, with one public method Check
  - LanguageLevel of the domain, 1 to 7, with no number for a missing level
affects: [05-08, 05-09, 05-11, 05-13, 05-14, 05-22, library]

actuals:
  tokens: 35000
  tasks: 3
  commits: 3
plan_head_before: 705d63a502294a9bb086e435cff81ea4262f9bc8
plan_head_after: 95d37d773c73cfa5f7f91ac87f496cac38d87299

tech-stack:
  added: []
  patterns:
    - A new kind is two small files, and no rule of a date, a link or a text stands in them

key-files:
  created:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/LanguageLevel.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/Summary.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/SummaryValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/Education.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/EducationValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/SpokenLanguage.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/SpokenLanguageValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/Project.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/ProjectValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/Certification.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/CertificationValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/SkillGroup.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/SkillGroupValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/Skill.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/SkillValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/CustomSection.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/CustomSectionValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/CustomItem.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/Library/CustomItemValues.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Domain/FlatItemRuleTests.cs
    - src/backend/resume-constructor-core/ResumeConstructor.Core.IntegrationTests/Domain/GroupedItemRuleTests.cs
  modified:
    - src/backend/resume-constructor-core/ResumeConstructor.Core.Domain/docs/README.md

key-decisions:
  - "The level is checked as a value that may be missing; a missing one and a number of no level are both Invalid on Level"
  - "The tests of the flat kinds run on a form, the fields of a kind in their order, so one rule is one test for all kinds"

patterns-established:
  - "A kind with a text takes runs as the last argument of Check, except a summary, whose text comes first"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "Each of the nine kinds holds its fields, refuses what the decisions refuse, and accepts each value at its bound"
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/FlatItemRuleTests.cs and GroupedItemRuleTests.cs, the tests named Check…"
        status: pass
    human_judgment: false
  - id: D2
    description: "A spoken language has one of seven levels with the numbers 1 to 7; a missing level, 0, 8 and -1 are Invalid on the level"
    requirement: LIB-08
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/FlatItemRuleTests.cs#LanguageLevel_StoredNumber_NamesTheSame, LanguageLevel_All_AreTheSevenPinnedOnes, CheckSpokenLanguage_NoKnownLevel_IsInvalid"
        status: pass
    human_judgment: false
  - id: D3
    description: "Dates may be missing in any combination and are stored as given; an end or an expiry before its start is refused on itself"
    requirement: LIB-07
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/FlatItemRuleTests.cs#CheckDates_InOrderOrMissing_AreStoredAsGiven, CheckDates_SecondBeforeTheFirst_IsInvalidOnTheSecond; GroupedItemRuleTests.cs#CheckCustomItem_DatesInOrderOrMissing_AreStoredAsGiven, CheckCustomItem_EndBeforeItsStart_IsInvalidOnTheEnd"
        status: pass
    human_judgment: false
  - id: D4
    description: "A skill and a custom item stand under their own parent only; a parent may be empty and takes its own children with it when it is deleted"
    requirement: LIB-06
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/GroupedItemRuleTests.cs#AddChild_UnderAnythingElse_AnswersNotFound, DeleteChild_TheLastOne_LeavesTheEmptyParent, DeleteParent_WithChildren_MarksOnlyItsOwn, AddChild_ParentWith200_AnswersListFull"
        status: pass
    human_judgment: false
  - id: D5
    description: "Every field of every kind, changed alone, raises the version once, and the same values change nothing"
    requirement: LIB-11
    verification:
      - kind: unit
        ref: "IntegrationTests/Domain/FlatItemRuleTests.cs#EditItem_OneField_RaisesTheVersionOnce, EditItem_TheSameValues_ChangesNothing; GroupedItemRuleTests.cs#EditName_ParentAndChild_RaisesOnlyItsOwnVersion, EditCustomItem_OneField_RaisesTheVersionOnce"
        status: pass
    human_judgment: false

duration: 13min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 06: The nine new kinds in the domain Summary

**Nine kinds of library items with their checked values, the seven pinned language levels, and 191 tests of their
rules, without a changed line in `UserLibrary`**

## Performance

- **Duration:** about 13 min
- **Started:** 2027-01-02T00:47Z
- **Completed:** 2027-01-02T01:00Z
- **Tasks:** 3
- **Files changed:** 22

## Accomplishments

- Seven kinds stand directly in the library. A skill takes its `SkillGroup` and a custom item its `CustomSection`, and
  each copies the account from that parent.
- No class of values has a rule of its own for a date, a link or a text: they all call `ValueReader`. The one new rule
  is the level.
- An optional field that is blank is stored as none, a start alone is stored as it was given, and no flag is stored.
- The document of the Domain project has the fields of each kind, the parents, the levels and what a missing end means.

The requirements LIB-05 to LIB-11 have their domain rules only, so `REQUIREMENTS.md` was not changed.

## Task Commits

1. **Task 1: a spoken language with its level** - `d826037` (feat)
2. **Task 2: summaries, education, projects, certifications** - `102bcce` (feat)
3. **Task 3: skill groups with skills, own sections with items** - `95d37d7` (feat)

Each test stands in the commit of its code, because the test project compiles as one. RED evidence, read in the output
of each run; the evidence classifier was not run. Before each check was written, its class existed with a `Check`
without rules, so the tests failed on their assertions and not in the compiler:

- Task 1: 12 of 21 tests failed. Passed from the start: the numbers of the levels, and the add, move and deletion.
- Task 2: 98 of 136 failed. The others were those of task 1 and of moves and deletions, which `UserLibrary` has already.
- Task 3: 42 of 55 failed. The others prove what `UserLibrary` does for a parent and its children.

The items themselves, with their `Edit`, were written before the run. So each comparison in `Edit` was made always
equal once, for all nine kinds: the tests of exactly that field failed each time, and no other one. The files were put
back after it.

## Checks

| Check | Result |
|-------|--------|
| Release build of the solution after each task | Pass, 0 warnings, 0 errors |
| Task 1: `FlatItemRuleTests`, `UserLibraryTests` | 82 passed |
| Task 2: `FlatItemRuleTests` | 136 passed |
| Task 3: `GroupedItemRuleTests`, `FlatItemRuleTests`, `UserLibraryTests` | 252 passed |
| ArchitectureTests, whole project, after the last edit | 36 passed |
| `UserLibrary.cs` against the base of the plan | No difference |
| `IsBefore` or `IsWebAddress` in the new classes of values | No match |

## Decisions Made

- **The level.** `SpokenLanguageValues.Check` takes `LanguageLevel?`. Nothing, and a number of no member, is `Invalid`
  on `Level`.
- **The form in the tests.** `FlatItemRuleTests` gives each kind as its fields with texts, reads an item back into the
  same form, and compares the two. A value that lands in a wrong field fails there.

## Deviations from Plan

None - plan executed exactly as written. No file outside the plan's list was changed.

## Issues Encountered

None.

## Known Stubs

None.

## For the owner

Nothing.

## Next Phase Readiness

- The arguments of each `Check` have the names and the order of the fields: `SummaryValues.Check(runs, label)`,
  `EducationValues.Check(qualification, institution, location, start, end, runs)`,
  `SpokenLanguageValues.Check(name, level)`, `ProjectValues.Check(name, link, start, end, runs)`,
  `CertificationValues.Check(name, issuer, issued, expires, link)`, `SkillGroupValues.Check(name)`,
  `SkillValues.Check(name)`, `CustomSectionValues.Check(title)` and
  `CustomItemValues.Check(title, subtitle, start, end, runs)`.
- Plan 08: nothing proves yet that EF Core can fill these classes. `Level` is an enum that is not nullable, while its
  column has to allow nothing, because other kinds share the table. All dates and all texts but that of a summary are
  nullable. A kind without its mapping is unknown to EF Core.
- Plans 09 and 13: a missing level is passed on as nothing and never as a number. A cast of the contract's `Unknown`
  gives 0, which is refused as `Invalid` too.
- Three texts lag, and they are not in this plan's list. The comment of `LibraryItem.ParentId` names only a job, a role
  and a bullet as examples and says that a contact and a job have no parent (plan 08 or 22). The row of `Domain/` in the
  document of the integration tests does not name the two new classes, and step 6 of "Adding a kind of library item" in
  `user-data.md` sends a reviewer to `ItemRuleTests` and `UserLibraryTests` only (plan 22).

## Self-Check: PASSED

The created files exist, and the three commits are on the branch.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
