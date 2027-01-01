---
phase: 04-library-core
plan: 24
subsystem: ui
tags: [react, tanstack-query, library, forms, conflict, unsaved-text, account-isolation, accessibility, component-tests, e2e]

requires:
  - phase: 04-library-core
    provides: the save, the frame and the open part of every library form, readLibraryAside and showStoredLibrary (04-17), the texts of the problem codes (04-11), the account isolation of the page (04-15)
provides:
  - useItemSave with every ending of a refused or failed save, for any kind of item
  - ConflictBlock, the stored item and the two choices after a change in another tab
  - useLibraryPage, which holds a library back that has lost the item or the parent of the open form
  - headingNear, the heading that takes focus after something has left the page
  - itemFormCases and renderTypedForm, the shared cases of every form of the library
  - load.savedNotShown in the load block after a stored change that could not be read again
affects: [04-18, 04-19]

actuals:
  tokens: 32346
  tasks: 3
  commits: 6
plan_head_before: 8313bcfd49ef515ad95d0046c4ee8d884aa4f834
plan_head_after: c52c90a2fe00030fc542563a82fd6cd3ea5c83ba

tech-stack:
  added: []
  patterns:
    - "A refusal is explained inside the running request, so the form says Saving until it knows what the refusal means"
    - "A library without the item of the open form is held back by the page, not by the form"
    - "The test file of a form kind calls itemFormCases once for each of its forms"

key-files:
  created:
    - src/frontend/user-app/src/features/library/conflict-block.tsx
    - src/frontend/user-app/src/features/library/conflict-block.module.css
    - src/frontend/user-app/src/features/library/conflict-block.test.tsx
    - src/frontend/user-app/src/features/library/item-form-cases.tsx
    - src/frontend/user-app/src/features/library/use-item-save.test.tsx
    - src/frontend/user-app/src/features/library/use-library-page.ts
    - src/frontend/user-app/src/features/library/use-library-page.test.ts
  modified:
    - src/frontend/user-app/src/features/library/use-item-save.ts
    - src/frontend/user-app/src/features/library/item-form.tsx
    - src/frontend/user-app/src/features/library/profile-part.tsx
    - src/frontend/user-app/src/features/library/profile-part.test.tsx
    - src/frontend/user-app/src/features/library/library-screen.tsx
    - src/frontend/user-app/src/features/library/library-screen.module.css
    - src/frontend/user-app/src/features/library/library-screen.test.tsx
    - src/frontend/user-app/src/features/library/library-load.tsx
    - src/frontend/user-app/src/features/library/use-open-part.test.tsx
    - src/frontend/user-app/e2e/library.ts
    - src/frontend/user-app/e2e/library-profile.spec.ts
    - src/frontend/user-app/tsconfig.app.json
    - src/frontend/user-app/tsconfig.test.json
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "Save mine over it sends the version of the item in the conflict block, also when the page behind the form got a newer library meanwhile"
  - "The stored item equals the form when both give the same request members, so extra spaces are no conflict"
  - "A 404 asks the session first; only the same account, or a session that cannot be read, lets the form say that the item is gone"
  - "The text that something is gone wins over the text of a failed request, because Save cannot be tried again then"
  - "A stored change that could not be read says so until a library was read, also after a further failed try"

patterns-established:
  - "A kind of form writes no ending of its own: it gives useItemSave its item, its request and its stored text"

requirements-completed: [LIB-01, ACCT-07]

coverage:
  - id: D1
    description: "Two tabs that edit one profile never write over each other unseen: the second save shows both texts and the user picks"
    requirement: LIB-01
    verification:
      - kind: e2e
        ref: "e2e/library-profile.spec.ts#two tabs that edit one profile never go over each other unseen"
        status: pass
      - kind: unit
        ref: "src/features/library/conflict-block.test.tsx#Save mine over it, changed again: shows the newer text and never goes over one that was not shown"
        status: pass
      - kind: unit
        ref: "src/features/library/conflict-block.test.tsx#Save mine over it, a failed request: keeps the shown text, and the retry goes over that one only"
        status: pass
    human_judgment: false
  - id: D2
    description: "A save into the library of another account stores nothing, says nothing about the item and drops the page with the typed text"
    requirement: ACCT-07
    verification:
      - kind: e2e
        ref: "e2e/library-profile.spec.ts#a form of one account saves nothing into another one and leaves with its text"
        status: pass
      - kind: unit
        ref: "src/features/library/item-form-cases.tsx#not found, another account: the page drops and the typed text is gone"
        status: pass
    human_judgment: false
  - id: D3
    description: "A form whose item, job or role is gone keeps its place and its text until Cancel, and focus goes to the nearest heading that is left"
    requirement: LIB-01
    verification:
      - kind: unit
        ref: "src/features/library/use-item-save.test.tsx#a gone item stays in its place until Cancel, and leaves the page with the form in one step"
        status: pass
      - kind: unit
        ref: "src/features/library/use-item-save.test.tsx#a library read for another reason without what the open form needs waits for Cancel"
        status: pass
      - kind: unit
        ref: "src/features/library/use-library-page.test.ts#focus goes to the nearest heading that is left"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every failed save shows its text and can be tried again, and a stored change that cannot be read says that it is saved"
    requirement: LIB-01
    verification:
      - kind: unit
        ref: "src/features/library/use-item-save.test.tsx#shows a failed save with its text, and Save tries again"
        status: pass
      - kind: unit
        ref: "src/features/library/library-screen.test.tsx#shows that the change is saved when it cannot be read again, and no old row"
        status: pass
    human_judgment: false
  - id: D5
    description: "The longest messages wrap inside a form on a page of 320 pixels in both languages and move neither Save nor Cancel"
    requirement: LIB-01
    verification:
      - kind: unit
        ref: "src/features/library/use-item-save.test.tsx#the longest message wraps inside the form at 320 pixels and moves no button"
        status: pass
    human_judgment: false

duration: 60min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 24: The refused and failed endings of every library form Summary

**One save hook that shows both texts after a change in another tab, asks who is signed in before it calls an item gone,
and keeps every typed text until the user decides**

## Performance

- **Started:** 2027-01-01T14:47:15Z
- **Tasks:** 3
- **Files:** 21

## What was built

- **Changed in another tab.** After a `409` the form reads the library aside and shows the stored item beside the typed
  text, with "Use the saved text" and "Save mine over it". "Save" waits. The second choice sends the version of the item
  that is shown. A change after that one is refused again and shown again.
- **Gone, or another account.** After a `404` the session is asked first. Another account drops the page with the form.
  For the same account the form says that the item, or its job or role, is gone. The profile, a new contact and a new job
  can name nothing that is gone, so they show a failed request and "Save" works again.
- **Held back.** A library without the item or the parent of the open form is not put on the page while the form is open.
  "Cancel" reads the library, and the form and the item leave together.
- **Failures.** A full list, a full library and too many changes have their own texts. A stored change that cannot be
  read again shows `load.savedNotShown`, with the trace id line and "Try again".

## Task commits

1. Task 1 (tracer): `d91297b` feat. Its whole verify was green before the commit and passed again after it.
2. Task 2 (test first): `5f1f9c0` refactor, `6c25211` test, `1584388` feat.
3. Task 3 (test first): `4ae7964` test, `c52c90a` feat.

### RED and GREEN

- **Task 2, RED:** `RED_EVIDENCE_OK` for "a gone item cannot be saved". Semantic assessment: the form opened and was
  refused, and showed the text of a failed request where the test expects that the item is gone. The cases about a
  change in another tab passed at once, because Task 1 built that. The table of `headingNear` came with the GREEN
  commit, because its function did not exist before.
- **Task 3, RED:** `RED_EVIDENCE_OK` for "shows that the change is saved when it cannot be read again, and no old row".
  Semantic assessment: the load block showed the shared text of the failure. 8 of 16 tests failed. The four request
  kinds, the foreign field error, `gone.parent` at 320 px and the later load without a change passed at once: they fix
  behaviour that was there.
- **GREEN:** all pass after `1584388` and `c52c90a`.

## Checks

| Check | Result |
|-------|--------|
| `typecheck`, `check:translations`, `duplication`, `check:file-names` | pass |
| ESLint on `src/api`, `src/features/library`, `src/app` and the two e2e files | pass |
| Prettier on `docs`, `e2e` and `src/features/library` | pass |
| Whole component suite, once, after the last change | 97 files, 2335 tests pass |
| `e2e/library-profile.spec.ts`, Chromium and WebKit, after the last change | 8 pass |

Firefox does not start on this machine, so the spec did not run there.

## How the next kind of item uses each part

| Part | Use |
|------|-----|
| `requestOf(values)` | New and required. The members of the request, as the functions of `item-values.ts` build them. It is also called for values that failed the check, so it must not throw |
| `savedText(item)` | New and required. The stored item as its normal text, without its buttons: split the text of an item from its action row, as `ProfileValues` in `profile-part.tsx` |
| `settle()` | New, optional. Only for a field that holds something apart from the values |
| `part` | The hook reads from it alone what can be gone. An add must carry the id of its job or role; an add without an id counts as an add that depends on nothing |
| `find` | Gives the item for an edit and nothing for an add. Its item needs `version` |
| `useLibraryPage` | `LibraryParts` calls it. Parts read `page.library` and never the library of the query, or the form loses its place |
| `headingNear(before, now, part)` | The focus after a delete and after a move whose item is gone. It works for `delete` parts too. Each heading needs `id={page.focus.idOf(place)}`, `tabIndex={-1}` and a box as wide as its text |
| `itemFormCases(kind)` | One call at the top level of the test file for each form: `page`, `operation`, `library`, `open`, `field`, `typed`; `changed` for an edit; `gone` for an edit and for an add with a parent. Leave `gone` out for the profile, a new contact and a new job |
| The library mock | The cases need the operation of the kind in `LibraryOperationName`, as 04-17 says |

### Where a bullet differs

- `settle: () => handleRef.current?.settleLink() ?? true`. The field has to give the changed runs through `onChange`
  before `settleLink` returns; the hook reads the values right after it. The test proves this with a plain field, not
  with the editor.
- A typed link address is a change that the runs do not show. Keep what `onLinkTyped` says in the values, let `isSame`
  read it and leave it out of `requestOf`.
- `isSame` uses `haveSameText`, and `requestOf` gives canonical runs: the two are compared as JSON, so the members need
  one fixed order and no mix of left out and `null`.
- The editor takes its first text only once. The choice never changes the field, so nothing has to be set from outside.
- In the cases `field` is the editing area; the helper reads its text. Take a `savedText` without a bold word or a link,
  because it is looked up as the text of one element.
- `ItemForm` is 400 px wide, and the bullet form needs 560 px.

## Decisions made

- For a `404` the session is asked and the library is not, as the design contract and this plan say. The library is read
  at "Cancel", and another `libraryId` drops the page then.
- A failed save of an item that was deleted meanwhile ends in the gone text, because the read behind the form shows it.
- The held press of a form with a choice or a gone item says the same text again as a new alert, and focus goes to
  "Cancel".

## Deviations from Plan

**1. [Rule 3 - Blocking] Files outside the plan's list**

- `use-library-page.ts` and its test are new. The library has to be held back above the form, and the page of the tests
  needs the same hook. `LibraryParts` keeps one line of it.
- `library-load.tsx`: one optional member, `isChangeSaved`. The block writes the text, so `load.savedNotShown` can stand
  nowhere else.
- `library-screen.module.css`: the headings are as wide as their text, because they take focus now.
- `use-open-part.test.tsx`: its test form gives the two new required options, and its library holds its two items.

**2. [Rule 1 - Bug] A long text without a space broke the conflict block**

- The block took its wrapping from the part that showed the item. `conflict-block.module.css` sets it now. Commit
  `c52c90a`.

**3. Not changed from the list:** `library-mock-scenarios.ts`, `item-form.module.css` and `item-form.test.tsx`. The tests
of the frame's new states stand with their behaviour, in `conflict-block.test.tsx` and `use-item-save.test.tsx`.

**4. Added:** a browser test of two accounts on one browser, in `library-profile.spec.ts`. The component tests stand in
for the guard of the app; this one proves the guard, the server and the form together.

## Known limits for plans 18 and 19

- A failed read after "Cancel" of a gone item is proven on a test page with the real load block, and not on
  `LibraryScreen`: the profile can never be gone. Plan 18 can prove it there with a contact, with focus on the title.
- `showStoredLibrary` still takes `isWanted`, and its one caller answers `true` always. `library-calls.ts` is outside
  this plan; the parameter can go.
- What a user types while a save runs that then succeeds leaves with the form, as the contract has it.

There is no stub. Nothing was written to `.planning/WINDOWS.md`, because that file is shared.

## For the owner

Nothing to do.

## Self-Check: PASSED

The created files exist, and the commits `d91297b`, `5f1f9c0`, `6c25211`, `1584388`, `4ae7964` and `c52c90a` are on the
branch.
