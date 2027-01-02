---
phase: 06-resume-selection
plan: 06
subsystem: ui
tags: [typescript, queue, resume, offline, sign-out]

requires: []
provides:
  - "createResumeChanges: a queue that sends the changes of one resume one after another and ends with its user"
  - "The steps of its state as pure functions, and the form of a change (ResumeChange)"
affects: [06-21, 06-22, 06-23]

actuals:
  tokens: 11400
  tasks: 2
  commits: 3
plan_head_before: a87b14317cd220ce5bd06dcbb90b025814a1dc65
plan_head_after: dfba5cb5f97635e79d9943b935843fb835927f19

tech-stack:
  added: []
  patterns:
    - "State of one resume replaced as a whole by one pure step per event, ready for useSyncExternalStore"
    - "A run is known by a token; taking the token away makes every late answer count for nothing"

key-files:
  created:
    - src/frontend/user-app/src/api/resume-changes.ts
    - src/frontend/user-app/src/api/resume-changes.test.ts
    - src/frontend/user-app/src/api/resume-change-steps.ts
    - src/frontend/user-app/src/api/resume-change-steps.test.ts
  modified: []

key-decisions:
  - "A press that comes during the read after a refusal is sent, and the queue then ends in refused and not in rest, so the page still says that other changes were dropped"
  - "A resume at rest is not marked as dropped, because nothing of it was taken away"
  - "An answer that cannot be stored counts as a failure, so the queue never stands still in sending"

patterns-established:
  - "A queue in src/api knows no route, cache or session: it is given send, accept, isRefusal and onLost"

requirements-completed: [RES-01, RES-02]

coverage:
  - id: D1
    description: "Changes of one resume are sent in the order of the presses, two resumes side by side, and a failure takes back everything behind it"
    requirement: "RES-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/resume-changes.test.ts#three presses are sent one after another in their order, and the rest comes with the last answer"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/resume-changes.test.ts#Failure: the change goes back with everything behind it, and nothing is sent again by itself"
        status: pass
    human_judgment: false
  - id: D2
    description: "A new press takes the failed changes along without what it names itself; a tick names a state and an order a whole list"
    requirement: "RES-02"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/resume-change-steps.test.ts#a press after a failure takes out what any of its changes names"
        status: pass
    human_judgment: false
  - id: D3
    description: "A 404 or a 409 drops the changes of the resume and reads the open page again"
    requirement: "RES-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/resume-changes.test.ts#404, 409: everything of that resume is dropped and the page is read once, then it is refused"
        status: pass
    human_judgment: false
  - id: D4
    description: "After the data of a user was dropped nothing more is sent, a late answer changes nothing, and who waits hears isDropped"
    requirement: "RES-01"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/api/resume-changes.test.ts#Other account, sign-out: dropAll ends the sending, and a late answer changes nothing"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/api/resume-changes.test.ts#who waits for the rest hears of dropAll once all states are new, and can tell it from stored"
        status: pass
    human_judgment: false

duration: 27min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 06: The queue of the changes of a resume Summary

**A small queue in `src/api/` that sends ticks and orders of a resume one after another, takes them back in one step
after a failure, and ends with `isDropped` when its user is gone**

## Performance

- **Duration:** 27 min
- **Started:** 2027-01-02T10:51:28Z
- **Completed:** 2027-01-02T11:17:59Z
- **Tasks:** 2
- **Files created:** 4

## Accomplishments

- `press` changes the state before it returns; the request starts in a microtask after it. One request of a resume runs
  at a time, and two resumes send side by side.
- A failure takes back the change and everything behind it. Only "Try again" or a new press sends it again.
- A `404` or a `409` drops the changes of that resume and runs the reader of the open page; without one it is `refused`
  at once. After a read that failed, the next change reads first.
- `drop` and `dropAll` end the run, mark the state with `isDropped`, and then tell the listeners once. A late answer is
  not stored, a late error is told to nobody, and a press that was not sent yet never is.

## Task Commits

1. **Task 1: three presses in their order, a failure, Try again** - `dc9313c0` (feat)
2. **Task 2: a new press, a refusal with its read, a user who is gone** - `b821f92c` (test), `dfba5cb5` (feat)

## Checks

| Check | Result |
|-------|--------|
| Both test files, `COMPONENT_PORT=63436` | 47 passed |
| Whole component suite | 140 files, 3,840 tests passed |
| Type check, ESLint on `src/api`, Prettier on `src/api` | passed |
| Duplication | 0 clones |

Seen failing first, against functions that did nothing: 11 tests in task 1, 27 in task 2, each on an assertion or on a
call that was expected and never made. Two guards were broken by hand, and a test failed each time: the token of a run,
and the reader that a page takes back.

## Decisions Made

- **A press during the read after a refusal.** The plan does not say how it ends. Ending in `rest` would lose the
  refused changes without a word, because the page said only "Saving…" until then. So it is sent and the phase is
  `refused` afterwards. The same holds for "Try again" after a read that failed when a later change waits with it. A
  plain new press after a read that failed ends in `rest`, because the text was there and leaves with the next change.
  `error` carries this while the queue is under way; no phase and no member was added.
- **`isDropped` of a resume at rest.** `drop` and `dropAll` leave such a state as it is and tell nobody, because there was
  nothing to take away.
- **What stays after `dropAll`.** The id of a resume with its mark, so that a listener can read it later. No change, no
  error and no answer of the user stays.
- **The names of the fixed sections** are a closed list in the type, with the names of the contract.

## Deviations from Plan

- **[Rule 2 - Missing critical] An answer that cannot be stored.** When `accept` throws, the change counts as failed.
  Otherwise the queue would stand in `sending` for ever. Found in task 1, committed in `dc9313c0`.
- `resume-change-steps.ts` exports four names beside those the plan lists: `atRest`, `isUnderWay`, `takenAlong` and
  `withDrop`. Task 2 has a commit of its own for the failing tests.

**Total deviations:** 1 auto-fixed (missing critical). **Impact:** none on other plans. No file outside the list changed.

## Issues Encountered

None.

## For the owner

Nothing.

## Next Phase Readiness

- **Plan 21:** the queue is given `send`, `accept`, `isRefusal` and `onLost`. `accept` is called before the change leaves
  `waiting`, and not at all after a drop. `onLost` is called after the state is new, so it may call `dropAll` itself. It
  is not told an error that comes after a drop. `dropAll` is not called by anything yet: `dropUserData` has to do it.
- **Plan 23:** read `phase` and not `error` to choose the text of the bar, because `error` can be there while the phase is
  `sending`, `retrying` or `readingAgain`. `attach` has to be taken back when the page leaves. A reader that rejects
  leads to `failed` with `needsRead`.
- **Plan 22:** `refused` is what `list.dropped` shows, `failed` is `list.unsaved`. A page that left during the read after a
  refusal can leave `failed` with an empty `failed` list, for which `hasUnsaved` is false.

## Self-Check: PASSED

The four files exist, and the three commits are in the history of this branch.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
