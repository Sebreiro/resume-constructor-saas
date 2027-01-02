---
phase: 05-library-sections
plan: 17
subsystem: ui
tags: [react, library, sections, navigation, focus, component-tests, playwright]

requires:
  - phase: 05-library-sections
    provides: "Plan 05 and 07: ItemKind, KindForm, ListKind and ItemSection; plan 12: librarySections, SectionLinks and LibraryPart; plan 13: the library answer with all thirteen kinds"
provides:
  - "librarySections: nine entries with id, kind, headingKey, emptyKey and hasItems, in the one fixed order of the page"
  - "libraryKinds: the places of the thirteen kinds of item"
  - "Sixteen files for plans 18, 19 and 20: nine forms and seven sections, each already in its table"
  - "kindCases, libraryWith, formField, testItem, sectionLists, sectionHeadings, headingsIn and textsIn in library-test-page.tsx"
  - "sectionNames and emptyParts in e2e/library.ts"
  - "large-library.test.tsx: the guard for a page with 2,000 items"
affects: [05-library-sections, 06-composer]

actuals:
  tokens: 22180
  tasks: 3
  commits: 3
plan_head_before: b90e64815dc2193532032311e67b74c929d0bd99
plan_head_after: 071a2d4fd82aca0b10be85784edc86c04f56a9bb

tech-stack:
  added: []
  patterns:
    - "A section is one entry in librarySections, one in sectionContents and a file of its own"
    - "A test of a kind starts with one call of kindCases and one import from library-test-page.tsx"

key-files:
  created:
    - src/frontend/user-app/src/features/library/summary-form.tsx
    - src/frontend/user-app/src/features/library/summaries-section.tsx
    - src/frontend/user-app/src/features/library/education-form.tsx
    - src/frontend/user-app/src/features/library/education-section.tsx
    - src/frontend/user-app/src/features/library/language-form.tsx
    - src/frontend/user-app/src/features/library/languages-section.tsx
    - src/frontend/user-app/src/features/library/project-form.tsx
    - src/frontend/user-app/src/features/library/projects-section.tsx
    - src/frontend/user-app/src/features/library/certification-form.tsx
    - src/frontend/user-app/src/features/library/certifications-section.tsx
    - src/frontend/user-app/src/features/library/skill-group-form.tsx
    - src/frontend/user-app/src/features/library/skill-form.tsx
    - src/frontend/user-app/src/features/library/skills-section.tsx
    - src/frontend/user-app/src/features/library/own-section-form.tsx
    - src/frontend/user-app/src/features/library/own-item-form.tsx
    - src/frontend/user-app/src/features/library/own-sections-section.tsx
    - src/frontend/user-app/src/features/library/large-library.test.tsx
  modified:
    - src/frontend/user-app/src/features/library/library-sections.ts
    - src/frontend/user-app/src/features/library/library-kinds.ts
    - src/frontend/user-app/src/features/library/library-screen.tsx
    - src/frontend/user-app/src/features/library/open-form.tsx
    - src/frontend/user-app/src/features/library/use-library-focus.ts
    - src/frontend/user-app/src/features/library/item-heading.module.css
    - src/frontend/user-app/src/features/library/library-test-page.tsx
    - src/frontend/user-app/src/features/library/library-rows.test.ts
    - src/frontend/user-app/src/features/library/library-screen.test.tsx
    - src/frontend/user-app/src/features/library/library-load.test.tsx
    - src/frontend/user-app/src/features/library/section-links.test.tsx
    - src/frontend/user-app/src/features/library/contacts-part.test.tsx
    - src/frontend/user-app/src/features/library/job-card.test.tsx
    - src/frontend/user-app/src/features/library/role-form.test.tsx
    - src/frontend/user-app/src/features/library/work-part.test.tsx
    - src/frontend/user-app/e2e/library.ts
    - src/frontend/user-app/e2e/library-isolation.spec.ts
    - src/frontend/user-app/e2e/keyboard.spec.ts
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The text of an empty section and the test for emptiness moved into librarySections; library-screen.tsx keeps only what stands in a section"
  - "The headings in the tests are written out in both languages, because a feature may not import the translation files"
  - "The browser writes down the press and the focus itself, so the guard measures the page and not the search of the test for a button"
  - "A heading keeps 4 pixels around it when it is scrolled into the window, the width of its focus ring"

patterns-established:
  - "Readers of the whole page leave out what stands in a group or in a list item"

requirements-completed: [LIB-05, LIB-06, LIB-07, LIB-08, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "Nine sections with their links stand in one fixed order, for an empty and a filled library, in both languages"
    verification:
      - kind: integration
        ref: "src/features/library/section-links.test.tsx#the headings stand in their fixed order, and each link has the text of its heading"
        status: pass
      - kind: e2e
        ref: "e2e/library-isolation.spec.ts, e2e/keyboard.spec.ts (Chromium and WebKit)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Each empty section shows its heading and its sentence, which leaves when its own list has an item"
    verification:
      - kind: integration
        ref: "src/features/library/library-screen.test.tsx#an item in the list ... takes the empty text of its section away and no other one"
        status: pass
    human_judgment: false
  - id: D3
    description: "Each of the thirteen kinds has its parent, its list and the headings around it"
    verification:
      - kind: unit
        ref: "src/features/library/library-rows.test.ts"
        status: pass
    human_judgment: false
  - id: D4
    description: "A form has focus within 2 seconds on a page with 2,000 items"
    verification:
      - kind: integration
        ref: "src/features/library/large-library.test.tsx#a form opens in time on a page with 2,000 bullets"
        status: pass
    human_judgment: false
  - id: D5
    description: "No button offers a kind that has no form yet"
    verification:
      - kind: manual_procedural
        ref: "The buttons of an empty library were listed once: Add your profile, Add a contact, Add a job"
        status: pass
    human_judgment: false

duration: 29min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 17: The nine sections of the library Summary

**The library page has its nine sections in one fixed order with links, headings and empty texts, all thirteen kinds
have their place, and sixteen short files wait for plans 18, 19 and 20, with one shared start for their tests.**

## Performance

- **Duration:** 29 min
- **Started:** 2027-01-02T03:40:01Z
- **Completed:** 2027-01-02T04:09:07Z
- **Tasks:** 3
- **Files:** 36 (17 new)

## Accomplishments

- `librarySections` is the one source of the order, the links, the ids, the headings and the empty texts.
- `libraryKinds` and the table of forms hold the nine new kinds: `summary`, `education`, `skillGroup`, `skill`,
  `language`, `project`, `certification`, `ownSection`, `ownItem`.
- `contacts-part.test.tsx` starts with `kindCases` and runs the same 83 cases as before, compared by name.
- The guard for a large library stands. The form of a contact had focus about 0.4 seconds after the press with the guard
  alone, and 0.5 to 0.7 seconds with other test files beside it. The limit is 2 seconds. It was seen failing with a
  limit of 20 milliseconds ("expected 404.6 to be less than 20").

## Task Commits

1. **Task 1: the section Summaries, end to end** - `243963b` (feat)
2. **Task 2: the other six sections and eight kinds** - `01d0357` (feat)
3. **Task 3: 2,000 items, and the proof in two browsers** - `071a2d4` (feat)

Tests and code of a task are in one commit, as the plan asks. The tests of the sections, links and kinds ran first
and failed: 10 in task 1, 53 in task 2.

## What plans 18, 19 and 20 fill

Every file below exists, is imported where it has to be, and exports one component that draws nothing. No shared file
has to be touched. Replace the body and the doc comment, and keep the name of the export.

| Plan | File | Export | Gets |
|------|------|--------|------|
| 18 | `summary-form.tsx` | `SummaryForm` | `OpenItemProps` |
| 18 | `summaries-section.tsx` | `SummariesSection` | `PagePartProps` |
| 18 | `language-form.tsx` | `LanguageForm` | `OpenItemProps` |
| 18 | `languages-section.tsx` | `LanguagesSection` | `PagePartProps` |
| 18 | `certification-form.tsx` | `CertificationForm` | `OpenItemProps` |
| 18 | `certifications-section.tsx` | `CertificationsSection` | `PagePartProps` |
| 19 | `education-form.tsx` | `EducationForm` | `OpenItemProps` |
| 19 | `education-section.tsx` | `EducationSection` | `PagePartProps` |
| 19 | `project-form.tsx` | `ProjectForm` | `OpenItemProps` |
| 19 | `projects-section.tsx` | `ProjectsSection` | `PagePartProps` |
| 20 | `skill-group-form.tsx` | `SkillGroupForm` | `OpenItemProps` |
| 20 | `skill-form.tsx` | `SkillForm` | `OpenItemProps` |
| 20 | `skills-section.tsx` | `SkillsSection` | `PagePartProps` |
| 20 | `own-section-form.tsx` | `OwnSectionForm` | `OpenItemProps` |
| 20 | `own-item-form.tsx` | `OwnItemForm` | `OpenItemProps` |
| 20 | `own-sections-section.tsx` | `OwnSectionsSection` | `PagePartProps` |

- A form is `(props: OpenItemProps) => <KindForm {...props} kind={…} />`, as `ContactForm`. Its `place` is
  `libraryKinds.<kind>`, with the kind names listed above.
- A section is `({ page }: PagePartProps) => <ItemSection page={page} kind={…} items={page.library.<list>} />`, as
  `ContactsPart`. The heading and the empty text are drawn around it, so a section writes neither.
- The lists in the library are `summaries`, `education`, `skillGroups` (with `skills`), `spokenLanguages`, `projects`,
  `certifications`, `customSections` (with `items`).

### The shared start of a section test

One import from `library-test-page.tsx`:

| Helper | What it does |
|--------|--------------|
| `kindCases({ edit, add, list })` | Runs the shared cases of a form for a stored and for a new item and those of a list, on the real page. `edit` and `add` are an `ItemFormKind` and `list` a `ListSection`, each without `page`. Model: `contacts-part.test.tsx` |
| `libraryWith({ summaries: [...items] })` | A library of the signed-in user with these lists (and a profile, when given) and nothing else. A list from the cases is read-only, so spread it |
| `testItem(number, values)` | A stored item of any kind: id, version 1 and `createdAt`, and the values of the kind. Numbers from 1 to 99,999, each once in a test; `testItemId(number)` is the id |
| `formField(label)` | A field of the open form by its whole label |
| `renderLibraryScreen(mock)` | Gives `textsIn(sectionId, selector)` for the texts of one section, `announced`, `container` and `queryClient` |
| `sectionLists` | One item of each new list; ids are the numbers 1 to 9 |
| `sectionHeadings.en` / `.es`, `headingsIn(container)` | The ten headings with their levels, and the reader for them |

For a list in a card: call `kindCases` with `ownerId`, with the whole name of the add button ("Add a skill Example
tools"), with the heading of the card, and with one group only, because the cases count the move buttons of the page.

## Decisions Made

See `key-decisions`. In short: the empty text belongs to the entry of a section, and the time of the guard is taken by
listeners of the page. Finding the button among 8,000 took the test longer than opening the form took the page.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A heading that takes focus lost the edge of its ring at the top of the window**
- **Found during:** Task 3, `library-narrow.spec.ts` in WebKit (ratio 0.989 of 1)
- **Issue:** After the delete of a bullet the heading of the role stood exactly at the edge of the window, a quarter of a
  pixel above it, and its focus ring was cut off. Before this plan the page ended there, so it did not show.
- **Fix:** `scroll-margin-block: 4px` for the heading of an item, the width of the ring and its distance
- **Files modified:** `item-heading.module.css` (outside the list), one sentence of the README
- **Verification:** the five specs pass in both browsers
- **Commit:** `071a2d4`

**2. [Rule 3 - Blocking] The duplication check found a copy between two older tests**
- **Found during:** Task 2
- **Issue:** `job-card.test.tsx` and `role-form.test.tsx` each had the same reader of a form field; the check reported it
  once `contacts-part.test.tsx` changed. `work-part.test.tsx` had it too.
- **Fix:** all three use `formField`. No case changed.
- **Files modified:** these three tests (outside the list)
- **Commit:** `01d0357`

**3. [Rule 1 - Bug] A test of the contacts measured in the window and not on the page**
- **Found during:** Task 2
- **Issue:** The page is longer now, so an opened form scrolls it by 10 pixels, and "opens the form in place of the
  button" compared two places in the window
- **Fix:** it compares the two places on the page
- **Commit:** `01d0357`

### Differences from the words of the plan

- The headings of the tests are written out in English and Spanish. The plan says "from the translation texts", but the
  boundary rule lets a feature import only the index of `shared/i18n`, which gives no texts. A written list also notices
  a wrong key.
- `library-load.test.tsx` changed in task 1 already, because its counts of three were red from then on.
- The counts of zero list items in `library-screen.test.tsx` stay. They stand after a failed load, where no library is on
  the page, so a full library cannot change them. `bullets-list.test.tsx` (outside the list) looks for list items inside
  a group, in libraries that hold one job only.

**Files outside the plan's list:** `item-heading.module.css`, `job-card.test.tsx`, `role-form.test.tsx`,
`work-part.test.tsx`.

## Known Stubs

The sixteen files of the table above draw nothing on purpose, so a stored item of a new kind is not shown until plans
18, 19 and 20. Plan 21 proves that none is left. They are not entered in the ledger of open defects, which the caller
owns.

## Checks

| Check | Result |
|-------|--------|
| Whole component suite, after the last edit | 3041 passed |
| Five browser specs in Chromium and WebKit, 4 workers, after the last edit of the product | 54 passed |
| Type check, lint, duplication, translations, matrix, suppressions, file names, prettier | pass |
| By hand: the buttons of an empty library | "Add your profile", "Add a contact", "Add a job", and no other |

## Issues Encountered

- The first run of the five specs had one failure, the one of deviation 1; its cause is fixed.
- The first version of the guard made ids that the contract refuses, so the page showed a failed load. `testItemId` now
  has room for 99,999 items.

## For the owner

Nothing.

## Next Phase Readiness

- **Plan 16:** the test "an empty text leaves when its own list has an item" in `library-screen.test.tsx` expects the
  seven empty texts in the filled library; take `newLists` out of that one expectation. The ids of the numbers 1 to 9 of
  `testItem` begin with `01980000-0000-7000-8000-0000009`; the filled library needs others only when a test joins both.
- **Plan 21:** `timeToOpenForm(library)` in `large-library.test.tsx` takes any library with `testEmail`, so 2,000 skills
  are one more library and one more case. `sectionNames`, `emptyParts` and `sectionLinkStops` are in `e2e/library.ts`.
  The stops of the new add buttons go into the walks of `library-keyboard.spec.ts`.
- **Plan 22:** the README says that a file of a kind that cannot be kept yet draws nothing; take that point out when all
  are built.

## Self-Check: PASSED

- All 17 new files exist, and the commits `243963b`, `01d0357` and `071a2d4` are on this branch.
