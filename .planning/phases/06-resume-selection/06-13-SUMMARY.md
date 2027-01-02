---
phase: 06-resume-selection
plan: 13
subsystem: ui
tags: [react, library, loading, announcements, navigation, focus, shared-module, refactoring]

requires:
  - phase: 06-resume-selection
    provides: "src/shared/page-parts with the open part, the focus question and the cheap press (plan 07)"
provides:
  - "usePageLoad: the session and then the requests of any page as one load with one failure, and the check of the account"
  - "LoadBlock with the texts of its page, and AnnouncementRegion with the page's own rule for the presses that empty it"
  - "SectionLinks, useSectionAddress and showSection for any list of sections, also one that changes"
  - "useLeavingGuard for any type of place"
  - "The entries of src/shared/page-parts and src/shared/resume in the docs of the app"
affects: [06-14, 06-20, 06-22, 06-23]

actuals:
  tokens: 37500
  tasks: 3
  commits: 3
plan_head_before: 3e4010ff258440a63fcff0bfa0b4361dbefb4f0b
plan_head_after: 7c5f0df13ef540df00271f5f61987ed684ee6824

tech-stack:
  added: []
  patterns:
    - "A page hands over the options of its queries; the load sends them and types each answer by the key of its query"
    - "A request with enabled: false is neither sent nor waited for, so a page can need a request only sometimes"

key-files:
  created:
    - src/frontend/user-app/src/shared/page-parts/use-page-load.ts
    - src/frontend/user-app/src/shared/page-parts/use-page-load.test.tsx
    - src/frontend/user-app/src/shared/page-parts/load-block.tsx
    - src/frontend/user-app/src/shared/page-parts/load-block.module.css
    - src/frontend/user-app/src/shared/page-parts/load-block.test.tsx
    - src/frontend/user-app/src/shared/page-parts/section-links.test.tsx
    - src/frontend/user-app/src/shared/page-parts/use-section-address.test.tsx
    - src/frontend/user-app/src/shared/page-parts/use-leaving-guard.test.tsx
  modified:
    - src/frontend/user-app/src/shared/page-parts/index.ts
    - src/frontend/user-app/src/shared/page-parts/announcement-region.tsx
    - src/frontend/user-app/src/shared/page-parts/section-links.tsx
    - src/frontend/user-app/src/shared/page-parts/use-section-address.ts
    - src/frontend/user-app/src/shared/page-parts/use-leaving-guard.ts
    - src/frontend/user-app/src/features/library/library-screen.tsx
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/rule-matrix.md

key-decisions:
  - "usePageLoad has no isReady: a request counts while its enabled is not false, and the page is shown when every such request has its answer"
  - "The account is read from every answer, so two answers of two accounts are never shown together, also on a first load"
  - "The first request is the one a change is read back with: onSavedNotRead makes its answer old"
  - "isAnyButton, the rule of the library for its region, stands in library-screen.tsx"

patterns-established:
  - "A rule or a list that differs between pages is an argument of the shared part, and the page keeps it"

requirements-completed: [RES-01, RES-11]

coverage:
  - id: D1
    description: "The library page loads, announces, asks before leaving and follows its addresses as before"
    verification:
      - kind: automated_ui
        ref: "pnpm exec vitest run --project component (3904 passed; 3887 before the plan)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Any page drops everything of the first user when an answer names another account"
    requirement: RES-11
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/use-page-load.test.tsx#an answer of another account to $what drops everything and asks the session again"
        status: pass
    human_judgment: false
  - id: D3
    description: "One load block with the texts of its page, and Try again asks only what failed"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/load-block.test.tsx"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/use-page-load.test.tsx#'Try again' asks only what failed, and focus goes to the title"
        status: pass
    human_judgment: false
  - id: D4
    description: "The page says which presses empty the region"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/announcement-region.test.tsx"
        status: pass
    human_judgment: false
  - id: D5
    description: "Links and addresses work for any list, also one that the user changes"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/section-links.test.tsx"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/use-section-address.test.tsx"
        status: pass
    human_judgment: false
  - id: D6
    description: "A changed form at a place of any page is held"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/page-parts/use-leaving-guard.test.tsx"
        status: pass
    human_judgment: false

duration: 38min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 13: The load, the announcements, the links and the guard of any page Summary

**`src/shared/page-parts` now also loads a page with a check of the account, says how a change ended, links to its
sections, follows their addresses and guards its open form; the library page works through all five unchanged**

The requirements in the frontmatter are the ones this plan works for. None is finished by it: later plans of the phase
declare both, so neither is ticked.

## Performance

- **Duration:** 38 min
- **Completed:** 2027-01-02
- **Tasks:** 3
- **Files:** 28 paths, all in the list of the plan

## Accomplishments

- `usePageLoad` takes the options of the queries of a page. Two new pages can load, fail and announce without a hook of
  their own.
- A name in the address is compared with the list and used only after that. The list may change while the page is open.
- The docs of the app describe the whole module, also the parts of plan 07, and the module of the resume.

## Task Commits

1. **Task 1: the load, the block and the region** - `e62034d1` (refactor)
2. **Task 2: links to sections and their addresses** - `e88a04a9` (refactor)
3. **Task 3: the guard, and the docs** - `7c5f0df1` (refactor)

## The tests

| Older test | Calls before | Where they stand now | Calls after | New cases beside the moved part |
|------------|--------------|----------------------|-------------|---------------------------------|
| `announcement-region.test.tsx` | 4 | 3 in `src/shared/page-parts/`, 1 in `library-load.test.tsx` | 3 and 1 | 1 |
| `library-load.test.tsx` | 13 | 12 in the same file, 1 in `load-block.test.tsx` | 12 and 1 | 2 for the block, 6 for the load |
| `section-links.test.tsx` | 12 | `library-section-links.test.tsx` | 12 | 2 |
| `use-section-address.test.tsx` | 10 | `library-section-address.test.tsx`, not one line changed | 10 | 4 |
| `use-leaving-guard.test.tsx` | 11 | `library-leaving-guard.test.tsx`, not one line changed | 11 | 2 |

The new cases are 17, and 3887 and 17 are 3904. None was dropped. In `library-section-links.test.tsx` only the three
expected texts of `runningChanges` are patterns now. The one of the move is true with U+2068 and U+2069 around the name,
true without them, and false for "now 1 of 2" and for one sign alone.

| Check | Result |
|-------|--------|
| Whole component suite before the plan | 146 files, 3887 passed |
| Whole component suite after the last edit of code | 151 files, 3904 passed |
| `library-screen.test.tsx` and `drawn-items.test.tsx` | passed, neither changed |
| Type check, lint of both folders, Prettier on `docs` and `src` | passed |
| `pnpm run duplication` | 0 clones |
| `check:matrix`, `check:file-names`, `check:suppressions`, `check:translations` | passed |

Seen failing on purpose:

- With the check of the account taken out of `usePageLoad`, 4 cases fail: three of the new ones and "another library on
  the same page" of the library.
- With `shouldBlockFn` always false, the new case of the guard fails.

The browser tests were not run: another plan of the wave owns their ports.

## The racy test of the region

"neither a text nor the press that empties it draws the rest of the page again" waited with a poll for an empty region.
The region is empty for 100 ms only, because the second press announces the text again. With 200 ms after the second click
the test failed after five seconds: "expected 'Saved.' to be ''". It now reads the collected texts, `["", "Saved.", "",
"Saved."]`, as the second test of the file does, and passes with the same 200 ms in it.

## Decisions Made

- `answers` is a tuple in the order of `requests`. The type of each answer comes from the key that `queryOptions` makes. A
  request whose `enabled` the page sets itself can have no answer, and its type says so.
- `LoadBlock` gets what `usePageLoad` gives as `load`, and the two texts from the page. `savedText` is optional.
- `useSectionAddress` takes only the ids of the sections, so the library hands over `librarySections` itself.

## Deviations from Plan

- **No `isReady`.** The table of the choices names it as an argument of `usePageLoad`. What it would say follows from
  the requests: one with `enabled: false` does not count. So a page has one place for it, and the library would never
  have used the argument.
- **The row F-14 is shorter in two words.** The row is the widest of the table, and a longer one makes the formatter
  change 40 rows that other branches may edit. "the kind `problem` as the text of `failed`" is now "`problem` as
  `failed`", so one line changed.

## Issues Encountered

- **A second racy test, in a file this plan does not own.** In one run of the two folders, "two presses in one moment move
  the item once" of `contacts-part.test.tsx` failed with an empty list of requests. It expects that the request reached
  the mock within the fixed 100 ms of `waitForArrival`. Without that wait it fails with the same message, so the request
  was still on its way; the machine was busy with other builds. Three runs of that case alone and the three later runs of
  the folder or the suite passed. The repair is to poll until one request is there, and then to wait and see that no
  second one comes. The file was not changed.

## For the owner

Nothing.

## Next Phase Readiness

- Import from `@/shared/page-parts`: `usePageLoad`, `LoadBlock`, `AnnouncementRegion`, `useAnnouncement`, `SectionLinks`,
  `useSectionAddress`, `showSection`, `useLeavingGuard`, and the types `PageRequest`, `PageRequests`, `PageAnswer`,
  `PageAnswers`, `PageLoad`, `PageLoadOptions`, `PageLoading`, `LoadBlockProps`, `Announcement`,
  `AnnouncementRegionProps`, `PageSection`, `PageRoute`, `SectionLinksProps`, `SectionAddressOptions`.
- Plan 20: `SectionLinks` takes `sections` (`{ id, heading }`), `label` and `route` (`{ to, params }`). Each section needs
  an element with that id and `aria-labelledby` with the id of its heading, and the heading `tabIndex={-1}`.
  `emptiesOn` takes the pressed element, which can be a part of a button, so ask with `closest`.
- Plan 22: the list is the first request, because `onSavedNotRead` is about the first one. Give the library as
  `{ ...libraryQueryOptions(), enabled: isListEmpty }`. Read the list for `isListEmpty` from the cache with a query of the
  same key and `enabled: false` before the call, so both are known in the same drawing.
- Plan 23: `useSectionAddress` is called before `usePageLoad`, which takes its function as `openAtSection`, and its list
  comes from an answer. Read that answer in the same way before both. The list may be empty until then, and it has to be
  complete in the drawing in which the page is shown.
- Plan 23: a page whose first answer names no account never counts as saved and not read. Put the library first when the
  answer of a resume carries no id of the library.

## Self-Check: PASSED

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
