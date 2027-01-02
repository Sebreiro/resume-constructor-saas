---
phase: 06-resume-selection
plan: 23
subsystem: ui
tags: [react, tanstack-query, composer, account-isolation, performance]

requires:
  - phase: 06-resume-selection
    provides: "The resolver (11), the fixtures and the generator (03), useNewest and useKnownParts (07), the load and the section address (13), ComposerFrame (20), the queue with its mocks (21)"
provides:
  - "ComposerScreen with data: the page /resumes/$resumeId"
  - "useResumeChanges: the one way in for a press and the one way out for the resume, its choices and its content"
  - "useComposerLoad: one wait for session, library and resume, and the read at a return to the tab and after a refusal"
  - "GonePage for a resume that is unknown, deleted or foreign"
  - "readStoredLibrary takes a second read beside the library and stores nothing after a drop"
  - "largeLibrary and largeResume for component tests, and the guard with 2,000 items"
affects: [06-22, 06-24, 06-25, phase-07]

actuals:
  tokens: 23125
  tasks: 3
  commits: 5
plan_head_before: c8f7a2e57f03761eb0f559de1b21c3e7b05952e3
plan_head_after: 65f2d09135c14c71e0ed588fe60f18d4b5fb65f1

tech-stack:
  added: []
  patterns:
    - "Two answers that belong together: one is read aside and handed to readStoredLibrary as the read beside the library"
    - "A part of a list without an id is known by its kind, so a moved section keeps its objects"

key-files:
  created:
    - src/frontend/user-app/src/features/resumes/use-composer-load.ts
    - src/frontend/user-app/src/features/resumes/use-resume-changes.ts
    - src/frontend/user-app/src/features/resumes/gone-page.tsx
    - src/frontend/user-app/src/features/resumes/composer-test-page.tsx
    - src/frontend/user-app/src/features/resumes/composer-screen.test.tsx
    - src/frontend/user-app/src/features/resumes/composer-failures.test.tsx
    - src/frontend/user-app/src/features/resumes/composer-other-tab.test.tsx
    - src/frontend/user-app/src/features/resumes/contract-fit.test.ts
    - src/frontend/user-app/src/features/resumes/large-resume.test.tsx
    - src/frontend/user-app/src/shared/testing/large-library.ts
  modified:
    - src/frontend/user-app/src/features/resumes/composer-screen.tsx
    - src/frontend/user-app/src/features/resumes/save-bar.tsx
    - src/frontend/user-app/src/features/resumes/use-joined-announcements.ts
    - src/frontend/user-app/src/api/library-calls.ts
    - src/frontend/user-app/src/shared/page-parts/known-parts.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "A page that opens does not show the resume of an earlier visit from the cache; only its name is used, as the title"
  - "An address whose id has not the form the server writes shows the page of a missing resume, and no request is sent for it"
  - "A session that cannot be read after a refusal counts as a failed read, so nothing else is asked before Try again"

patterns-established:
  - "Tests of the composer open it with openLoaded of composer-test-page.tsx, which drops what still waits at the end"

requirements-completed: [RES-01, RES-02, RES-12]

coverage:
  - id: D1
    description: "A tick, a move of an item and a move of a section are in the content before their answer, after it and after a reload"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/composer-screen.test.tsx#%s is in the content before its answer, after it, and after a reload"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/composer-failures.test.tsx#generated resume %i"
        status: pass
    human_judgment: false
  - id: D2
    description: "A move changes this resume only"
    requirement: RES-02
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/composer-screen.test.tsx#another resume of the same library stays as it was"
        status: pass
    human_judgment: false
  - id: D3
    description: "An item made after the resume is marked as new and is in the content only when it is ticked, also when another tab added it"
    requirement: RES-12
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/composer-screen.test.tsx#an item made after the resume is marked"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/composer-other-tab.test.tsx#items that another tab added are marked"
        status: pass
    human_judgment: false
  - id: D4
    description: "Failures, refusals, a return to the tab and a changed account show what is stored and nothing of another user"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/composer-failures.test.tsx"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/composer-other-tab.test.tsx"
        status: pass
    human_judgment: false
  - id: D5
    description: "With 2,000 items a press draws only the rows that change and is in the content within 2 seconds"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/large-resume.test.tsx"
        status: pass
    human_judgment: false

duration: 66min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 23: The Composer with Real Data Summary

**The composer reads the session, the library and the resume as one wait, shows each press before its answer through one hook over the queue and the resolver, and stays under 170 ms for a press with 2,000 items**

## Task Commits

1. **Task 1: a tick before its answer and after a reload** - `462c437c` (feat, tests in the same commit)
2. **Task 2: failures, refusals, another tab, another account** - `9d17f517` (test), `cd6004e6` (feat)
3. **Task 3: 2,000 items, and the README** - `f78807f9` (test)
4. **After the whole suite: a test of the guard that expected the old title** - `65f2d091` (test)

## Checks

| Check | Result |
|-------|--------|
| Whole component suite, after the last edit | 4500 passed in 178 files |
| `typecheck`, `eslint --max-warnings 0 src`, `prettier --check docs src` | clean |
| `duplication` | 0 clones |
| `check:translations`, `check:matrix`, `build`, `check:dist` | clean |

Not run: the browser tests of `e2e/` and the tests of the backend, as the run asked.

The first whole run had one failure, in `session-guards.test.tsx`. Its cause: the mock server of that file holds no resume,
so the page shows "Resume" only while it loads and then "Resume not found". The test had passed before when it looked
early enough. It expects the last title now.

## The press with 2,000 items

Measured from the click to the drawn content, with 1,000 items ticked, on this machine, in five runs:

| Press | Five runs, in ms | Longest |
|-------|------------------|---------|
| A tick of the last skill | 139, 133, 132, 132, 132 | 139 |
| A move of the section "Skills" | 163, 162, 125, 126, 161 | 163 |

The bound here is 500 ms and the limit in the file is 2 seconds. Nothing of plan 20 had to be repaired.

| Press | Rows drawn again | Texts of the content drawn again |
|-------|------------------|----------------------------------|
| The tick | 2: its own row, and the row that was the last shown one and can now move down | 0 |
| The move of the section | 0 | 0 |

## Acceptance

- The content is read while the change still waits: `stateOf(id).waiting` has one entry, and its answer is held.
- `resolveResume` is called at one place outside tests: `shownOf` in `use-resume-changes.ts`.
- `ComposerFrame` is drawn at one place outside tests: `composer-screen.tsx`.

### Every row of "Saving without a button"

| Row | Where it is tested |
|-----|--------------------|
| A press | `composer-screen.test.tsx`, before its answer |
| An answer while newer changes wait; an older answer | `composer-failures.test.tsx`, fifty generated resumes; `resume-query.test.ts` |
| A change fails | `composer-failures.test.tsx`, the second of three; the texts in `save-bar.test.tsx` |
| `429` | `save-bar.test.tsx`, `resume-sending.test.ts` |
| "Try again" | `composer-failures.test.tsx`, both in their order |
| A new press while "Try again" is offered | `composer-failures.test.tsx`, takes the failed ones along |
| A new press after the read of a refusal failed | `resume-changes.test.ts`, three cases |
| `404` or `409` | `composer-failures.test.tsx`, both |
| The read after it fails | `composer-failures.test.tsx`, the resume and the session |
| The text leaves | `composer-failures.test.tsx`, "Got it" and "Try again"; `resume-changes.test.ts` |
| One press in several requests, a later one fails | `resume-changes.test.ts`, the failure with everything behind it |
| The session ended; "Sign out" | `composer-other-tab.test.tsx`; `resume-sending.test.ts`; `user-data-rule.test.tsx` |
| The resume does not exist | `composer-screen.test.tsx`, `composer-failures.test.tsx`, `composer-other-tab.test.tsx` |
| Another tab or device | `composer-other-tab.test.tsx` |

No test waits for a length of time before it looks for something that should be there. `waitForArrival` stands only before
a claim that nothing more came.

## Guards seen failing

Each was taken out, the tests were run, and it was put back.

| Taken out | Tests that failed |
|-----------|-------------------|
| The list of the sections for the address | 2, both addresses |
| `answerTaker`, in a step that stores the resume by hand from a read that no drop cancels | 6, among them all four of the two held answers |
| The wait for the session at a return to the tab | 2 |
| The question for the session after a refusal | 2 |
| The page of a missing resume after a later read | 2 |
| The word on newer saved changes | 2 |
| `memo` of a row | 2, with 2,000 rows drawn |
| The shared parts of choices and content | 2 |
| The kind as the key of a section | 1 in the guard, 1 in `known-parts.test.ts` |
| The limit of 2 seconds, set to 1 ms | 2, in each of five runs |

**A limit of this proof.** When only `answerTaker` and the look at the drop were taken out, no test failed, because
`dropUserData` cancels both reads and so nothing is left to store. With a read that no drop cancels, the four cases failed
without `answerTaker` and passed with it. Both guards stay.

## TDD Gate Compliance

- Task 1 is the tracer. Its verify passed before Task 2 began.
- **Task 2 was test-first only for two of its cases.** The code of the tracer already did most of it. In `9d17f517` two tests
  fail: the session that cannot be read after a refusal, and the user who leaves while the library is waited for. `cd6004e6`
  makes them pass. The table of guards is the proof for the others.
- **Task 3 has no failing commit.** The page was quick enough from the start. Its count and its time were seen failing.

## Deviations from Plan

1. **[Rule 2] `src/api/library-calls.ts`, outside `files_modified`.** `readStoredLibrary` takes a read that runs beside the
   library, so both are asked together; the plan would have read the resume first. It also looks at `watchUserData`,
   which plan 21 had left open. Two tests in `library-calls.test.tsx`.
2. **[Rule 1] `src/shared/page-parts/known-parts.ts`, outside `files_modified`.** A section that every library has carries no
   id and was matched by its place, so a move drew its whole content again. It is matched by its kind now. This is used
   in place of `replaceEqualDeep`, which matches by place only.
3. **[Order of the run] `save-bar.tsx` and `use-joined-announcements.ts`, with two of their tests.** The types of `@/api`
   took the place of `SavePhase` and of the members of `SaveState` and `SaveOutcome`.
4. **[Rule 3] `src/app/app.test.tsx` and `src/app/session-guards.test.tsx`.** They opened a resume that no server held. The
   first has two resumes now, and the second expects the page of a missing one.
5. **An id of another form is not asked for.** The plan names "no request but the first". Such an id cannot be found, and
   the address could carry a path to another route of the API. So no request is sent.
6. **The test of a row that stays in its place** presses a tick and a move. After a failed move the other rows stay, and the
   moved row goes back to its old place.

## For the next plans

- **24 (browser tests):** `e2e/session.spec.ts` opens `/resumes/0d5b8a71-…` and expects the title `resumeTitle` ("Resume"). The
  page now ends with "Resume not found" there. The test needs a resume that was made, or that title.
- **25 (docs):** the README has the entries of the whole folder `src/features/resumes/`, also those of plans 12, 17 and 20.
  The entry of `resumes-screen.tsx` is unchanged and belongs to plan 22.
- **Phase 7:** `useResumeChanges` gives `shown` with `resume`, `choices` and `content`. `content` is the same object until it says
  something else, so the preview can follow it. `shown.resume` has the changes that wait on top.
- A test of the composer uses `openLoaded`, `fillServer` and `answerAll` of `composer-test-page.tsx`.
- The mock server holds a session only until the reset, so a test cannot let a held session go.
- In WebKit the new tests pass. Two tests of plan 20 in `composer-frame.test.tsx` fail there: the order of the Tab stops, and
  the press on a button that is not available. CI runs the component tests in Chromium only. The cause was not looked for.

## Known Stubs

None.

## For the owner

Nothing.

## Self-Check: PASSED

Every file named above exists, and the five commits are on the branch of this plan.
