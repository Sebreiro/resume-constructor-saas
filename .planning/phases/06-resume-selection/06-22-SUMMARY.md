---
phase: 06-resume-selection
plan: 22
subsystem: ui
tags: [react, tanstack-query, forms, conflict, focus, account-isolation]

requires:
  - phase: 06-resume-selection
    provides: "The queries, the calls and the queue of the resumes (21), the texts (07), the shared page parts (14), the route and the title of the page (18)"
provides:
  - "The page /resumes: the list with new, rename and delete in place"
  - "useResumesLoad: the list after an answer of this visit, and the library only for a user without a resume"
  - "readStoredResumes: a read beside the page after a refusal or a failure"
  - "ResumeNameForm and useNameSave: one form for the name of a new and of a stored resume"
  - "resumes-test-page.tsx: the harness for tests of the page"
affects: [06-23, 06-24, 06-25]

actuals:
  tokens: 29207
  tasks: 3
  commits: 5
plan_head_before: c8f7a2e57f03761eb0f559de1b21c3e7b05952e3
plan_head_after: 2a852db7ed6759cbcc79a8a6180967b00b0cd0ae

tech-stack:
  added: []
  patterns:
    - "A page that must not show a cached answer of an earlier visit asks isFetchedAfterMount"
    - "A request that only picks a sentence answers nothing when it fails, so the page shows no failure for it"
    - "A read that runs behind an open form never closes anything"

key-files:
  created:
    - src/frontend/user-app/src/features/resumes/use-resumes-load.ts
    - src/frontend/user-app/src/features/resumes/resumes-page.ts
    - src/frontend/user-app/src/features/resumes/resume-list.tsx
    - src/frontend/user-app/src/features/resumes/resume-row.tsx
    - src/frontend/user-app/src/features/resumes/open-button.tsx
    - src/frontend/user-app/src/features/resumes/resume-name-form.tsx
    - src/frontend/user-app/src/features/resumes/use-name-save.ts
    - src/frontend/user-app/src/features/resumes/use-rename.ts
    - src/frontend/user-app/src/features/resumes/resume-delete.tsx
    - src/frontend/user-app/src/features/resumes/use-resume-delete.ts
    - src/frontend/user-app/src/features/resumes/resume-problems.ts
    - src/frontend/user-app/src/features/resumes/resume-moment.ts
    - src/frontend/user-app/src/features/resumes/resumes-screen.module.css
    - src/frontend/user-app/src/features/resumes/resumes-test-page.tsx
  modified:
    - src/frontend/user-app/src/features/resumes/resumes-screen.tsx
    - src/frontend/user-app/src/app/google-result-search.test.tsx
    - src/frontend/user-app/src/app/app.test.tsx

key-decisions:
  - "The field of the name is not locked while a name is saved, as in the library: what is typed meanwhile stays in the form, and after a creation the form becomes the one of the new resume"
  - "After a refusal or a request without an answer the list is read beside the query of the page, so a failed read costs no typed name"
  - "The resume feature has its own copy of the rules for a name, because it may not import the library feature"

patterns-established:
  - "renderResumes puts the mocks, a guard keyed by the account and the drop of the user's data in place"

requirements-completed: [RES-01, RES-11]

coverage:
  - id: D1
    description: "The page lists the resumes of this visit, and says what comes first without one; loading, a failure, a lost session and another account"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/resumes-screen.test.tsx"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/resume-moment.test.tsx"
        status: pass
    human_judgment: false
  - id: D2
    description: "A user makes a resume with a name and is on its page; every refusal and failure keeps the name"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/resume-name-form.test.tsx"
        status: pass
    human_judgment: false
  - id: D3
    description: "A resume is renamed in place, with the conflict, a resume that is gone and text typed meanwhile"
    requirement: RES-11
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/resume-row.test.tsx"
        status: pass
    human_judgment: false
  - id: D4
    description: "A resume is deleted in place, and the library gets no request that changes it"
    requirement: RES-11
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/resumes/resume-delete.test.tsx"
        status: pass
    human_judgment: false

duration: 47min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 22: The List of the Resumes Summary

**The page `/resumes` lists the resumes with their moments; a user makes, renames and deletes one in place, and no typed name is lost to a conflict, a failure or a late answer**

## Task Commits

1. **Task 1: a user names a resume, is in it, and finds it in the list** - `e455bf31` (feat)
2. **Task 2: rename in place, with the conflict** - `0b2dace3` (test), `0ea26b8f` (feat)
3. **Task 3: delete in place, and what the app still holds** - `ce71717d` (test), `2a852db7` (feat)

## Checks

| Check | Result |
|-------|--------|
| Whole component suite, once, after the last edit | 178 files, 4,455 tests, all passed |
| Tests of the page (`res*.test.tsx`) | 81 passed |
| Type check, ESLint on the changed files, Prettier on `src` | passed |
| Translations, file names, duplication | passed, 0 clones |
| Coverage of the new files | every one over 96 % of the lines |

Not run: `pnpm check`, the backend tests and the browser tests. The page was looked at in screenshots at 1200 and 360
pixels. That focus is on the title of the new resume's page after a creation was seen in the real app with a test that
was not kept: the app shell gives it, so no test of this folder can hold it.

## TDD Gate Compliance

- Task 1 is the tracer and had no failing test first. Its verify step passed before its commit and again, as part of
  the runs of task 2, before the delete was begun.
- Tasks 2 and 3: each had 18 tests that failed for the missing buttons, committed before the code.
- The test that a late read closes no open form came with the code of task 3. It was seen failing against the version
  that closed the form.
- `0b2dace3` holds one line that is too long for ESLint. The next commit breaks it.

## Deviations from Plan

**1. [Rule 2] Text typed while a name is saved is kept.** The plan does not name the case. The decision of phase 4 says
that fields are not locked, and the contract lists `form.changedSince`. A creation with later text does not move to the
new resume; its form becomes the form of that resume.

**2. [Rule 1] A late read closed an open form.** After a deletion without an answer the list is read behind the
question. When it showed the deletion as done, it closed whatever form was open by then. It now only says so.

**3. Helper files.** The bodies of functions are limited to 60 lines, and the work is split further than the plan's
list.

## Files Outside `files_modified`

- New in `src/features/resumes`: `resumes-page.ts`, `open-button.tsx`, `use-name-save.ts`, `use-rename.ts`,
  `use-resume-delete.ts`.
- `src/app/google-result-search.test.tsx`: two tests wait for "New resume", because the page now loads after its title.
- `src/app/app.test.tsx`: the row of `/resumes` compared the whole text of the page with the title and the sentence. It
  now expects the text of an empty account too, and waits for it. No other test of `src/app` needed a change.

## For Later Plans

- **23:** after a creation the new resume is first in the cached list and is in its own query.
- **24:** the page is ready when "New resume" is there; the title comes before the list. Names: form "New resume" with
  "Create the resume"; form "Rename resume" with "Save"; buttons "Rename <name>" and "Delete <name>"; the question is a
  group that starts with "Delete “", with the name between U+2068 and U+2069; its red button is "Delete the resume".
  After a deletion focus is on the title. Focus after a creation is worth a browser test.
- **25:** the list is asked at each opening and after each change, and after a refusal or a failure it is read beside
  the page. The library is asked only without a resume. The limits in `resume-problems.ts` are copies of `ResumeLimits`.

## Known Stubs

None.

## For the Owner

Nothing to decide.

## Self-Check: PASSED

The files named above exist, and the five commits are in the history of the branch.
