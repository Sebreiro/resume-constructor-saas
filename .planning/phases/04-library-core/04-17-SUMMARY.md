---
phase: 04-library-core
plan: 17
subsystem: ui
tags: [react, tanstack-query, tanstack-router, library, forms, unsaved-text, accessibility, component-tests, e2e]

requires:
  - phase: 04-library-core
    provides: the page /library with its load block and the account isolation (04-15), the field groups, checks and texts of the library forms (04-11), the route PUT /api/library/profile (04-13)
provides:
  - A user adds, edits and reads the profile in place on /library
  - useItemSave, ItemForm and PageButton, the save, the frame and the button for any kind of item
  - useOpenPart, the one open form or question, with the one function that answers a press elsewhere
  - useLeavingGuard, which holds links, Back and an unload while the open form is changed
  - useLibraryFocus and useAnnouncement, the focus and the announcement region of the page
  - useSaveProfile, LibraryChange, readLibraryAside and showStoredLibrary in the api module
  - the library mock with answers for changing calls, and sentLibraryRequests
  - e2e/library.ts with openLibrary, partOf, itemNamed and saveForm
affects: [04-18, 04-19, 04-24]

actuals:
  tokens: 34267
  tasks: 2
  commits: 3
plan_head_before: 94af9118a9e87ea0f313dc33a8f66ca2081492a8
plan_head_after: 994b9d7c4ecf410d1c086d0dc5ed8aed0381df90

tech-stack:
  added: []
  patterns:
    - "A change of the library answers saved, or savedNotRead; it rejects only when the server did not store it"
    - "Every button of the library page outside the open form is a PageButton, so every press goes through openPart.press"
    - "A place that takes focus is named by spot, kind and id, and the open part has the name of the button that opened it"

key-files:
  created:
    - src/frontend/user-app/src/api/sent-once.ts
    - src/frontend/user-app/src/api/library-calls.ts
    - src/frontend/user-app/src/api/library-calls.test.tsx
    - src/frontend/user-app/src/features/library/profile-part.tsx
    - src/frontend/user-app/src/features/library/profile-part.module.css
    - src/frontend/user-app/src/features/library/profile-part.test.tsx
    - src/frontend/user-app/src/features/library/item-form.tsx
    - src/frontend/user-app/src/features/library/item-form.module.css
    - src/frontend/user-app/src/features/library/item-form.test.tsx
    - src/frontend/user-app/src/features/library/use-item-save.ts
    - src/frontend/user-app/src/features/library/use-open-part.ts
    - src/frontend/user-app/src/features/library/use-open-part.test.tsx
    - src/frontend/user-app/src/features/library/use-library-focus.ts
    - src/frontend/user-app/src/features/library/use-leaving-guard.ts
    - src/frontend/user-app/src/features/library/use-leaving-guard.test.tsx
    - src/frontend/user-app/src/features/library/announcement-region.tsx
    - src/frontend/user-app/src/features/library/announcement-region.test.tsx
    - src/frontend/user-app/e2e/library.ts
    - src/frontend/user-app/e2e/library-profile.spec.ts
  modified:
    - src/frontend/user-app/src/api/account-calls.ts
    - src/frontend/user-app/src/api/index.ts
    - src/frontend/user-app/src/api/library-mock-scenarios.ts
    - src/frontend/user-app/src/api/library-mock-scenarios.test.ts
    - src/frontend/user-app/src/features/library/library-screen.tsx
    - src/frontend/user-app/src/features/library/library-screen.test.tsx
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "A form is changed when a field differs from what it held when it opened, compared as typed; an unchanged form, an empty new one too, closes on Save and sends nothing"
  - "The open form tells the page through a ref whether it is changed, so the guard asks at the moment of the press and never holds an old answer"
  - "After a failed save the library is read aside and put on the page only when it arrived, so a failed read cannot drop the form"
  - "An answer with another libraryId drops all user data, asks the session again and only then loads a library"
  - "The announcement region is a polite live region without role=status, because a listed test outside this plan expects one status element while the page loads"

patterns-established:
  - "A form of a new kind passes its fields, find, valuesOf, isSame, check, errorText, save and savedPlace to useItemSave and writes no ending of its own"

requirements-completed: [LIB-01, ACCT-07]

coverage:
  - id: D1
    description: "A user adds a profile with a name in another script and an emoji, edits it in place, and reads it after a reload"
    requirement: LIB-01
    verification:
      - kind: e2e
        ref: "e2e/library-profile.spec.ts#a new user adds a profile, edits it, and reads it after a reload"
        status: pass
    human_judgment: false
  - id: D2
    description: "No refused, failed or late save and no second read of the library takes a typed text away"
    requirement: LIB-01
    verification:
      - kind: unit
        ref: "src/features/library/profile-part.test.tsx#keeps the typed text after any other refusal and shows a failed request with its trace id"
        status: pass
      - kind: unit
        ref: "src/features/library/profile-part.test.tsx#keeps what was typed while the save ran when its answer $late arrives late"
        status: pass
      - kind: unit
        ref: "src/features/library/profile-part.test.tsx#keeps the typed text and the version of the form when the library is asked again"
        status: pass
    human_judgment: false
  - id: D3
    description: "A press elsewhere, a link, Back and an unload are held while the open form is changed, and sign-out never is"
    requirement: LIB-01
    verification:
      - kind: e2e
        ref: "e2e/library-profile.spec.ts#a changed form holds the link to the account page and the Back of the browser"
        status: pass
      - kind: unit
        ref: "src/features/library/use-open-part.test.tsx#a press elsewhere on a changed form does nothing but say so, and says it again for a second press"
        status: pass
      - kind: unit
        ref: "src/features/library/use-leaving-guard.test.tsx#signs out with a changed form open, and holds nothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "The library of another account after a save, or a session of another account, drops the form and everything of the first account"
    requirement: ACCT-07
    verification:
      - kind: unit
        ref: "src/features/library/profile-part.test.tsx#a save that is answered with the library of another account drops everything of the first one"
        status: pass
      - kind: unit
        ref: "src/features/library/use-leaving-guard.test.tsx#drops the form and its text when the session that is asked again names another account"
        status: pass
    human_judgment: false
  - id: D5
    description: "The announcement region is there from the first render, is emptied by the next press and reads a long text whole"
    verification:
      - kind: unit
        ref: "src/features/library/announcement-region.test.tsx#is emptied by the next press, so the same text is said twice"
        status: pass
    human_judgment: false

duration: 45min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 17: The profile and the frame of every library form Summary

**A profile that is added and edited in place, built on one save hook, one open part, a leaving guard, named focus
places and an announcement region that take any kind of item**

## Performance

- **Started:** 2027-01-01T13:59:39Z
- **Tasks:** 2
- **Files:** 26

## What was built

- `/library` shows "Add your profile", or a card with the name, the location and "Edit". The form takes their place.
- A save is sent once with the version the user saw. The form closes when the change is stored and the library was read
  again; then the result is announced and focus goes to "Edit".
- A changed form is kept against a press elsewhere, a link, "Back" and an unload.
- An answer with another `libraryId` empties the page, asks the session again and then loads the library of that account.

## Task commits

1. Task 1 (tracer): `3d59a39` feat. Its checks were green before the commit, and the browser spec passed again after it.
2. Task 2 (test first): `39210b0` test, then `994b9d7` feat.

### RED and GREEN of Task 2

- **RED:** four test files, 19 tests, 6 failed. The evidence check answered `RED_EVIDENCE_OK` for three targets: "asks
  before an unload only while the form is changed", "is emptied by the next press, so the same text is said twice" and
  "a press elsewhere on a changed form does nothing but say so, and says it again for a second press". Semantic
  assessment: each target ran and failed because the behaviour was not built, not because of a load or a fixture.
- The other 13 passed at once. They fix behaviour that Task 1 or the guard of the app already gave, such as sign-out
  with an open form and the change of the language.
- **GREEN:** all pass after `994b9d7`.

## Checks

| Check | Result |
|-------|--------|
| `pnpm run typecheck`, `check:translations`, `duplication` | pass |
| ESLint on `src/api`, `src/features/library` and the two e2e files | pass |
| Prettier on `docs`, `src`, `e2e` | pass |
| Whole component suite, once | 94 files, 2255 tests pass; `src/features/library` passed again after a last edit of one test file |
| `e2e/library-profile.spec.ts`, Chromium and WebKit | 4 pass |
| The library test of `e2e/keyboard.spec.ts`, Chromium and WebKit | 2 pass; the new button does not change it |

Firefox does not start on this machine, so the spec did not run there.

## How the next kind of item uses each part

| Part | Use |
|------|-----|
| `useItemSave` | Call it in the form with `page`, `part`, `fields`, `inputs`, `find`, `valuesOf`, `isSame`, `check`, `errorText`, `save(values, version)` and `savedPlace(item)`. It gives `values`, `lineOf`, `onChange` for the field group and `form` for the frame. A contact or a role passes its values on in `errorText` |
| `savedPlace` | It gets the answer of the server, so a new job can name its heading by the new id. That heading needs `id={page.focus.idOf(place)}` and `tabIndex={-1}` |
| `ItemForm` | The frame: a title, `form` and the fields. It is 400 px wide; the bullet form needs 560 px |
| `PageButton` | Every button outside the open form: `place`, `onPress`, and `itemNameId` for a name such as "Edit Acme Corp" |
| `useOpenPart` | `page.openPart.open(part)` inside `onPress`; draw the form where `openPart.part` has the kind and the id of the item. Draw it at one place of the tree, so a new read of the library does not restart it |
| `useLeavingGuard` | Nothing to do: `LibraryParts` calls it once for the page |
| `useLibraryFocus` | `idOf` names an element, `moveTo` moves focus after the next drawing. A place that is gone gives focus to the page title |
| `announce` | `page.announce(text)` with a finished text. The save does it for an add and an edit |
| Calls | `libraryCall(() => getXMutationOptions<Error>())` in `library-calls.ts` makes the hook. The mock needs the operation in `LibraryOperationName`, `acceptedCalls` and the handler list; it knows `PUT` and `POST` so far |

## Decisions made

- "Changed" compares the text as typed. So "Save" on an empty new form closes it, as the design contract says for every
  unchanged form.
- `429` shows the shared failed text like every other refusal, because this plan says so. `useLibraryTexts().problemText`
  has its own text for it, which plan 24 can pass to `useFormRequest`.

## Deviations from Plan

**1. [Added on request of the coordinator] The library is read again after a save without an answer**

- After a failed save the change may be stored. The library is now read aside behind the form and put on the page; the
  typed text, the version and the failure line stay. A read that fails, comes too late or no longer holds the item of
  the form changes nothing. Commit `994b9d7`.

**2. [Conflict of the contract with the file list] The announcement region has no `role="status"`**

- The design contract names a `status`. `library-load.test.tsx`, which this plan may not change, expects exactly one
  `status` while the page loads and none after it. The region is `aria-live="polite"` and `aria-atomic="true"`, which is
  what the role stands for. To add the role, give it in `announcement-region.tsx` and let the three status readers of
  `library-load.test.tsx` leave the region out.

**3. Not changed from the list:** `library-screen.module.css` needed no change.

No file outside the plan's list was changed.

## Known limits for plan 24

- A saved change whose library could not be read shows the normal failed load with "Try again", not
  `load.savedNotShown`.
- A `404` of a save keeps the form and does not ask the session yet, so a browser that signed in to another account
  learns it only from the next answer. The server stores nothing in that case.
- After a failed save that was stored, a second save carries the old version and can get `409`. The text stays.
- When the job or the role of a new item is gone, `showStoredLibrary` still puts that library on the page. Plan 19 or 24
  has to keep the add form on the page then; `isWanted` in `use-item-save.ts` is the place.
- The form gives its focus target in `useHeldForm` ("Save" now), where plan 24 can name "Cancel".
- What a user types while a save runs that then succeeds leaves with the form, as the contract has it.

There is no stub. Nothing was written to `.planning/WINDOWS.md`, because that file is shared.

## For the owner

Nothing to do.

## Self-Check: PASSED

The created files exist, and the commits `3d59a39`, `39210b0` and `994b9d7` are on the branch.
