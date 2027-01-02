---
phase: 06-resume-selection
plan: 26
subsystem: ui
tags: [react, tanstack-router, return-address, session-guard, google-sign-in, playwright]

requires:
  - phase: 06-resume-selection
    provides: "The routes /resumes and /resumes/$resumeId, and safeReturnTarget (18)"
provides:
  - "The list of the resumes as the page after every sign-in, and after every sign-up that signs in"
  - "expectResumesPage and goToAccount in e2e/account.ts; signIn and signUpWithGoogle end on the list of the resumes"
affects: [06-20, 06-22, 06-23, 06-25, 06-28]

actuals:
  tokens: 12615
  tasks: 2
  commits: 2
plan_head_before: ef3dd9b99525dedb95ed2d750a0008ea4b0dc345
plan_head_after: 08c5ee063639dc70a7f4f20e9c01cc583787c1d2

tech-stack:
  added: []
  patterns:
    - "A browser test that needs the account page after a sign-in goes there with the link of the header (goToAccount)"

key-files:
  created: []
  modified:
    - src/frontend/user-app/src/app/return-path.ts
    - src/frontend/user-app/e2e/account.ts
    - src/frontend/user-app/e2e/library.ts
    - src/frontend/user-app/docs/README.md
    - README.md

key-decisions:
  - "The default target is the constant defaultTarget of return-path.ts, and no other place of the code sets it"
  - "The shared step that sees the list of the resumes also sees the button Sign out, so it proves the session too"

patterns-established:
  - "signIn and signUpWithGoogle end on the list of the resumes; the e-mail address of the account is checked with goToAccount"

requirements-completed: [RES-01]

coverage:
  - id: D1
    description: "Without a return address, and with one that is no page of the app, a sign-in ends on /resumes with focus on its title"
    requirement: RES-01
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/app/return-path.test.ts"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/focus-after-move.test.tsx#after sign-in with $name the title of the list of the resumes has focus"
        status: pass
    human_judgment: false
  - id: D2
    description: "A signed-in user who opens /sign-in, /sign-up or the consent page is sent to /resumes, and Back does not return there"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/session-guards.test.tsx#a signed-in user who opens %s is sent to /resumes"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/google-sign-up-route.test.tsx"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/session.spec.ts#a signed-in user who opens the sign-in page is sent to the list of the resumes"
        status: pass
    human_judgment: false
  - id: D3
    description: "A trip that connects Google to an account still ends on /account"
    verification:
      - kind: e2e
        ref: "src/frontend/user-app/e2e/google-ways-in.spec.ts#a password account connects Google and signs in with it"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/google-result-search.test.tsx"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every browser test that signs in waits for the page where the user really is"
    verification:
      - kind: e2e
        ref: "Every spec of e2e/ that signs in, on Chromium and WebKit; three WebKit cases passed when repeated alone"
        status: pass
    human_judgment: false

duration: 36min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 26: The page after a sign-in Summary

**Every sign-in, and every sign-up that signs in, ends on `/resumes` through one default target in `return-path.ts`, and every browser test waits for that page**

## Performance

- **Duration:** about 36 min, most of it browser runs
- **Started:** 2027-01-02T13:20:28Z
- **Completed:** 2027-01-02T13:56:00Z
- **Tasks:** 2
- **Files modified:** 20

## Accomplishments

- The default target is `/resumes`. All 37 refused values of the unit test and all nine of the guard test lead there.
- `/account`, `/library` and one resume stay return addresses, each proved in the guard test. A trip that connects Google still ends on `/account`; its cases in `google-result-search.test.tsx` are unchanged.
- `signIn` and `signUpWithGoogle` end on the list of the resumes: its address, its title and "Sign out" in the header. `goToAccount` goes on with the link of the header and sees the e-mail address there.
- Both README files say where a user arrives. The table of addresses in the root README names `/resumes` and `/resumes/{id}`.

## Task Commits

1. **Task 1: a sign-in with a password ends on the resumes** - `bc0fd85e` (feat)
2. **Task 2: every other spec that signs in, and the README files** - `08c5ee06` (test)

## Checks

| Check | Result |
|-------|--------|
| Changed component tests before the change of the code | 54 failed, as they had to |
| Component tests of `src/app` and `src/features/account` | 1264 of 1265; the one failure was a test the plan had missed, see the deviation. Its file passed after the change, 6 of 6 |
| Whole component suite after the last edit | 4161 of 4161 |
| Type check, ESLint on `src/app` and `e2e`, Prettier on `docs src e2e`, duplication (0 clones) | pass |
| `session.spec.ts`, Chromium and WebKit | 18 of 18 |
| The ten specs of Task 2, Chromium and WebKit, four workers | 173 of 174 |
| The eleven other library specs that sign in, Chromium and WebKit, four workers | 140 of 142 |
| The three cases that failed, alone with one worker on WebKit | 3 of 3 |

The eleven other specs are `library-bullets`, `-contacts`, `-groups`, `-isolation`, `-jobs`, `-keyboard`, `-keyboard-sections`, `-narrow`, `-section-links`, `-sections` and `-wrong-field`. `app`, `language` and `foreign-origin-guard` sign nobody in and were not run.

**The three WebKit cases that ran into 30 s.** No limit was raised and no test was changed for them.

| Case | With four workers | Alone | What the trace shows |
|------|-------------------|-------|----------------------|
| `library-two-tabs`, "a contact that was changed in the other tab…" | 30.7 s | 8.0 s | Every step took 0.3 to 1.3 s and none stood still; the sign-in was over after 4 s, and the limit came during the check after the last save |
| `library-keyboard`, "Tab reads every item…" | 30.3 s | 12.8 s | 215 focus checks at an even pace, none longer than 0.2 s |
| `library-keyboard`, "each form of a stored item…" | 30.2 s | 11.5 s | 206 focus checks at an even pace, none longer than 0.3 s |

So the time went into many steps on a busy machine and not into one wait. The first case is a fourth long one beside the three that were known.

**What still names `/account` in `e2e/`**, each about the account page or a return address: `account.ts` (`expectAccountPage`), `google-keyboard`, `google-ways-in` and `keyboard` (open the account page by its address), `google-sign-in`, `google-start`, `password-reset` and `session` (the page and the return address to it), `library-profile` and `library-two-tabs` (the link of the header and "Back").

## Decisions Made

- The shared step also looks for "Sign out", so it proves a session and not only a page. The plan asked for that in `library.ts`; one step serves both files.
- Where a spec saw the e-mail address after a sign-in, it now sees it with `goToAccount`. Two sign-ins at the end of tests in `google-ways-in.spec.ts` prove only that the password works, and end with the check inside `signIn`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] One more component test waited for the account page after a sign-in**
- **Found during:** Task 1
- **Issue:** `src/app/fresh-after-return.test.tsx`, "the kept sign-in page moves on a user who signed in in the meantime", expected "Your account". The plan does not list the file.
- **Fix:** it expects "Your resumes". The plan allows this change for a test that waits for the page after a sign-in.
- **Files modified:** src/frontend/user-app/src/app/fresh-after-return.test.tsx
- **Verification:** 6 of 6 in the file, and the whole suite
- **Committed in:** `bc0fd85e`

---

**Total deviations:** 1 auto-fixed (1 blocking)
**Impact on plan:** none on the scope. `keyboard.spec.ts` is listed in the plan and needed no change: it opens every page by its address after the sign-in.

## Issues Encountered

- The comment of `src/features/account/google-sign-up-screen.tsx` (line 224) still says that the route moves the user to the account page. The file is not in the plan, so it stays; plan 25 can correct it.

## For the owner

- Row 98 of the questions asks for the page after a sign-in. The build takes the list of the resumes. Another page is one line in `return-path.ts` and one step of the browser tests.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plan 22: `expectResumesPage` waits for the address, the title and "Sign out", and not for the list. A test that needs the list waits for it by itself. The title has to stand on the page while the list is loading, or every sign-in of the browser tests waits for the list.
- Requests of the list start right after every sign-in once plan 22 is in. "the other browser is signed out after a change" in `google-ways-in.spec.ts` and "a reset ends the session of another browser" in `password-reset.spec.ts` need a browser that sends nothing while it waits, so the page must not ask again on a timer.
- RES-01 stays open in the requirements, because other plans of the phase declare it too.

## Self-Check: PASSED

- Both commits are in the history of the branch, and the modified files exist.
- The default target stands in one place of the code; no package was installed and the lock file is unchanged.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
