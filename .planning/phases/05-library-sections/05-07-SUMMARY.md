---
phase: 05-library-sections
plan: 07
subsystem: ui
tags: [react, library, lists, refactoring]

requires:
  - phase: 04-library-core
    provides: "useItemOrder, DeleteQuestion, ItemActions, ItemView, HeadedItem and AddItem"
  - phase: 05-library-sections
    provides: "Plan 05: KindForm, ItemKind and the table of the kinds"
provides:
  - "ItemSection: the one list of every kind, on the page or in the card of an item, told by a ListKind what differs"
  - "ItemGroupCard: an item that is a group with a list of its own"
  - "sectionCases: the cases every list passes, run with one call"
affects: [05-library-sections, 06-composer]

actuals:
  tokens: 21288
  tasks: 3
  commits: 3
plan_head_before: 8f7747e88f0085aff3aa24beb649c22602f991ec
plan_head_after: 0013ba22051b8000cb4cfa150362a7d90bf22373

tech-stack:
  added: []
  patterns:
    - "The list of a kind is a constant of type ListKind, and its part of the page is <ItemSection page items kind />"

key-files:
  created:
    - src/frontend/user-app/src/features/library/list-kind.ts
    - src/frontend/user-app/src/features/library/item-section.tsx
    - src/frontend/user-app/src/features/library/item-section.module.css
    - src/frontend/user-app/src/features/library/item-section.test.tsx
    - src/frontend/user-app/src/features/library/item-group-card.tsx
    - src/frontend/user-app/src/features/library/section-cases.tsx
  modified:
    - src/frontend/user-app/src/features/library/contacts-part.tsx
    - src/frontend/user-app/src/features/library/contacts-part.test.tsx
    - src/frontend/user-app/src/features/library/work-part.tsx
    - src/frontend/user-app/src/features/library/job-card.tsx
    - src/frontend/user-app/src/features/library/role-item.tsx
    - src/frontend/user-app/src/features/library/bullets-list.tsx
    - src/frontend/user-app/src/features/library/library-page.ts
    - src/frontend/user-app/docs/README.md
    - src/frontend/user-app/docs/rule-matrix.md

key-decisions:
  - "A kind is told as a constant with hooks, as an ItemKind is, and not as a component of its own for each item"
  - "How an item stands in its list is one member with four values, so no two settings can contradict each other"
  - "The level of a heading follows from where the list stands: 3 on the page, 4 in a card"

patterns-established:
  - "A new list brings its ListKind and one call of sectionCases"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "Contacts, jobs, roles and bullets are drawn by one general list, and no expectation of an older test changed"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src (116 files, 2838 tests)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/library-{contacts,jobs,bullets,keyboard,narrow,two-tabs}.spec.ts"
        status: pass
    human_judgment: false
  - id: D2
    description: "The general list shows each look of an item, an empty list in a card, and no move buttons for one item"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/item-section.test.tsx"
        status: pass
    human_judgment: false
  - id: D3
    description: "A name of 200 characters without a space wraps inside the delete question at 320 pixels"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/item-section.test.tsx#a name of 200 characters without a space stays inside the question at 320 pixels"
        status: pass
    human_judgment: false
  - id: D4
    description: "A new section proves its list with one call"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/contacts-part.test.tsx#the contacts: …"
        status: pass
    human_judgment: false
  - id: D5
    description: "The general list never asks which kind it draws"
    verification:
      - kind: other
        ref: "no comparison with a kind in item-section.tsx and item-group-card.tsx"
        status: pass
    human_judgment: true
    rationale: "That the general list asks no kind is a judgement over its text"

duration: 31min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 07: The general list of the library Summary

**One component (`ItemSection`) draws the contacts, the jobs, the roles and the bullets from a `ListKind` each, on the page and inside a card, and one call (`sectionCases`) proves a list**

## Accomplishments

- `contacts-part.tsx`, `job-card.tsx`, `role-item.tsx` and `bullets-list.tsx` say only what is different. None of them
  holds list markup, a move, a question or an add button any more.
- `useItemOrder`, `DeleteQuestion`, `AddItem`, `ItemView`, `HeadedItem` and `ItemActions` are used once each by the
  general parts and are not changed.
- Nothing the user sees or hears changed. See "The page before and after".
- The README of the app describes the list, what a `ListKind` holds, the card of a group and the shared cases.

## Task Commits

1. **Task 1: the contacts in the general list** - `d52dfc0` (refactor)
2. **Task 2: jobs, roles and bullets** - `d053b4e` (refactor)
3. **Task 3: the shared cases of a list** - `0013ba2` (test)

## What a `ListKind` holds

Plans 18 to 20 read this; the type is in `list-kind.ts`.

| Member | What it is |
|--------|------------|
| `kind` | The name of the kind. It only names places on the page |
| `look` | `plain`: a list item whose whole text is its name (contact, skill). `hiddenName`: a list item whose name is not shown (bullet, summary). `headed`: a list item with its name as a heading (education, language, project, certification). `group`: a group of its own with a heading (job, role, skill group, own section, item of an own section) |
| `textOf(item)` | What the item shows; for an item with a heading, what stands under it |
| `listOf(page, item)` | The list that stands in a group: another `ItemSection` with `owner={{ id, name }}`. Left out for a group without one, such as an item of an own section |
| `listStyles` | The classes `list` and `item` when the list is no card with hairlines, such as the points of bullets and of skills |
| `canDelete(count)` | Whether an item of a list with so many items has a "Delete"; only roles give it |
| `useTexts()` | `addText`, `emptyText` (only for a list in a card), `nameOf(item, number)`, `movedText(item, position, total)` (only when it is not "name: now 2 of 3."), `questionOf(item)`, `confirmText` |
| `useListCalls()` | `remove(id, params)` and `order(data, ownerId)`. `params` and `data` are passed on as they are: `deleteX({ xId, params })`, `orderX({ data })`, or `orderX({ ownerXId, data })` for a list in a card |

The level of a heading is not given by the kind: it is 3 in a list of the page and 4 in a card.

## The moved tests

Each stands in `section-cases.tsx` now, with every check it had. The contacts run it under the name "the contacts: …".

| Test of `contacts-part.test.tsx` | Case of `sectionCases` |
|---|---|
| a move shows the new order at once, sends the whole list, and then follows the library again | a move shows the new order at once, sends it, and then follows the library (also checks the words of the move) |
| a move lets the move buttons of this list wait and nothing else | the same name |
| a move keeps focus on the pressed button, also when it has become unavailable | the same name |
| a move refused with OrderChanged, NotFound shows the stored order and says that the list changed | the same name |
| a move refused with OrderChanged, NotFound of a contact that is gone says so under the heading, which gets focus | … of an item that is gone says so under the heading, which gets focus |

New cases beside them: the order of the answer, the only item without move buttons that can be deleted, a name with
markup signs shown as it was typed, a delete with its question and the focus after it, and a delete that fails.

`watchSteps`, which writes down what the page shows at each step, moved with them and is exported, because a test that stays
with the contacts uses it too.

## Proofs beside the tests

- **The page before and after.** A test that is not committed wrote down every element of the library page with its role,
  its name, its place, its size, its border, its colour and its font, at 320, 414 and 1200 pixels, at rest and with each of 12
  forms and questions open. The 6,678 lines are the same before the plan, after task 1 and with the parts of task 2. After
  that run only the arguments of the two requests of a list changed.
- **The tests were seen failing.** All tests of `item-section.test.tsx` failed on an empty component first, and those of
  task 2 failed on the list of task 1. The one of the long name also fails when the question does not wrap.
- **The shared cases see faults.** Four faults were put into the list, one at a time: the stored order drawn during a
  move, another version in a delete, other words of a move, and no text at the moved item. Six, three, two and two cases
  failed.
- **The shared cases fit a group and a list in a card.** A test that is not committed ran them for jobs and for roles.
  All passed but one: the only role cannot be deleted, as it should be.
- **A second flat section makes no clone.** A copy of `contacts-part.tsx` for another kind was put beside it for one run of
  the duplication check.

## Checks

| Check | Result |
|-------|--------|
| All component tests, after the last edit of the code | 2838 passed, 116 files |
| Contacts, jobs, bullets, keyboard, narrow and two-tabs specs, Chromium and WebKit | 78 passed |
| Type check, lint, translations, matrix, formatting, suppressions, file names, no backend calls | passed |
| Duplication | 0 clones |

`library-two-tabs.spec.ts` is not in the plan. It was added because it shows refused moves and deletions of every kind.

## Deviations from Plan

- **No component for each item.** The plan gives a kind "the component that shows an item". It has `textOf` and `listOf`,
  as an `ItemKind` has `savedText`, and the general list draws the row. So a new kind writes no row, no group and no
  card. `ItemGroupCard` is used by the general list, and a kind asks for it with `look: "group"`: the key links of plan
  20 from its sections to `item-group-card.tsx` go through `ItemSection`.
- **A role uses `ItemGroupCard` too**, with `isInCard`, in place of an inner part of its own.
- `movedText` is optional, because all kinds but two say the same. `canDelete` gets only the number of items, because no
  kind looks at the item.
- `contact-item.tsx` and `bullet-item.tsx` are deleted. The text of a contact stood in `contact-form.tsx` already.
- `job-card.tsx` and `role-item.tsx` export the constants `jobList` and `roleList` and no component.
- `sectionCases` takes three stored items and not two. With two, the shown order after a refused move cannot be told from
  the old one, and the moved tests would have lost that check.
- `library-page.ts` is not in the plan's list: the unused type `OwnedItemProps` was removed there, as asked.

## Left for a later plan

- The comment of `isOnlyRole` in `delete-question.tsx` says that it is "left out for every other kind". The list gives it
  for every kind now (`!canDelete`). Nothing changes by that, because only a role can be refused so. The file is outside
  the plan's list.
- `headed-item.tsx` takes its class `text` from `work-part.module.css`, and `item-section.module.css` has the same two
  lines. They can become one when that file is changed.
- Items that are named by their number do not fit `sectionCases`, because their names change with a move. Summaries fit it
  with labels.

## For the owner

Nothing.

## Self-Check: PASSED

The six created files and the three commits are there.
