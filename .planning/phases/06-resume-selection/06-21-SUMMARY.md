---
phase: 06-resume-selection
plan: 21
subsystem: ui
tags: [react, tanstack-query, queue, msw, account-isolation, beforeunload]

requires:
  - phase: 06-resume-selection
    provides: "The pure queue createResumeChanges (19), the generated client of the resumes (13), the page after a sign-in (26)"
provides:
  - "resumesQueryOptions and resumeQueryOptions, with the rule on revisions for reads and answers"
  - "useCreateResume, useRenameResume, useDeleteResume and readPageResumes"
  - "resumeChangesOf and useResumeChangeState: the queue joined with the routes, the cache and the session"
  - "watchUserData and answerTaker: no late answer of one user reaches the cache of the next one"
  - "unsavedChanges: the browser asks before the page is unloaded while a change is not stored"
  - "applyResumesMock with a mocked server of resumes"
affects: [06-22, 06-23, 06-25]

actuals:
  tokens: 30854
  tasks: 3
  commits: 4
plan_head_before: d3e41b35a0fc1db1bfff030ba860e5613d10c666
plan_head_after: f65e723ae00866c87b796a6ce01cb227625d0f94

tech-stack:
  added: []
  patterns:
    - "A call that stores data of a user takes watchUserData or answerTaker before its request is sent"
    - "What is no query joins the drop of the user with dropWithUserData"

key-files:
  created:
    - src/frontend/user-app/src/api/resume-query.ts
    - src/frontend/user-app/src/api/resume-calls.ts
    - src/frontend/user-app/src/api/resume-sending.ts
    - src/frontend/user-app/src/api/resume-mock-fixtures.ts
    - src/frontend/user-app/src/api/resume-mock-store.ts
    - src/frontend/user-app/src/api/resume-mock-scenarios.ts
    - src/frontend/user-app/src/app/unsaved-changes.ts
  modified:
    - src/frontend/user-app/src/api/user-data.ts
    - src/frontend/user-app/src/api/mock-worker.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/src/api/resume-change-steps.ts
    - src/frontend/user-app/src/app/query-client.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "user-data.ts does not import the queue; the queue joins the drop with dropWithUserData, because the import would be a cycle that fails at load"
  - "The end of the user is looked for inside the mutation and around it: inside, a late 401 asks nothing about the session of the next user; around it, a session that is lost by the call itself ends as dropped"
  - "A rename and a delete end as savedNotRead when no page shows the list"

patterns-established:
  - "A component test does not end while a change waits: it polls hasUnsaved or drops the queue"

requirements-completed: [RES-01, RES-02, RES-11]

coverage:
  - id: D1
    description: "A tick or an order goes through the queue to its own route, and its answer is in the cache unless a newer one is there"
    requirement: RES-02
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/api/resume-sending.test.ts"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/api/resume-query.test.ts"
        status: pass
    human_judgment: false
  - id: D2
    description: "A resume is made, renamed and deleted; a delete of one that is gone counts as done and drops its changes"
    requirement: RES-11
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/api/resume-calls.test.ts"
        status: pass
    human_judgment: false
  - id: D3
    description: "After the data of a user is dropped no late answer is stored and no waiting change is sent"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/api/resume-calls.test.ts#$name that ends after its user is gone with $says stores and asks nothing"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/user-data-rule.test.tsx#the changes that wait leave with their user when $how"
        status: pass
    human_judgment: false
  - id: D4
    description: "The browser asks before the page is unloaded while a change is sent, waits or has failed, and at no other time"
    requirement: RES-02
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/unsaved-changes.test.tsx"
        status: pass
    human_judgment: false

duration: 42min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 21: Queries, Queue and Calls of the Resumes Summary

**The resumes have two queries, three calls and one sending queue per query client; a drop of the user's data ends all of them, and the browser asks before unsaved changes are lost**

## Task Commits

1. **Task 1: a tick through the queue and its answer into the cache** - `273bc8fe` (feat)
2. **Task 2: make, rename, delete, and the drop with the user** - `0ab5b568` (feat, tests in the same commit)
3. **Task 3: the question before the tab closes, and the README** - `61b52b7b` (test), `f65e723a` (feat)

## Checks

After the last edit of code and docs:

| Check | Result |
|-------|--------|
| Whole component suite | 4287 passed in 169 files |
| `typecheck`, `prettier --check docs src` | clean |
| `eslint --max-warnings 0 src/api src/app` | clean |
| `duplication` | 0 clones |

`check:matrix`, `build` and `check:dist` passed shortly before that. After them only two test files changed.

## Guards seen failing

Each guard was taken out, the tests were run, and the guard was put back.

| Guard taken out | Tests that failed |
|-----------------|-------------------|
| `watchUserData` never tells of a drop | 37: all 30 late answers of creation, rename and delete (a success, 401, 404, 409, no answer; with and without a next user), the three held calls over the sign-out button, and 4 more |
| The drop of the queue in `dropUserData` | 10: the five late answers of a tick, the changed account, the sign-out, and 3 more |
| `answerTaker` stores after a drop | 7 |
| The cancel and removal of the queries | 4, among them the held reads that end with a success and with a 404 |
| The look inside the mutation | 3: the late 401 of each call asks for the session of the next user |
| The look around the mutation | 3 |
| The look of the delete before it changes the cache | 2 |
| The look after the read of the list | 1 |
| The cancel of an older read of the list | 1 |
| The drop of the queue after a delete | 1 |
| A 404 of a delete counts as done | 1 |
| The rule on revisions, in a read, in an answer, and for an equal revision | 1, 1 and 2 |
| The listener is taken away again | 5 |

**Not seen failing:** the held reads were tested with a success and a 404 only, not with a 401, a 409 or no answer. A
drop cancels a read whatever its answer is.

## Places that store data of a user

| Place | What guards it |
|-------|----------------|
| `resume-sending.ts`, `accept` (not exported) | Called by the queue, whose runs end with `dropAll`, and by `answerTaker` |
| `resume-calls.ts`, `changeList` | Creation and rename: after `answerTaker` gave a resume. Delete: after `watchUserData` |
| Reads of the list and of one resume | `dropUserData` cancels them |
| `library-calls.ts`, `readStoredLibrary` (older) | Stores only while the page that showed the library is open. This is neither of the two functions nor a cancelled read, see below |
| `session-query.ts`, the last session (older) | Its key has the prefix of user data, and it is stored in one step with no request |
| `account-calls.ts` (older) | Stores the signed-out answer, which holds no data of a user |

## TDD Gate Compliance

- Task 1 is the tracer and has no RED gate. Its verify passed before task 2 began.
- **Task 2 did not follow RED, GREEN.** Its code was written before its tests, so there is no failing test commit, and the
  two are one commit. The table of the guards above is the proof that its tests can fail.
- Task 3 followed it: the five tests of `61b52b7b` failed on their assertions, with no rule in the app. They were changed
  again in `f65e723a`: two became one table, the count of the listeners became simpler, and a test of the end of the
  rule came.

## Deviations from Plan

1. **[Rule 3 - Blocking] The queue joins the drop, and `dropUserData` does not name it.** `session-query.ts` reads
   `userDataKey` when it is loaded, so an import of the queue in `user-data.ts` would be a cycle that fails. The queue
   calls `dropWithUserData` when it is made. The drop still runs in `dropUserData` and nowhere else.
2. **[Order of the run] `resume-change-steps.ts` is changed, outside `files_modified`.** Its bodies are typed from the
   generated contract now, as the run asked of this plan. Its guard in `resume-changes.test.ts` allows these type
   imports and no others.
3. **[Rule 2] `readPageResumes` is exported too.** Plan 22 needs the read of the list after a refusal.
4. **[Rule 1 - Bug] `unsavedChanges` has a listener of its own for each client.** The first version shared one, and the
   end of one rule took the listener of another. A test found it.
5. **[Process] Task 2 was not test-first**, see above.

## For the next plans

- **22:** `readPageResumes(queryClient)` gives the list, or nothing when the read failed, no page shows the list, or the
  user is gone. After `dropped` the page says and does nothing. A creation never ends as `savedNotRead`. A 409 and a 404 of
  a rename reject; a 404 of a delete does not.
- **23:** give `attach` a read through `queryClient.query(resumeQueryOptions(id))`. An answer of a resume from any other
  call is stored with `answerTaker`, called before the request.
- **22, 23, 25:** a component test must not end while a change waits. `callsEnded` of `tooling/open-calls.ts` does not wait for
  the next change of the queue: a probe saw the second change arrive in the next test. Poll `hasUnsaved()` or call
  `dropAll()` in `onTestFinished`. Remembering the body of each answer in `open-calls.ts` closed the gap in three runs of
  the probe, but that file is outside this plan and is unchanged.
- `openAppAt` empties the cache and not the queue.
- A test that ticks needs `applyLibraryMock({ library: mockFilledLibrary })`, or the mocked server answers 404.
- A mocked change is stored when its request arrives; `loading` holds only the answer.

## Deferred

- `readStoredLibrary` of `library-calls.ts` stores a library by hand, behind "the page is still open" and not behind
  `watchUserData`. The page of the last user leaves when the account changes, and the older test of a late save in `user-data-rule.test.tsx` passes.
  No leak was seen, but this path was not probed here. `watchUserData` there would make the rule the same everywhere.

## Known Stubs

None.

## For the owner

Nothing.

## Self-Check: PASSED

The created files exist, and the four commits are on the branch of the plan.
