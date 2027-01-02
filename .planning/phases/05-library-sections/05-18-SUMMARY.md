---
phase: 05-library-sections
plan: 18
subsystem: frontend-library
tags: [react, library, forms, component-tests, i18n]
status: complete

requires:
  - phase: 05-library-sections
    provides: The 36 hooks and the mocked library of thirteen kinds (plan 16)
  - phase: 05-library-sections
    provides: The nine sections on the page and the shared cases of a kind (plan 17)
provides:
  - Summaries, languages and certifications that are added, edited, moved and deleted on the library page
  - What each of the three shows as a view of plain values, which knows neither the page nor the form
  - The seven levels of a language in the order of the app, with their words
affects: [05-21, 05-22, library, resume-editor]

# tokens: chars/4 over the diff of the four commits
actuals:
  tokens: 18970
  tasks: 3
  commits: 4
plan_head_before: b16836aef186625dba9453a864315342f055f59a
plan_head_after: f8cfcc0f251c2faa8650aa24fbebab9f5fbeffd7

tech-stack:
  added: []
  patterns:
    - What an item shows stands in `<kind>-view.tsx` and takes plain values, so another page can show it
    - Fields that differ only in their name share their props in one function of the form

key-files:
  created:
    - src/frontend/user-app/src/features/library/language-levels.ts
    - src/frontend/user-app/src/features/library/language-view.tsx
    - src/frontend/user-app/src/features/library/languages-section.test.tsx
    - src/frontend/user-app/src/features/library/summary-view.tsx
    - src/frontend/user-app/src/features/library/summaries-section.test.tsx
    - src/frontend/user-app/src/features/library/certification-view.tsx
    - src/frontend/user-app/src/features/library/certifications-section.test.tsx
  modified:
    - src/frontend/user-app/src/features/library/language-form.tsx
    - src/frontend/user-app/src/features/library/languages-section.tsx
    - src/frontend/user-app/src/features/library/summary-form.tsx
    - src/frontend/user-app/src/features/library/summaries-section.tsx
    - src/frontend/user-app/src/features/library/certification-form.tsx
    - src/frontend/user-app/src/features/library/certifications-section.tsx

key-decisions:
  - "A form without a level holds no level at all instead of an empty one, so the empty choice can never be one of the contract"
  - "A language without a level throws before a request is made; the check of the form stops it earlier"
  - "The order of the levels is a list of the app; a test compares it with the levels of the contract"

patterns-established:
  - "The cursor of a long text is read in the step that gives it focus; a later look does not notice a missing `enter`"

# The plan's requirements, copied. This plan does not tick them in REQUIREMENTS.md.
requirements-completed: [LIB-05, LIB-08, LIB-10]

coverage:
  - id: D1
    description: "Several summaries are created, edited, moved and deleted, with bold words, links and a label for the user only"
    requirement: "LIB-05"
    verification:
      - kind: integration
        ref: "src/features/library/summaries-section.test.tsx (64 cases)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Languages are kept with one of seven levels, which has the same words in the select and in the item"
    requirement: "LIB-08"
    verification:
      - kind: integration
        ref: "src/features/library/languages-section.test.tsx (55 cases)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Certifications are kept with issuer, two dates and a link, each of which may be missing"
    requirement: "LIB-10"
    verification:
      - kind: integration
        ref: "src/features/library/certifications-section.test.tsx (67 cases)"
        status: pass
    human_judgment: false
  - id: D4
    description: "No text says that a resume will print the word of a level"
    verification: []
    human_judgment: true
    rationale: "A person reads the texts. This plan adds no text, and no text about a level in the two language files names a resume"

duration: about 45min
completed: 2027-01-02
---

# Phase 5 Plan 18: Summaries, languages and certifications Summary

**A user keeps several summaries, the languages they speak with a level, and their certifications with dates and links,
each built from the general form and the general list.**

## Performance

- **Duration:** about 45 min. The start was not written down; the time is counted from the commit before the plan.
- **Tasks:** 3
- **Files:** 13 (7 new)

## Task Commits

1. **Task 1: a language with its level** - `ec81f2e` (feat)
2. **Task 2: summaries** - `37d76ff` (feat)
3. **Task 3: certifications** - `fe23782` (feat)
4. **After the tasks: the longest level fits into the select** - `f8cfcc0` (test)

## What was seen failing first

A part of the new cases of each file ran against the empty forms and sections before their code was written.

| Test file | State | Result |
|-----------|-------|--------|
| `languages-section.test.tsx` | Empty form and section, 8 cases chosen by name | 8 failed |
| `summaries-section.test.tsx` | The same, 8 cases | 8 failed |
| `certifications-section.test.tsx` | The same, 8 cases | 8 failed |

The other cases of the three files were not run before the code. The language form and section had been written once by
then; they were put aside for the red run and put back.

Faults made on purpose, each taken back:

| Fault | Result |
|-------|--------|
| The words of the level `Native` taken out of `language-levels.ts` | The type check fails: TS1360, "does not satisfy the expected type" |
| `enter` not handed on by the summary form | Not noticed at first. A case was added that reads the cursor in the step of the focus; it fails then |
| `settle` not handed on by the summary form | 2 cases failed |
| The typed link address left out of `requestOf` of the summary | 1 case failed |

The red runs were read by hand; no record was written for the evidence tool.

## Checks, after the last edit

| Check | Result |
|-------|--------|
| Whole component suite, Chromium, port 63429, 4 workers | 3266 passed in 128 files |
| Type check, lint of the whole app, format | pass |
| Duplication | 0 clones |
| Suppressions, file names, translations, no backend calls, rule matrix | pass |
| The three new files on WebKit | 9 failed, 176 passed; see below |

### The nine failures on WebKit

They are three shared cases for each of the three kinds:

- "a new …, not found, the session answers signed-in" and "… failed": `item-form-cases.tsx`, line 201
- "a delete that fails keeps the question, and the red button tries again": `section-cases.tsx`, line 307

Both lines expect focus on a button that the test pressed with the pointer, and WebKit gives such a button no focus. The
contacts, which this plan does not touch, fail in the same three cases on the same two lines. So the command of the plan
for WebKit ends with an error. The shared files were not changed, because two other plans work with them at the same time.
The case of the widest level was added later and passes on WebKit too.

## Deviations from Plan

**1. Three more files, `language-view.tsx`, `summary-view.tsx` and `certification-view.tsx`.** The dispatch of this plan
asked for what an item shows in a file of its own, for the resume editor of Phase 6.

**2. [Rule 2] One more commit after the three tasks.** A truth of the plan says that the longest level fits into the
column. The first tests measured the select and not the words in it.

**3. The check on WebKit does not pass as the plan wants it.** See above.

**4. A level the app does not know is put into the page by a test through the query cache.** The schema of the contract
refuses a library with such a level, so today the whole library fails to load before the rule of the item can act.

**Files outside the plan's list:** the three view files.

## For the plans that follow

- **Plan 21:** the three lists are constants of their modules, and what an item shows is drawn from the item alone. For
  the browser tests: a language needs a level before it can be saved, a summary needs only its text, and a
  certification only its name. The groups of the two dates are "Issue date (optional)" and "Expiry date (optional)".
- **Plan 22:** the README of the app can name the view files and `language-levels.ts`. `Adding a kind of library item`
  does not say yet that what an item shows gets a file of its own.
- **Plans 21 and 22:** the three shared cases that fail on WebKit need the keyboard in place of the pointer.

## For the code review

- `optionalMember` of `item-values.ts` is private, and that file belongs to no plan of this wave. The summary and the
  certification write the optional member themselves. It is worth one shared function once the wave is merged.
- The names and lines of a language and a certification use `work-part.module.css`, which is named after the jobs.
- A level that is newer than the app makes the library unreadable, as deviation 4 says. The item rule for it is ready
  but has no effect until the schema lets such a level through.

## Known Stubs

None. Nothing was added to `.planning/WINDOWS.md`, because the plans of this wave run side by side.

## For the owner

Nothing.

## Self-Check: PASSED

The seven new files exist, the commits `ec81f2e`, `37d76ff`, `fe23782` and `f8cfcc0` are on this branch, only files of the
library feature changed, and no started program is left.

---
*Phase: 05-library-sections*
*Completed: 2027-01-02*
