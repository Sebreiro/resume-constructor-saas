---
phase: 04-library-core
plan: 18
subsystem: ui
tags: [react, tanstack-query, library, contacts, reorder, delete, focus, account-isolation, accessibility, component-tests, e2e]

requires:
  - phase: 04-library-core
    provides: the save with every refused and failed ending, the page that holds a library back, headingNear, itemFormCases (04-24), the contact routes and the texts (04-11), the contact fields and checks (04-14)
provides:
  - the contacts of the library, added, edited, moved and deleted in place
  - ItemActions, the action row of any item
  - useItemOrder, useListMoves and MoveProblem, the move of an item in any list
  - DeleteQuestion and useItemDelete, the question before a delete and its endings for any item
  - readStoredLibrary, and the calls of the contacts in the api module
  - LibraryTestPage and renderWithLibrary for the component tests of the next kinds
affects: [04-19]

actuals:
  tokens: 55952
  tasks: 3
  commits: 6
plan_head_before: 28c4fc06d33aa28498421f06c479984fc45e114d
plan_head_after: 14e15ff58ef07e1d84c4fe2b995b2f8a195fd9d7

tech-stack:
  added: []
  patterns:
    - "A pressed order is held over the cache by the page; the cache never gets a guessed order"
    - "The call of a move sends only, and the move reads the library itself; the call of a delete reads it again"
    - "A question leaves with its item, a form holds its item on the page"
    - "The shared parts get finished texts and never name a kind of item"

key-files:
  created:
    - src/frontend/user-app/src/features/library/contacts-part.tsx
    - src/frontend/user-app/src/features/library/contact-item.tsx
    - src/frontend/user-app/src/features/library/contact-kinds.ts
    - src/frontend/user-app/src/features/library/item-actions.tsx
    - src/frontend/user-app/src/features/library/item-actions.module.css
    - src/frontend/user-app/src/features/library/item-card.module.css
    - src/frontend/user-app/src/features/library/use-item-order.ts
    - src/frontend/user-app/src/features/library/use-list-moves.ts
    - src/frontend/user-app/src/features/library/move-problem.tsx
    - src/frontend/user-app/src/features/library/keep-form-in-place.ts
    - src/frontend/user-app/src/features/library/delete-question.tsx
    - src/frontend/user-app/src/features/library/delete-question.module.css
    - src/frontend/user-app/src/features/library/use-item-delete.ts
    - src/frontend/user-app/src/features/library/library-rows.ts
    - src/frontend/user-app/src/features/library/library-test-page.tsx
    - src/frontend/user-app/e2e/library-contacts.spec.ts
    - src/frontend/user-app/e2e/library-isolation.spec.ts
  modified:
    - src/frontend/user-app/src/api/library-calls.ts
    - src/frontend/user-app/src/api/library-mock-scenarios.ts
    - src/frontend/user-app/src/api/library-query.ts
    - src/frontend/user-app/src/features/library/use-library-focus.ts
    - src/frontend/user-app/src/features/library/use-library-page.ts
    - src/frontend/user-app/src/features/library/use-item-save.ts
    - src/frontend/user-app/src/features/library/library-screen.tsx
    - src/frontend/user-app/src/features/library/profile-part.tsx
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The moves belong to the page and not to a list, because a move can outlive its list"
  - "The red button always sends the version the page shows, so a changed item is never deleted unseen"
  - "A refusal that names the item reads the library before anything is said: gone in the same library counts as deleted, another library says nothing"
  - "A second press on Delete puts focus on the open question and does not close it"
  - "A question whose item is gone moves focus to the heading only when focus was in the question"

patterns-established:
  - "A kind of item passes its own texts, its call and its place to the three shared parts and writes no ending of its own"

requirements-completed: [LIB-01, ACCT-07]

coverage:
  - id: D1
    description: "A user adds, edits, moves and deletes contacts, and reads the same list in the same order after a reload"
    requirement: LIB-01
    verification:
      - kind: e2e
        ref: "e2e/library-contacts.spec.ts#a user adds a contact of each kind, edits one, and reads them after a reload"
        status: pass
      - kind: e2e
        ref: "e2e/library-contacts.spec.ts#a user moves a contact twice with the keyboard, and reads the order after a reload"
        status: pass
      - kind: e2e
        ref: "e2e/library-contacts.spec.ts#a user deletes a contact with the keyboard, and it stays away after a reload"
        status: pass
    human_judgment: false
  - id: D2
    description: "A refused move, a move without an answer and a list changed elsewhere end as the design contract says, with focus on the pressed button"
    requirement: LIB-01
    verification:
      - kind: unit
        ref: "src/features/library/contacts-part.test.tsx"
        status: pass
      - kind: unit
        ref: "src/features/library/use-item-order.test.tsx"
        status: pass
    human_judgment: false
  - id: D3
    description: "The question before a delete takes focus, survives a double press, shows a changed item again, and takes a gone item as deleted"
    requirement: LIB-01
    verification:
      - kind: unit
        ref: "src/features/library/delete-question.test.tsx"
        status: pass
      - kind: unit
        ref: "src/features/library/use-item-delete.test.tsx"
        status: pass
    human_judgment: false
  - id: D4
    description: "A second user of the same browser sees an empty library and no text of the first one, also in a page that stayed open"
    requirement: ACCT-07
    verification:
      - kind: e2e
        ref: "e2e/library-isolation.spec.ts#the next user of a browser sees an empty library and no word of the one before"
        status: pass
      - kind: e2e
        ref: "e2e/library-isolation.spec.ts#after another user signed in, a page that is still open shows the library of the new one only"
        status: pass
    human_judgment: false

duration: 103min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 18: The contacts of the library Summary

**The first list of the library, with a move by two buttons and a question before a delete that any later kind of item
uses with its own texts**

## Performance

- **Started:** 2027-01-01T15:49:23Z
- **Tasks:** 3
- **Files:** 46

## What was built

- **Contacts.** A list with the kind, the value and four actions for each contact, and its form in place. "Save" on the
  empty form shows what is missing. A value is a link only when its kind is a link and `isSafeWebLink` allows the
  address; everything else is plain text.
- **Moves.** The new order is on the page at once and the move buttons of that list wait. A refused or failed move puts
  the stored order back in the same step as its text. After a move without an answer the library is read again. Focus
  stays on the pressed button, and an open form or question does not move on the screen.
- **Delete.** The question opens under the item and takes focus. A changed item is shown as it is now and asked about
  once more. An item that is gone already ends as deleted. Every failure keeps the question, and the red button is the
  retry.
- **Two accounts.** The next user of a browser sees three empty texts and no word of the one before.
- `showStoredLibrary` has no `isWanted` any more.

## Task commits

1. Task 1 (tracer): `f3bd0b7` feat.
2. Task 2 (test first): `c2f561a` test, `75e5b6a` feat.
3. Task 3 (test first): `0cd5027` test, `ae45687` feat.
4. After the duplication check: `14e15ff` refactor.

### RED and GREEN

- **Task 2, RED:** `RED_EVIDENCE_OK`. 29 of 57 tests failed, because the move buttons were missing.
- **Task 3, RED:** `RED_EVIDENCE_OK`. All 22 tests of `delete-question.test.tsx` failed. In the first run they failed on
  a click that timed out; the helper now asserts that the button is there, and the evidence is from that run.
- **Written with the implementation and never seen red:** `use-item-delete.test.tsx`, the test of `useDeleteContact`, the
  two tests of a move beside an open question, and the browser tests. A test file that imports a missing module fails on
  the import, which is no evidence.
- **The watcher of the isolation test** was proven once by signing in as the first user again: it then listed the texts
  of that user and the test failed.

## Checks

| Check | Result |
|-------|--------|
| `typecheck`, `check:translations`, `check:file-names` | pass |
| `duplication` | 9 clones at first, 0 after `14e15ff` |
| ESLint on `src/api`, `src/features/library` and `e2e`; Prettier on the whole app | pass |
| Whole component suite, after the refactor | 103 files, 2452 tests pass |
| `src/features/library` once more, after a last change of one type in the test helper | 515 pass |
| The contacts, isolation and profile specs, Chromium and WebKit, on the last code | 18 pass |

Firefox does not start on this machine, so the specs did not run there. Earlier browser runs of tasks 1 and 2 lost one or
two WebKit tests to timeouts while other programs used the whole processor; the same tests pass on a calm machine.

## How the next kind of item uses each part

| Part | Use |
|------|-----|
| `ItemActions` | `page`, `item` (`{kind, id}`), `nameId` (the id of the element that shows the name), `moves={movesOf(item)}`, `canDelete`. Leave `canDelete` out for an item without "Delete", such as the only role of a job |
| `useItemOrder` | `page`, `list` (the place of the add button; a role or a bullet adds the id of its job or role), `items` from `page.library`, `send(ids)`, `announcementOf(item, position, total)`. Draw its `items` and not the stored ones |
| The call of a move | `sentCall(() => get…MutationOptions<Error>())` in `library-calls.ts`. It must not read the library |
| `MoveProblem` | One last in each item with `{spot: "edit", kind, id}`, and one under each heading that can be left, with the place of that heading. `LibraryPart` has the one of a whole part already |
| `DeleteQuestion` | Under the text and the action row, while `openPart.part` is the `delete` place of the item: `page`, `part`, `version`, `question` (finished, with the name), `confirm`, `remove(version)` |
| The call of a delete | `libraryCall(() => get…MutationOptions<Error>())`. It reads the library again |
| `isOnlyRole` | **A role must pass it** (`roles.length === 1`). Without it the red button stays unavailable after `LastRole`, also when the job has another role by then |
| `library-rows.ts` | `isIn` and the headings know jobs, roles and bullets. A kind of the next phase has to be added there |
| The library mock | Add the operations of the kind to `LibraryOperationName` |
| `LibraryTestPage`, `renderWithLibrary` | A page for a kind the real page does not show yet, and the render for a signed-in user |
| `item-card.module.css` | The card, the row, the label and the value of an item |

## Decisions made

- The list of a move is named by the place of its add button, so two lists of roles never share their state.
- Moves of two lists can run side by side; within one list the buttons wait.
- "Keep it" gives focus to "Delete", or to "Edit" when the item has no "Delete" by then.
- The isolation test adds its job through the API, because the page has no form for a job yet.

## Deviations from Plan

**1. [Rule 3 - Blocking] Files outside the plan's list**

- `use-list-moves.ts`, `library-rows.ts` with its test (the test of `use-library-page.ts` under a new name),
  `use-library-focus.ts`, `use-library-page.ts` and `use-item-save.ts`: the state of the moves and the places of focus
  belong to the page.
- `library-query.ts`: `structuralSharing` is off, so a read that brings the same library can be told from no read.
- `item-form.tsx`: a button without an action is unavailable. `contact-fields.tsx` and `item-values.ts`: the kinds of a
  contact come from the contract, and their names stand in `contact-kinds.ts`.
- `profile-part.tsx` uses the action row and the shared card. `profile-part.module.css` is now `item-card.module.css`.
- `e2e/account.ts`: a stop of focus can be a `group`. `e2e/library-profile.spec.ts` uses the shared `openNewLibrary`.

**2. [Rule 1 - Bug] `item-form-cases.tsx` left a save running after its test**

- Its read was counted in the next test, which failed in 3 of 4 full runs. The case unmounts its page now. Commit
  `75e5b6a`.

**3. [Rule 1 - Bug] Two test rows named Spanish and ran in English**

- They came with task 1 and never switched the language. Fixed in `c2f561a`.

**4. [Rule 1 - Bug] The duplication check failed**

- 9 repeats, in the files of this plan and two older tests. `14e15ff` gives each one home: `OpenItemProps`,
  `MovableList` and `library-test-page.tsx`, which both TypeScript configurations name. `conflict-block.test.tsx` uses
  the new helper.

**5. Not changed from the list:** `use-open-part.test.tsx`. A question that closes is tested through the real page, in
`delete-question.test.tsx`.

## Known limits

- A component run of `src/features/library` prints one `http proxy error: /api/library` line: one request reaches the dev
  server and not the mock. No test fails from it. It also comes with only the test files that are older than this plan,
  and no single file causes it alone. It was not checked on the code before this plan, and its cause is not known.
- `LastRole` is proven on a test page, because the real page shows no role yet.

There is no stub. Nothing was written to `.planning/WINDOWS.md`, because that file is shared.

## For the owner

Nothing to do.

## Self-Check: PASSED

The created files exist, and the commits `f3bd0b7`, `c2f561a`, `75e5b6a`, `0cd5027`, `ae45687` and `14e15ff` are on the
branch.
