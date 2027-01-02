---
phase: 05-library-sections
plan: 05
subsystem: ui
tags: [react, library, forms, refactoring]

requires:
  - phase: 04-library-core
    provides: "useItemSave with every ending of a save, ItemForm, FormPlace and the four kinds of item"
  - phase: 05-library-sections
    provides: "Plan 02: the general sentence for a parent that is gone"
provides:
  - "KindForm: the one form of every kind of item, told by an ItemKind what differs"
  - "libraryKinds: the table of what each kind stands under and where its items are"
  - "library-rows.ts that finds items, parents and headings from that table"
affects: [05-library-sections, 06-composer]

actuals:
  tokens: 12301
  tasks: 3
  commits: 3
plan_head_before: 543d2091208f01c8f4ae4999b7265866df62a8d8
plan_head_after: 5cd6013880e5e2c489506921313e84c2ca3f3191

tech-stack:
  added: []
  patterns:
    - "A kind of item is a constant of type ItemKind in <kind>-form.tsx, and its form is <KindForm {...props} kind={…} />"

key-files:
  created:
    - src/frontend/user-app/src/features/library/item-kind.ts
    - src/frontend/user-app/src/features/library/kind-form.tsx
    - src/frontend/user-app/src/features/library/kind-form.test.tsx
    - src/frontend/user-app/src/features/library/library-kinds.ts
    - src/frontend/user-app/src/features/library/contact-form.tsx
  modified:
    - src/frontend/user-app/src/features/library/contact-item.tsx
    - src/frontend/user-app/src/features/library/job-form.tsx
    - src/frontend/user-app/src/features/library/role-form.tsx
    - src/frontend/user-app/src/features/library/bullet-form.tsx
    - src/frontend/user-app/src/features/library/open-form.tsx
    - src/frontend/user-app/src/features/library/library-rows.ts
    - src/frontend/user-app/src/features/library/library-rows.test.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "An ItemKind knows neither the page nor the open part: an add gets one id, the one of what the new item belongs to"
  - "The place of focus after an add is a fact of the kind (isHeaded), not a function of the kind"
  - "The table of the kinds gives every list with the id of what it stands under, so an item is found by walking up"

patterns-established:
  - "A new kind brings its ItemKind, its fields, one line in libraryKinds, one line in the table of forms, and its tests"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "A contact, a stored job, a role and a bullet are drawn by one general form, and no test of them changed"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library (31 files, 811 tests)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/library-{contacts,jobs,bullets,two-tabs,narrow}.spec.ts"
        status: pass
    human_judgment: false
  - id: D2
    description: "The form of a new item becomes the form of the stored one and stays the same form, with its input and what was typed"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/kind-form.test.tsx#the form of a new item becomes the form of the stored one and stays the same form"
        status: pass
    human_judgment: false
  - id: D3
    description: "While a save runs the fields stay editable, Save waits and a second Enter sends nothing"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/kind-form.test.tsx#while a save runs the fields can be changed, Save waits and Enter sends nothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "The page finds an item, its parent and its headings from one table"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/features/library/library-rows.test.ts"
        status: pass
    human_judgment: false
  - id: D5
    description: "The general form never asks which kind it draws, and a kind without a form or a place does not compile"
    verification:
      - kind: other
        ref: "pnpm run typecheck with an invented kind: two errors"
        status: pass
    human_judgment: true
    rationale: "That the general form asks no kind is a judgement over its text"

duration: 35min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 05: The general form of a library item Summary

**One form component (`KindForm`) draws contacts, stored jobs, roles and bullets from an `ItemKind` each, and one table (`libraryKinds`) tells the page where the items of every kind stand**

## Accomplishments

- `contact-form.tsx`, `job-form.tsx` (the stored job), `role-form.tsx` and `bullet-form.tsx` say only what is different.
  `useItemSave` has three callers in the product code: the general form, the new job and the profile.
- `library-rows.ts` names no list of a library. It walks up the table by `parent`.
- The README of the app describes the general form, what an `ItemKind` holds, the table, and the steps for a further kind.
- `use-item-save.ts`, `use-item-send.ts`, `item-form.tsx`, `answer-in-sight.ts` and `use-library-focus.ts` are not touched.

## Task Commits

1. **Task 1: a contact through the general form** - `0a9e028` (refactor)
2. **Task 2: a stored job, a role and a bullet** - `52dd40d` (refactor)
3. **Task 3: one table of the kinds for the rows** - `5cd6013` (refactor)

## What an `ItemKind` holds

Plans 10 and 17 to 20 read this; the type is in `item-kind.ts`.

| Member | What it is |
|--------|------------|
| `place` | The entry of the kind in `libraryKinds`. The form finds its item there and reads from it whether the kind stands under another one |
| `fields`, `valuesOf`, `isSame`, `requestOf`, `check`, `savedText` | The members of `ItemSaveOptions`, with their meaning |
| `newTitle`, `editTitle` | Keys of the library texts; a wrong key does not compile |
| `isHeaded` | `true` when the name of an item is a heading with a list under it: focus goes there after an add. Else it goes back to the add button. A skill group and an own section are `true` |
| `isWide` | For a form with a paragraph; left out otherwise |
| `useErrorText` | A hook that gives `(field, error, values) => text` |
| `useFields` | A hook that gives `inputs`, `draw(state, save)`, and `settle` and `enter` when a field needs them |
| `useCalls` | A hook that gives `add(values, ownerId)` and `edit(values, shown)` |

Changed from the plan:

- `kind` and `itemsOf` are gone; `place` stands for both, so where the items are is written once.
- `savedPlace` became `isHeaded`, because a function that names a place would have to know the open part.
- `add` gets an id and not the open part: the id of the item the new one stands under, or of the library for a kind with
  one list on the page. So a kind knows neither the page nor its state.
- The group of fields is drawn by the function `draw` and is no component. A component made in a hook would be another one
  at each drawing, and its inputs would lose focus.

## The table of the kinds

An entry has `parent` and `listsOf(library)`. The plan called the second one `listOf` (the items under one parent).
`listsOf` gives every list with its `parentId`: an item is then found by one pass for each level. With `listOf` the
search for a bullet would have gone through all roles once for each role.

## Proofs beside the tests

- **A kind without an entry does not compile.** An invented kind was added to `LibraryItemKind` and taken away again. The
  type check failed in `library-kinds.ts` (TS1360) and in `open-form.tsx` (TS2741).
- **The new tests see the faults they are for.** The general form keyed by the spot, without its check of the id, and
  without `settle` and `enter`: a test of `kind-form.test.tsx` failed each time. A role that is not `isHeaded` failed
  `role-form.test.tsx`, a bullet without `settle` three tests of `bullet-form.test.tsx`, and a wrong `parent` of a bullet
  four rows of `library-rows.test.ts`.
- The first run of `kind-form.test.tsx` was after the form was written; the faults above stand in for the failing first run.

## Checks

| Check | Result |
|-------|--------|
| All component tests, after the last edit | 2818 passed, 115 files |
| Contacts, jobs, bullets, two tabs and narrow specs, Chromium and WebKit | 64 passed |
| Type check, lint, translations, matrix, formatting, suppressions, file names, no backend calls | passed |
| Duplication | 0 clones |

`library-narrow.spec.ts` is not in the plan. It was added because it shows the cursor of a long bullet in the window.

## Deviations from Plan

- `library-kinds.ts` was written in task 1 and not in task 3, because the general form asks it whether a kind stands under
  another one.
- The table of forms is two tables in `open-form.tsx`: `forms` with one form for each kind, and `newForms` with the form
  of a new job. Both hold components only.
- `library-rows.ts` has no list of rows any more, and exports three functions. The plan counts four; there were three before.
- `kind-form.test.tsx` was changed in task 2 too: it got the test for `settle` and `enter`.

## Issues Encountered

- Two tests of `bullet-form.test.tsx` fail on WebKit with `COMPONENT_BROWSER=webkit`: "the item is gone" and "the parent
  is gone", where focus is expected on "Cancel" while the library is read and is on the page instead. They fail in the same
  way with the code this plan started from. The component tests run on Chromium, where they pass. The cause was not looked
  for.
- No component test turns red when a bullet loses its `enter`, on Chromium or on WebKit. That the general form hands it on
  is tested in `kind-form.test.tsx`.

## Left for a later plan

- `OwnedItemProps` in `library-page.ts` has no user any more. That file is outside the plan's list, so the type still
  stands there.

## For the owner

Nothing.

## Self-Check: PASSED

The five created files and the three commits are there.
