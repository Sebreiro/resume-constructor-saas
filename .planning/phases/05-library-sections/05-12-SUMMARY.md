---
phase: 05-library-sections
plan: 12
subsystem: ui
tags: [react, library, navigation, focus, scrolling, accessibility, playwright]

requires:
  - phase: 04-library-core
    provides: "The library page, its one open form or question, the guard against leaving and the focus between places"
  - phase: 05-library-sections
    provides: "Plan 10: TextPart and DatedTextFields; the translations of the links"
provides:
  - "librarySections: the one list of the sections, with the id, the kind and the key of the heading of each"
  - "SectionLinks, LibraryPart and showSection: the links, a section with its address, and the way to its heading"
  - "useSectionAddress: an address with a section, a typed section, Back and Forward, and a section that keeps its place"
  - "isFocusWith: the one question whether an answer may move focus or the view"
  - "sectionLinkStops in e2e/library.ts: the stops of the links for every walk with the Tab key"
  - "isOptional of FormattedTextField and TextPart"
affects: [05-library-sections, 06-composer]

actuals:
  tokens: 27155
  tasks: 3
  commits: 5
plan_head_before: 52ca5b99a13bad4997e6694cd8c150e0a32e7333
plan_head_after: 1577b7bf6fcd1db160d4fd20814fffa0f3bd8248

tech-stack:
  added: []
  patterns:
    - "Keyboard focus tells where the user is: an answer asks isFocusWith before it moves focus or the view"
    - "A link that has to act on a second press too wraps the click of the router and acts only when the router took it"

key-files:
  created:
    - src/frontend/user-app/src/features/library/library-sections.ts
    - src/frontend/user-app/src/features/library/library-part.tsx
    - src/frontend/user-app/src/features/library/section-links.tsx
    - src/frontend/user-app/src/features/library/section-links.module.css
    - src/frontend/user-app/src/features/library/section-links.test.tsx
    - src/frontend/user-app/src/features/library/use-section-address.ts
    - src/frontend/user-app/src/features/library/use-section-address.test.tsx
    - src/frontend/user-app/e2e/library-section-links.spec.ts
  modified:
    - src/frontend/user-app/src/features/library/library-screen.tsx
    - src/frontend/user-app/src/features/library/library-screen.module.css
    - src/frontend/user-app/src/features/library/library-screen.test.tsx
    - src/frontend/user-app/src/features/library/use-leaving-guard.ts
    - src/frontend/user-app/src/features/library/use-leaving-guard.test.tsx
    - src/frontend/user-app/src/features/library/use-library-focus.ts
    - src/frontend/user-app/src/features/library/use-item-save.ts
    - src/frontend/user-app/src/features/library/answer-in-sight.ts
    - src/frontend/user-app/src/features/library/item-form.tsx
    - src/frontend/user-app/src/features/library/delete-question.tsx
    - src/frontend/user-app/src/features/library/move-problem.tsx
    - src/frontend/user-app/src/features/library/contacts-part.test.tsx
    - src/frontend/user-app/src/features/library/delete-question.test.tsx
    - src/frontend/user-app/src/features/library/item-actions.test.tsx
    - src/frontend/user-app/src/features/library/text-part.tsx
    - src/frontend/user-app/src/features/library/dated-text.tsx
    - src/frontend/user-app/src/features/library/dated-text.test.tsx
    - src/frontend/user-app/src/shared/formatted-text/bare-editor.tsx
    - src/frontend/user-app/src/shared/formatted-text/bare-editor.test.tsx
    - src/frontend/user-app/src/shared/formatted-text/formatted-text-editor.tsx
    - src/frontend/user-app/src/shared/formatted-text/formatted-text-field.tsx
    - src/frontend/user-app/src/shared/formatted-text/formatted-text-field.test.tsx
    - src/frontend/user-app/src/shared/formatted-text/join-blocks.test.tsx
    - src/frontend/user-app/src/app/account-nav.tsx
    - src/frontend/user-app/src/app/account-nav.test.tsx
    - src/frontend/user-app/e2e/library.ts
    - src/frontend/user-app/e2e/library-keyboard.spec.ts
    - src/frontend/user-app/e2e/library-isolation.spec.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "Back and Forward need code of their own: both browsers scroll back to the old place after the router and can take focus from a button or a field"
  - "The page keeps the section with focus in its place itself, because WebKit does not, although it says it knows overflow-anchor"
  - "The page title takes focus after Try again or after a library left only when focus is nowhere, so a user in the header stays there"
  - "Focus on a button of the page that waits for the running save counts as still waiting, as an older test expects"
  - "The page is opened at a section once in a visit; the mark is kept by the history of the router, so another account does not follow it again"

patterns-established:
  - "A new section is one entry in librarySections and one in sectionContents of library-screen.tsx"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "A link brings its section to the top and takes focus there, also the second time, and closes nothing that is open"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/section-links.test.tsx"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/library-section-links.spec.ts (Chromium and WebKit)"
        status: pass
    human_judgment: false
  - id: D2
    description: "An address with a section opens the page there once; a typed one counts as a press; Back and Forward move no focus"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/use-section-address.test.tsx"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/library-section-links.spec.ts (Chromium and WebKit)"
        status: pass
    human_judgment: false
  - id: D3
    description: "A move inside the page is never held, and a move to another path still is while a form is changed"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/use-leaving-guard.test.tsx"
        status: pass
    human_judgment: false
  - id: D4
    description: "An answer of a save, a delete or a move leaves focus and the view where the user went"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/section-links.test.tsx"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/library-section-links.spec.ts (a save, Chromium and WebKit)"
        status: pass
    human_judgment: false
  - id: D5
    description: "'Library' in the header goes to the top and the title and leaves a changed form open"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/account-nav.test.tsx"
        status: pass
    human_judgment: false

duration: "about 1h; the start was not recorded"
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 12: The links to the sections Summary

**Links under the sentence of the library page lead to its sections, each section has an address, and neither a link nor
a late answer closes a form or takes the user away from where they are**

The requirements in the frontmatter are the ones this plan works for. None is finished by it, and nobody ticks them
before the end of the phase.

## Task Commits

1. **Task 1: the links to the sections** - `d7ab92b` (feat)
2. **Task 2: the address of a section, Back and Forward, "Library" in the header** - `11ec96c` (feat)
3. **Task 3: an answer leaves the user where the user is** - `538de1d` (feat)
4. **A race in a test of task 3** - `ed47d1f` (test)
5. **Extra: "required" follows the field of a formatted text** - `1577b7b` (fix)

## The rows of the contract and their tests

Component tests stand in `src/features/library/`, if no other folder is named. "Spec" is
`e2e/library-section-links.spec.ts`.

| Row of the design contract | Test |
|----------------------------|------|
| Place and gaps (8, 16, 32) | `library-screen.test.tsx`: the spacing of the page |
| Only with the library | `section-links.test.tsx`: not on the page while it loads and after a failed load |
| Named `nav` with a list; names by the keys of the headings; no mark | `section-links.test.tsx`: named navigation; each link has the text of its heading, en and es |
| Address is a real link | `section-links.test.tsx`: the `href` of each link |
| A press, and a second one | `section-links.test.tsx`: twice; spec: a second press |
| A press for another tab | `section-links.test.tsx`: a press with a key moves nothing here |
| 320 px | `section-links.test.tsx`: the links wrap, en and es; `library-narrow.spec.ts` |
| Order of the Tab key | `library-keyboard.spec.ts`; `section-links.test.tsx`: Tab goes on with the first control |
| A changed form is open | `section-links.test.tsx`; spec: a changed form stays open |
| An unchanged form or a question is open | `section-links.test.tsx`: a press leaves it open |
| A request runs | `section-links.test.tsx`: a save, a delete and a move, each with a good end and a failure; the header; spec: a save |
| The guard | `use-leaving-guard.test.tsx`: no move inside the page is held, the way out is; spec |
| Back and Forward | Spec: 'Back' and 'Forward'; `use-leaving-guard.test.tsx` |
| "Library" in the header | `src/app/account-nav.test.tsx`; spec. Both with a changed form; an open question is not tried |
| A typed section | Spec; `use-leaving-guard.test.tsx` |
| First showing in the visit, also after "Try again", and a user who went elsewhere | `use-section-address.test.tsx` |
| Another account | `use-section-address.test.tsx` |
| Unknown name after `#` | `use-section-address.test.tsx` |
| The tab is shown again | `use-section-address.test.tsx` |

## Proofs beside the tests

| Fault, put in alone and taken out again | Result |
|-----------------------------------------|--------|
| The guard as it was, without the paths | 2 failed |
| No address of a section (before the code of task 2) | 9 failed |
| The title takes focus from a user in the header | 1 failed |
| The header link as it was | 2 failed |
| No rule about focus (before the code of task 3) | 4 failed |
| "Required" always set (before the extra commit) | 2 failed |

The tests of `section-links.test.tsx` of task 1 were written before the code but run only after it, so most of them were
not seen failing. The guard row above covers the one about a changed form.

## Checks

| Check | Result |
|-------|--------|
| All component tests in Chromium, after the last edit of the code | 2996 passed, 123 files |
| `library-section-links`, `library-keyboard`, `library-isolation`, `library-narrow`, `keyboard`, Chromium and WebKit | 54 passed, before the extra commit |
| `library-section-links` five times in both browsers | 70 passed |
| `library-section-links` and `library-bullets`, Chromium and WebKit, after the extra commit | 26 passed |
| Type check, lint, translations, matrix, suppressions, file names, formatting | passed |
| Duplication | 0 clones |

Firefox does not start on this machine, so the new spec has not run there; CI runs it for the first time.

## Deviations from Plan

- **Back and Forward did not work by the router alone**, as the design contract had read in its source. In Chromium and
  WebKit the browser scrolled to the old place after the router, and it took focus from a button or a field. The page
  now sets `history.scrollRestoration` to `manual` while it is shown and gives focus back.
- **WebKit does not hold the view** when a form above closes or gets a message. `use-section-address.ts` keeps the
  section with focus in its place. It is not done for focus inside a form, which has its own rule.
- **An expectation in `contacts-part.test.tsx` changed its precision.** The plan wanted none changed. Four comparisons of
  the place of an open form or question compared rounded pixels. With the links above, the question stood at 284.2 before
  and 284.6 after, because the browser scrolls by whole pixels, and the two round differently. They now allow less than
  half a pixel. The spec allows less than one pixel for the 16 px.
- **Focus on a waiting button.** The contract says that focus stays wherever the user went. `use-open-part.test.tsx`
  expects that after a press on a button that is unavailable during the save, focus goes to the saved item. That file is
  not in the plan's list, so it was not changed, and the rule counts such a button as still waiting. To follow the
  contract to the letter, remove `isOnWaitingButton` and change the end of that test.
- **No axe check.** The repository has no axe package and none may be installed. The tests prove that the new navigation
  has a name.
- `use-item-save.test.tsx` is in the plan's list and did not have to change. The cases of a late answer stand in
  `section-links.test.tsx`.
- **Files outside the plan's list**, all for the extra commit: `text-part.tsx`, `dated-text.tsx`, `dated-text.test.tsx`, and in
  `src/shared/formatted-text/` `bare-editor.tsx`, `bare-editor.test.tsx`, `formatted-text-editor.tsx`,
  `formatted-text-field.tsx`, `formatted-text-field.test.tsx` and `join-blocks.test.tsx`. No expectation changed there.

## Notes for later plans

- **Plan 17:** a section is one entry in `librarySections` and one in `sectionContents` of `library-screen.tsx`; the type
  check asks for the second one. The stops of its link go into `sectionLinkStops` of `e2e/library.ts`. The low window of
  the new spec needs each tested section to be higher than 320 px.
- **Plans 18 to 20:** `TextPart` says "required" unless it gets `isOptional`. `DatedTextFields` sets it already, and a
  summary leaves it out.
- **Tests:** a test that lets a held answer go must first wait until the mock has the request (`libraryReads` or
  `sentLibraryRequests`). The busy form is shown earlier, and then the release finds nothing to let go.
- **Specs in WebKit:** after `focus()` by script, wait for the field to be in the window before the next step. WebKit
  scrolls to it a moment later.

## For the owner

Nothing.

## Self-Check: PASSED

The eight created files and the five commits are there.
