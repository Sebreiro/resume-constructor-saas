---
phase: 06-resume-selection
plan: 17
subsystem: ui
tags: [react, checkbox, accessibility, i18n, css-modules]

requires:
  - phase: 06-resume-selection
    provides: the choices of a resume and the changes of a press (resolver), the texts of the resumes, `isolatedName`
provides:
  - "`ChoicesPart`: the region \"Choose items\" with every item of the library as a checkbox"
  - "`ChoiceActions`: the one place of a choice or a section for moves, the mark New and the sentence Not shown"
  - "`NewItemsLine`: the line on new items, which keeps its height when none is left"
  - "`pressTexts`: what a press did beside the pressed control, as keys and values"
  - "`CheckboxField` joins its own error with a hint of the caller"
affects: [06-20, 06-23]

actuals:
  tokens: 23216
  tasks: 3
  commits: 5
plan_head_before: 4af77c4466ce675c880aa982d1c63f61dfa14899
plan_head_after: ef844313b045a3bbc6d49beeb441beb6fc710d41

tech-stack:
  added: []
  patterns:
    - "A row is a `memo` over plain values with one stable function, so a press draws one row"
    - "An unavailable button is `aria-disabled` and keeps its focus"

key-files:
  created:
    - src/frontend/user-app/src/features/resumes/choice-texts.ts
    - src/frontend/user-app/src/features/resumes/choice-texts.test.tsx
    - src/frontend/user-app/src/features/resumes/choice-row.tsx
    - src/frontend/user-app/src/features/resumes/choice-row.module.css
    - src/frontend/user-app/src/features/resumes/choice-actions.tsx
    - src/frontend/user-app/src/features/resumes/choice-list.tsx
    - src/frontend/user-app/src/features/resumes/choice-section.tsx
    - src/frontend/user-app/src/features/resumes/choices-part.tsx
    - src/frontend/user-app/src/features/resumes/choices-part.module.css
    - src/frontend/user-app/src/features/resumes/choices-part.test.tsx
    - src/frontend/user-app/src/features/resumes/new-items-line.tsx
    - src/frontend/user-app/src/features/resumes/new-items-line.test.tsx
    - src/frontend/user-app/src/features/resumes/press-texts.ts
    - src/frontend/user-app/src/features/resumes/press-texts.test.ts
  modified:
    - src/frontend/user-app/src/shared/ui/checkbox-field.tsx
    - src/frontend/user-app/src/shared/ui/checkbox-field.test.tsx

key-decisions:
  - "The heading of an own section stands in the label of its checkbox, and the box names the region"
  - "`ChoicesPart` takes the name and location as `person`, because the choices of a resume hold no profile"
  - "`pressTexts` takes the names of the choices as a fourth argument, because they depend on the language"

patterns-established:
  - "What is said about an item describes its box through `aria-describedby`; it is no live region"

requirements-completed: [RES-01, RES-02, RES-12]

coverage:
  - id: D1
    description: "Every item of the library is a checkbox with its lines, in the order of the resume"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "src/features/resumes/choices-part.test.tsx"
        status: pass
      - kind: integration
        ref: "src/features/resumes/choice-texts.test.tsx"
        status: pass
    human_judgment: false
  - id: D2
    description: "Shown items and sections move by buttons; a button at an end keeps focus and does nothing"
    requirement: RES-02
    verification:
      - kind: integration
        ref: "src/features/resumes/choices-part.test.tsx"
        status: pass
    human_judgment: false
  - id: D3
    description: "New items have a mark, a line that counts them, and ways to leave out one or all"
    requirement: RES-12
    verification:
      - kind: integration
        ref: "src/features/resumes/new-items-line.test.tsx"
        status: pass
    human_judgment: false
  - id: D4
    description: "A press that ticks, hides or moves other items has texts that say so, in both languages"
    requirement: RES-01
    verification:
      - kind: integration
        ref: "src/features/resumes/press-texts.test.ts"
        status: pass
    human_judgment: false

duration: 65min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 17: The choices Summary

**Every item of the library is a checkbox of the resume, with one place beside it for moves, the mark "New" or the
reason it is not shown, a line that counts the new items, and the texts a press announces**

## Accomplishments

- A checkbox, its name and its hint are one thing for a screen reader: the lines stand in the label, and the mark or
  the sentence describes the box.
- The place for actions keeps its room when it is empty, so a tick moves no other row. This is tested at 320, 599, 600
  and 1000 px in both languages.
- The moves of an own section come from the section and not from its item.
- Names inside a sentence go through `isolatedName`; names of buttons stay plain.
- "Leave out" puts focus on the box, "Leave out all new items" on the heading "Choose items".

## Task Commits

1. **Task 1: every item as a checkbox** - `85bd95f7` (feat)
2. **Task 2: the place for actions** - `1f4fbd75` (test), `3430da6a` (feat)
3. **Task 3: the line on new items and the texts of a press** - `caf0002a` (test), `ef844313` (feat)

## Checks

| Check | Result |
|-------|--------|
| Whole component suite, Chromium | 164 files, 4125 tests pass |
| Choices, line, texts and press texts in WebKit | 78 tests pass; `press-texts.ts` was changed once more after this run |
| Typecheck, ESLint on `features/resumes` and `shared/ui`, Prettier, translations, file names | pass |
| Duplication | 0 clones |

## Speed

Measured with temporary files that are not committed, from the press to the next painted frame, median of 25 presses,
in a production build on this machine while other work ran on it. All items were ticked.

| Library | Chromium: tick / move | WebKit: tick / move |
|---------|-----------------------|---------------------|
| 2,000 bullets, ten roles of 200 | 42 / 36 ms | 85 / 79 ms |
| 2,000 skills, ten groups of 200 | 31 / 26 ms | 78 / 78 ms |
| The 2,000 bullets with the content beside them | 52 / 50 ms | 109 / 93 ms |

In the development build a tick among 2,000 bullets took 177 ms (median) and 317 ms at most, and the first drawing
1.4 s. Each tick drew one row. `pressTexts` took under 1 ms; it was measured before its last change of structure.

## How the tests were proved

- Task 2: its 23 new tests were seen failing before the code.
- Task 3: the modules were written before the first run. Nine tests failed in that run, most of them because the line
  was not on the page yet. The tests of `press-texts.ts` mostly passed at once, so they are proved by mutants.
- Task 1: only the test of the checkbox description was seen failing first. The rest is proved by mutants.
- Mutants seen killed: 10 for Task 1, 6 for Task 2, 9 for Task 3.
- One survived: the minimum height `max(40px, 2lh)` as `2lh`. Two lines of 13 px are already over 40 px at the normal
  line height, so the 40 px count only for a smaller one.

## Decisions Made

- The `h3` of an own section has no `tabindex`: inside a label it could become a control of its own and not tick.
- All texts of one press have the same `about`. A press can have two texts.

## Deviations from Plan

**1. [Rule 3 - Blocking] `ChoicesPart` has the extra prop `person`.** The choices hold no name and location.

**2. [Rule 3 - Blocking] `pressTexts` has a fourth parameter with the names.** Short names and headings are translated.

**3. [Rule 1 - Bug] The first `press-texts.ts` repeated helpers of the resolver.** The duplication check found it. The
code now walks the choices once into places (item, parents, list) and has no copy.

**4. [Rule 1 - Bug] One test used a link for the Tab key.** WebKit leaves out links at the Tab key, so the test failed
there. It uses a button in the place of the section links. That the Tab key reaches real section links is therefore
tested by nothing here.

No file outside the list of the plan was changed.

## Issues Encountered

None open.

## For the owner

Nothing.

## Notes for later plans

- **Plan 20:** hand `content.head` as `person`. `onPress` may be a new function each time.
- **Plan 20:** `boxIdOf(itemId)` gives the id of a box for focus. An own section is named by its box, so going to it
  focuses the box.
- **Plan 20:** the addresses are `#choices`, `contacts`, the names of the library page, and `section-<id>`. Sections
  have no scroll margin, so the page sets its scroll padding.
- **Plan 20:** a text of a later press replaces those of earlier presses with the same `about`, and not one of its own
  press. A key without a prefix belongs to `resumes`; the moves use `library:announce.moved`.
- **Plan 23:** measure the whole page again. WebKit with the content beside 2,000 items is the slowest case here.
- **Plan 23:** check the section links with the Tab key. The docs entry also comes with that plan.

## Self-Check: PASSED

The created files exist, and the five commits are in the history of the branch.
