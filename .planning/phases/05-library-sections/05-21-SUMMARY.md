---
phase: 05-library-sections
plan: 21
subsystem: testing
tags: [playwright, library, sections, keyboard, webkit, component-tests]

requires:
  - phase: 05-library-sections
    provides: "Plans 18, 19 and 20: the forms and the lists of the nine new kinds"
provides:
  - "Browser tests of every section on the real backend, in Chromium and in WebKit"
  - "library-content.ts: LibraryContent and openFilledLibrary with every kind of item"
  - "library-journey.ts: the walks of the keyboard tests and the stops of all sections"
  - "open-form.test.tsx: a kind whose form draws nothing fails"
  - "A fix for Safari: the button a closed form gives focus to stays in the window"
affects: [05-library-sections, 06-composer]

actuals:
  tokens: 35079
  tasks: 3
  commits: 8
plan_head_before: 88f5bb9ea678afcb76078cb3828b877645fa023e
plan_head_after: 5e42b97f998d5a5c6864db2d55068cef801fe513

tech-stack:
  added: []
  patterns:
    - "A keyboard test takes the stops of the page from stopsOfSections and names only the stops of its own items"
    - "A selection made with keys ends when the browser has told the page what is selected"

key-files:
  created:
    - src/frontend/user-app/e2e/library-content.ts
    - src/frontend/user-app/e2e/library-journey.ts
    - src/frontend/user-app/e2e/library-sections.spec.ts
    - src/frontend/user-app/e2e/library-groups.spec.ts
    - src/frontend/user-app/e2e/library-keyboard-sections.spec.ts
    - src/frontend/user-app/src/features/library/open-form.test.tsx
  modified:
    - src/frontend/user-app/src/features/library/use-section-address.ts
    - src/frontend/user-app/src/features/library/drawn-items.test.tsx
    - src/frontend/user-app/src/features/library/large-library.test.tsx
    - src/frontend/user-app/src/features/library/item-form-cases.tsx
    - src/frontend/user-app/src/features/library/section-cases.tsx
    - src/frontend/user-app/e2e/library.ts
    - src/frontend/user-app/e2e/library-bullets.spec.ts
    - src/frontend/user-app/e2e/library-isolation.spec.ts
    - src/frontend/user-app/e2e/library-keyboard.spec.ts
    - src/frontend/user-app/e2e/library-narrow.spec.ts
    - src/frontend/user-app/e2e/library-section-links.spec.ts
    - src/frontend/user-app/e2e/library-two-tabs.spec.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "A difference of one pixel between two readings of the place of a section counts as a scroll, because WebKit can move the page by that much between the two numbers"
  - "The walks of the keyboard tests stand in library-journey.ts, because two specs use them and library.ts is long enough"

patterns-established:
  - "The list of add buttons of the page stands once, in stopsOfSections, so a new section changes one place of the tests"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "Summaries, education, languages, projects and certifications: two are added, one is edited, moved and deleted, each read after a reload, with bold words and links"
    requirement: LIB-05
    verification:
      - kind: e2e
        ref: "e2e/library-sections.spec.ts, one test for each of the five sections"
        status: pass
    human_judgment: false
  - id: D2
    description: "A group takes three skills by Enter, the word and Enter; it is renamed and deleted with its skills"
    requirement: LIB-06
    verification:
      - kind: e2e
        ref: "e2e/library-groups.spec.ts#a group takes one skill after another, one is moved and one deleted, and the group goes with the rest"
        status: pass
    human_judgment: false
  - id: D3
    description: "An own section keeps two items with one title apart and stays when it is empty"
    requirement: LIB-11
    verification:
      - kind: e2e
        ref: "e2e/library-groups.spec.ts#an own section keeps two items with one title apart, and stays when its last item is deleted"
        status: pass
    human_judgment: false
  - id: D4
    description: "The next user of a browser sees no word of the first one, who filled every section"
    verification:
      - kind: e2e
        ref: "e2e/library-isolation.spec.ts, both tests"
        status: pass
    human_judgment: false
  - id: D5
    description: "The keyboard alone reaches every item in the order of the page and uses both forms of each new kind"
    verification:
      - kind: e2e
        ref: "e2e/library-keyboard.spec.ts and e2e/library-keyboard-sections.spec.ts"
        status: pass
    human_judgment: false
  - id: D6
    description: "With the longest texts of every kind nothing stands outside a window of 320 px, in both languages"
    verification:
      - kind: e2e
        ref: "e2e/library-narrow.spec.ts"
        status: pass
    human_judgment: false
  - id: D7
    description: "None of the thirteen kinds has a form that draws nothing"
    verification:
      - kind: integration
        ref: "src/features/library/open-form.test.tsx"
        status: pass
    human_judgment: false
  - id: D8
    description: "In Safari the button that a closed form gives focus to is in the window"
    verification:
      - kind: e2e
        ref: "e2e/library-section-links.spec.ts#a form that closes gives focus to a button above the window, and the page stays with it"
        status: pass
    human_judgment: false
  - id: D9
    description: "The look of the page with a few items of every section, and how quick it feels to add skills"
    verification: []
    human_judgment: true
    rationale: "Looks and feel are for the owner; see For the owner"

duration: 56min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 21: Browser tests of the nine sections Summary

**Every section of the library is used on the real backend in Chromium and WebKit, by keyboard, in a narrow window, by two
users and in two tabs. The work found and fixed one fault in Safari that took the focused button out of the window.**

The requirements above are copied from the plan. Their ticks wait for the end of the phase.

## Performance

- **Duration:** 56 min (06:51 to 07:47)
- **Tasks:** 3 of 3
- **Files:** 19 changed, 6 of them new

## Accomplishments

- Each of the nine new kinds is added, edited, moved, deleted and read again after a reload.
- The keyboard specs, red since the new add buttons came, are repaired. Their list of add buttons now stands in one place.
- The first user of the isolation test fills every section, and the test first proves that the page shows each of the
  texts it later looks for.
- A page that holds 2,000 skills opens a form in about 7 ms on this machine, against a limit of 2 s. With 2,000 bullets it
  is 18 to 21 ms.
- "Library" in the header with an open delete question has its test: the question stays, focus goes to the title, the page
  to its top, and nothing is asked.

## Task Commits

| Task | Commit | Subject |
|------|--------|---------|
| 1 | `35d0a62` | test: every kind has a form, draws only its own item and keeps focus |
| 1 | `0d73a71` | refactor: the filled library of the specs has a file of its own |
| 1 | `8a51a65` | test: every flat section is used from the first item to the last |
| 2 | `e648951` | test: groups, own sections, another user and two tabs |
| 3 | `ad18b3c` | fix: Safari keeps the button in sight that a closed form gives focus to |
| 3 | `ab13912` | test: the keyboard reads the whole library and uses each new form |
| 3 | `784f346` | test: the full library in a narrow window, and its nine links |
| 3 | `5e42b97` | docs: the README names the parts and the tests of the nine sections |

## What changed in the app

One line of `use-section-address.ts`, in `noteScroll`.

The page notes where the section with focus stands, and scrolls back when something above that section changes its height.
A scroll must not count as such a change. The note is made from two numbers, the place in the window and the scroll
position. When a form closed while the page was scrolled far down, WebKit moved the page by one pixel between the two
readings, so the note said 1084 instead of 1085. The scroll to the "Edit" button then looked like a change of height, and
the page was scrolled back. The button with focus stood 355 px above the window.

A difference of one pixel now counts as a scroll. The new test failed 3 of 3 times in WebKit before the fix and passed 3
of 3 in Chromium. It passes in both after the fix.

## A lost key in a test, and its cause

In the first run of `library-sections.spec.ts` one link was stored on "he talk" instead of "the talk". A browser tells the
page what is selected a moment after a key. The test pressed the next button before that, so the editor still knew the
selection without the last key. A probe with a log of these events lost the key once in 480 selections. `selectBack` now
ends after the browser's next picture, and the same probe lost none in 720. The helper waits for an event of the browser
and not for a fixed time. A person cannot press that fast, so the app is not changed.

## Decisions Made

- The one-pixel tolerance, for the reason above.
- The shared walks have a file of their own, `library-journey.ts`.
- The two lines that select the last words and open the link field are repeated in the component tests of education,
  summaries and the text part. They stay there: a shared helper would be longer than what it replaces.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The button with focus was scrolled out of the window in Safari**
- **Found during:** Task 3, in `library-keyboard.spec.ts` with the full library
- **Fix and test:** see "What changed in the app"
- **Files:** `use-section-address.ts` (outside the list of the plan), `library-section-links.spec.ts`
- **Commit:** `ad18b3c`

**2. [Rule 1 - Bug] The test helper pressed on before the browser had told the page what is selected**
- **Found during:** Task 1
- **Files:** `e2e/library.ts`
- **Commit:** `0d73a71`

### Differences from the words of the plan

- The first step, the removal of copied code, had nothing to do. It was done before this plan started, in `f59b1b9` and
  `88f5bb9`, and the check found 0 copies at the start. So this plan has no first commit with only that removal, and no
  form was touched for it.
- Five files outside the list of the plan changed besides the fix: `library-journey.ts` is new, `library-bullets.spec.ts`
  has another import because `openFilledLibrary` moved, and `drawn-items.test.tsx`, `item-form-cases.tsx` and
  `section-cases.tsx` changed on request of the run.
- `library-screen.test.tsx` was read again and needed no change.
- The broken form that the acceptance criterion asks for was tried with the kind **language**: its form drew nothing, and
  the case "language" of `open-form.test.tsx` failed. The form was put back.

## Checks

| Check | Result |
|-------|--------|
| `duplication` | 0 copies |
| `typecheck`, `lint`, `check:suppressions`, `check:file-names`, `check:translations`, `format:check`, `check:no-backend-calls`, `check:matrix` | each exit 0 |
| Whole component suite, Chromium | 137 files, 3,705 tests passed, 0 failed |
| The 12 library specs and `keyboard.spec.ts`, Chromium and WebKit, one run, no second tries | 184 passed, 0 failed |
| Component tests of contacts and skills in WebKit, before the shared cases were repaired | 132 passed, 9 failed |
| The same after the repair | 138 passed, 3 failed: see "Found, not fixed" |
| `drawn-items.test.tsx` with the memo taken out of `item-section.tsx`, tried once | 59 of 60 failed, as wanted; put back |

Not run here: Firefox, which does not start on this machine; CI runs it. The specs outside the library were not run,
because nothing they use changed.

## Found, not fixed

Three component tests of `contacts-part.test.tsx` fail in WebKit. CI runs the component tests in Chromium, where they pass.

- "a move that ends with offline…" and "a refused move whose read fails…": a broken connection of the mock reads as a
  failure of the server in WebKit.
- "scrolls the pressed button into view…": the lower edge of the button is at 500.0625 px in a window of 500 px, and the
  test compares without a tolerance.

## Known Stubs

None.

## Notes for plan 22, for Phase 6 and for the review

- **Plan 22 (documents):** the README of the app is up to date, with the steps for the next kind. The fix in Safari and
  the rule that a selection in a test waits for the browser are not in a document of their own.
- **Phase 6:** `openFilledLibrary` of `e2e/library-content.ts` makes a library with every kind of item for a test that
  starts from a full one. `stopsOfSections` holds the add buttons of the library page.
- **Code review:** look at `noteScroll` in `use-section-address.ts`. A real change of height of one pixel is now not
  undone, which nobody can see.

## For the owner

- Look at the library page with a few items of every section, in a wide and in a narrow window: the nine links under the
  title, the order of the sections, the cards of the skill groups and of the own sections.
- Say whether adding skills one after another feels quick enough: Enter, the word, Enter.

Nothing waits for this. A change of looks or of words can be made at any time.

## Self-Check: PASSED

- The six new files and the thirteen changed ones are in the eight commits.
- The eight commits are in the history of the branch.
- No server of this plan is left on the ports 5081, 5174 and 63432.
