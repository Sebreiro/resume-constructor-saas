---
phase: 04-library-core
plan: 20
subsystem: testing
tags: [playwright, e2e, library, formatted-text, accessibility, keyboard, concurrency, isolation]

requires:
  - phase: 04-library-core
    provides: the whole library page with jobs, roles and bullets (04-19), the refusals of useItemSave, DeleteQuestion and useItemOrder (04-17, 04-18, 04-24), the formatted text field (04-07), the rule that drops user data (04-14)
provides:
  - browser proofs of the bullet editor, the keyboard journeys, the 320 px window, two tabs, two accounts and the end of a session
  - openFilledLibrary, which fills the library of a new account through the requests of the page
  - bulletField, selectBack, pressCommand and expectText, the steps of a formatted text in a browser test
  - a name for the add buttons inside a card that says which item they add to
affects: [phase-5, phase-7]

actuals:
  tokens: 25520
  tasks: 3
  commits: 6
plan_head_before: 4fd951e4b1a2511a053f243598d2c8fe9c770cc2
plan_head_after: ec6e3e16263808b16240efe902f8ea651c0fcb2c

tech-stack:
  added: []
  patterns:
    - "A browser test that does not prove how a library was typed starts with openFilledLibrary"
    - "A new account reaches its library with links of the header, because each load of the app is hundreds of requests"
    - "A keyboard test reads the focus ring and the place in the window at every stop, not the focused element alone"

key-files:
  created:
    - src/frontend/user-app/e2e/library-bullets.spec.ts
    - src/frontend/user-app/e2e/library-keyboard.spec.ts
    - src/frontend/user-app/e2e/library-narrow.spec.ts
    - src/frontend/user-app/e2e/library-two-tabs.spec.ts
  modified:
    - src/frontend/user-app/e2e/library.ts
    - src/frontend/user-app/e2e/library-isolation.spec.ts
    - src/frontend/user-app/e2e/library-jobs.spec.ts
    - src/frontend/user-app/e2e/library-profile.spec.ts
    - src/frontend/user-app/src/features/library/add-item.tsx
    - src/frontend/user-app/src/features/library/item-form.tsx
    - src/frontend/user-app/src/features/library/bullets-list.tsx
    - src/frontend/user-app/src/features/library/bullets-list.module.css
    - src/frontend/user-app/src/features/library/bullets-list.test.tsx
    - src/frontend/user-app/src/features/library/job-card.tsx
    - src/frontend/user-app/src/features/library/job-card.test.tsx
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The name of an add button inside a card is an aria-label with the item it adds to, not a hidden text"
  - "A paste is proved with a paste event that carries its data, so the clipboard of the machine is never touched"
  - "Tests that ran out of time got cheaper; no time limit was raised"

patterns-established:
  - "A state of the narrow window is opened in English and the language is changed while it is open"

requirements-completed: [LIB-01, LIB-03, LIB-04, ACCT-07]

coverage:
  - id: D1
    description: "A bullet with bold words and a link is written, undone, saved and read again as it was written"
    requirement: LIB-04
    verification:
      - kind: e2e
        ref: "e2e/library-bullets.spec.ts"
        status: pass
    human_judgment: false
  - id: D2
    description: "The whole library works with the keyboard alone, with the focus visible at every stop"
    requirement: LIB-03
    verification:
      - kind: e2e
        ref: "e2e/library-keyboard.spec.ts"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every state of a library with the longest texts fits a window of 320 px, in English and in Spanish"
    requirement: LIB-01
    verification:
      - kind: e2e
        ref: "e2e/library-narrow.spec.ts"
        status: pass
    human_judgment: false
  - id: D4
    description: "Two tabs never lose a text unseen"
    requirement: LIB-03
    verification:
      - kind: e2e
        ref: "e2e/library-two-tabs.spec.ts"
        status: pass
    human_judgment: false
  - id: D5
    description: "Nothing of one account reaches the library or the screen of another one"
    requirement: ACCT-07
    verification:
      - kind: e2e
        ref: "e2e/library-two-tabs.spec.ts#the form of a new job of one account saves nothing into the library of another one"
        status: pass
      - kind: e2e
        ref: "e2e/library-isolation.spec.ts"
        status: pass
    human_judgment: false
  - id: D6
    description: "All of it in Firefox"
    verification: []
    human_judgment: true
    rationale: "Firefox does not start on the machine of this run. CI runs it on the pull request."

duration: 65min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 20: The library in the browser Summary

**27 new browser tests on the real backend prove the bullet editor, the keyboard, a 320 px window, two tabs and two
accounts in Chromium and WebKit; two known gaps of the page were corrected, and the proofs found no further defect**

## Performance

- **Started:** 2027-01-01T19:18Z
- **Tasks:** 3
- **Files:** 16

## Task commits

1. **The two known gaps** - `c6a200e` (fix)
2. **A finding of the review in the isolation spec** - `06dd6f6` (test)
3. **Task 1: a bullet is written, saved and read again (tracer)** - `099d2e4` (test)
4. **Task 2: the keyboard alone, and 320 px** - `ee5bc9c` (test)
5. **Task 3: two tabs, two accounts, the end of a session** - `de59449` (test)
6. **Fewer loads of the app in the library specs** - `ec6e3e1` (test)

## Defects corrected

Both were known before this plan. Each has component tests that failed first (five cases).

| Defect | Correction |
|--------|------------|
| "Add a bullet" and "Add a role" had the same name for every role and job, so a list of buttons did not say which is which | The name also says the item: "Add a bullet Senior engineer". The prop of `AddItem` is now `ownerName`, a text, in the place of `ownerNameId`. Plan 19 describes the old prop in its steps for a new kind |
| The disc of the list stood beside the open form of a bullet | The item has no disc while its form is open, and the list keeps the role `list` |

**The new specs found no defect of the product.** Every failure on the way was a mistake of a test, or the load of the
machine (below).

## What is proved

- **The bullet editor:** bold by button and by key, a link, undo and redo, Enter, a reload; a paste of another page with
  an image, a colour and a wrong link; texts that look like code, an emoji, right-to-left text; Tab leaves the text; no
  style element in the page.
- **The keyboard:** four journeys, the tab order of the full page and of each form, and the place of focus after an add,
  a save, "Cancel", a delete and a move. Each stop is read by its role, its name, its ring and its place in the window.
  In the journeys that change something, a listener proves that no pointer touched the page.
- **320 px:** 13 states with the longest texts, each in both languages. Nothing stands outside the window and each button
  label takes one line. The check was seen red with the wrapping of texts taken out, and with a label that breaks.
- **Two tabs:** each row of the refusal table that two tabs can make, also a second change during a conflict and an item
  that is deleted during a conflict.
- **Two accounts:** the form of a new job, of a new bullet and of a stored bullet. The answer of the server for both
  libraries is the same, byte for byte, before and after.
- **The end of a session:** the typed text is in no element, field, storage, cookie, history entry or address, and the
  page has no database and no cache.

## The isolation test and the rule that drops user data

The review asked to see the isolation test turn red without `userDataRule`. **With the product as it is, it stays green.**
The library query keeps its answer for no time after its last reader (`gcTime: 0`), so that alone hides the old library.

| Kept answer (`gcTime`) | `userDataRule` | Test as it was | Test now |
|------------------------|----------------|----------------|----------|
| none, as shipped | on | passes | passes |
| none, as shipped | off | not run | passes |
| forever | on | not run | passes |
| forever | off | **passes** | **fails**, with six texts of the first user |

So the test now sees a leak, which it did not before, and it goes red when both layers are gone. The rule alone is proved
by `src/app/user-data-rule.test.tsx`. Both files were put back after the runs.

## Checks

| Check | Result |
|-------|--------|
| Component suite, whole, after the last change in `src` | 2589 passed, 110 files |
| `typecheck`, `check:translations`, `check:matrix`, `check:suppressions`, `check:file-names`, `duplication` | pass |
| ESLint over the app with no warning allowed, Prettier over the app | clean. After the last commit, which changes `e2e` only, both ran again on `e2e` |
| All library specs, Chromium and WebKit, on the final code | 82 passed, 5.3 min, 4 workers |

### The runs of all library specs

| Run | Workers | Result |
|-----|---------|--------|
| 1, before `ec6e3e1` | 8 (the default here) | 77 passed, 5 failed, all WebKit, all at the limit of 30 s |
| 2, with the code of `ec6e3e1` | 8 | 72 passed, 10 failed, all WebKit, all at the limit |
| 3, the same code | 4 | 80 passed, 2 failed, both WebKit, both at the limit |
| 4, the same code | 4 | 82 passed |

**Cause, read from the traces:** the browsers got too little processor time. No request to the API was without an answer.
The server answered within 0.3 s, and the slowest request took 3 s because its body was read late. One load of the app
took 2 to 8 s, and up to 16 s in run 3. Another project ran its own tests on the machine; it was there in every sample of
run 3. Both failures of run 3 fell in stretches of 100 % load while one worker of this run was left.

Run 1 and 2 had no record of the load, so for them the other project is likely and not proved. **With 8 workers all
library specs have not passed together here.** CI gives each browser a job of its own.

### Time of each spec, run 4

| Spec | Tests | Chromium, sum and longest | WebKit, sum and longest |
|------|-------|---------------------------|-------------------------|
| library-bullets | 4 | 26 s, 9.8 s | 40 s, 13.7 s |
| library-keyboard | 7 | 51 s, 9.8 s | 91 s, 21.6 s |
| library-narrow | 1 | 9.9 s | 12.8 s |
| library-two-tabs | 15 | 90 s, 8.5 s | 184 s, 22 s |
| library-isolation | 2 | 20 s, 10.3 s | 31 s, 16.1 s |
| library-profile | 4 | 25 s, 8.2 s | 41 s, 14.5 s |
| library-jobs | 5 | 36 s, 9 s | 54 s, 11.3 s |
| library-contacts | 3 | 18 s, 6.3 s | 26 s, 10 s |

Measured once in Chromium and not kept as a test: a library with 200 bullets opens in about 1.0 s, one with a single
bullet in about 0.77 s. The form of a bullet opens in 312 ms with 200 bullets and in 50 ms with one.

## The WebKit failure with "Sending…"

It was not seen. One WebKit test did run out of its 30 s in the set-up, and its trace was read before another run. The
same full load of the app took 0.8 s, 2.3 s and then 21.4 s in that one test. Every request had its answer, and the server
began most answers within 2 ms. This is the same lack of processor time. It can explain a slow sign-in, but a request that
hangs for 30 s is not ruled out. If it comes back: look in the trace for a request to `/api/` without an answer, and for
the length of the page loads before it.

## Deviations from Plan

1. **[Review] The isolation spec.** Changed on request of the review: the watcher stays in the open page, the sign-in loads
   nothing anew, and the job comes from the shared step.
2. **[Rule 3] Files outside the list of the plan:** `e2e/library-jobs.spec.ts` and `e2e/library-profile.spec.ts` use steps
   and texts that moved to `e2e/library.ts`.
3. **[Rule 1] The specs were too expensive.** Each test loaded the app four times before it began. Two of these loads are
   now links of the header. No limit was raised and no expectation was dropped. In the two-tab test of a bullet only the
   other tab is loaded again, because that proves what is stored.
4. **Test data corrected.** Words typed after a bold last word are bold, as in any editor. The stored bullet of the two-tab
   spec now has plain words after its bold one.

## What is not proved

- A paste with the key from a real clipboard. The paste is an event that carries its data.
- Rows of the refusal table that two tabs cannot make at will: an edit or a delete refused with `409` whose item is gone in
  the read right after it, a session that names the same account after all, and a read that fails after a refusal. They
  are the subject of component tests.
- The words of the question of the browser before a reload belong to the browser. The test proves that it asks, once for
  each reload.
- A screen reader was not used. Names, roles and live texts are read from the page.

## Firefox: what only CI can prove

Firefox does not start on this machine, so nothing here is claimed for it.

| Test | Look here first if it fails |
|------|-----------------------------|
| bullets: bold words and a link | `selectBack` (End and Shift+ArrowLeft), then undo after "select all" and Delete |
| bullets: a paste of another page | Whether the event keeps the `clipboardData` set on it. Then the product, not the test: the schema of the editor |
| bullets: texts that look like code | The emoji of several characters and the right-to-left text as `keyboard.type` sends them |
| bullets: Tab leaves the text, no style element | `<style data-tiptap-style>` in the page |
| keyboard: a job with its first role | The closed select of the month with ArrowDown |
| keyboard: a bullet with a bold word and a link | `selectBack`; focus back in the text after "Set the link" |
| keyboard: a bullet is moved twice | Focus on a button that moves in the document |
| keyboard: a contact is deleted | The ring of the question, which is a group that gets focus from the app |
| keyboard: the full page, each form, a changed item | Whether Tab stops on links (`tabReachesLinks`), and the text of the ring (`outlineWidth`) |
| narrow: every state | The 0.5 px of tolerance in `readMisfits`; the height of a line in `hasOneLine` |
| two tabs: a contact, a bullet, the same change, a deleted item, a deleted parent | The cursor at the end of the text when the form opens |
| two tabs: a delete, a move, the only role, the first profile, a list with items of both | Nothing special to Firefox is known |
| two tabs: three forms of two accounts | The shared cookie of two tabs after the sign-in |
| two tabs: the end of a session | `indexedDB.databases()` and `caches.keys()` |
| two tabs: a changed form holds a link, Back and a reload | The question before a reload: Firefox asks only after a person used the page |
| isolation: the next user | The observer that is put into the open page |

## Notes for later plans

- Full end-to-end runs on this machine: use `--workers=4` or fewer while other work runs.
- Phase 7: a paste with a `style` or an `onerror` attribute makes two entries in the console of Chromium once the page has
  a content policy. Nothing runs. This comes from the research of this phase.

## Known Stubs

None.

## For the owner

Nothing to do. Firefox is proved by CI on the pull request.

## Self-Check: PASSED

The four new specs exist, the six commits are on the branch, and the working tree was clean before this file.
