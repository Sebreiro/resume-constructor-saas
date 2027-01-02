---
phase: 06-resume-selection
plan: 12
subsystem: ui
tags: [react, composer, resume-content, scroll]

requires:
  - phase: 06-resume-selection
    provides: "the resolved resume and its fixture (03), the texts (04), the lines under a name (05), the way to measure and scroll (07)"
provides:
  - "ContentArea: the region Content, which gets one ResolvedResume and nothing else"
  - "ResumeContent and ContentItem: the text view of a resolved resume, every kind by one table"
  - "firstDifference: the first place where a resolved resume says something else than before"
  - "section-names.ts: the heading key and the address of each section, and those of the contacts"
affects: [06-17, 06-20, 06-23, 06-24, phase-07]

actuals:
  tokens: 12253
  tasks: 2
  commits: 2
plan_head_before: 3e4010ff258440a63fcff0bfa0b4361dbefb4f0b
plan_head_after: 6af9f4b4d5a6d81f687eaeb7533de397dcc0fe93

tech-stack:
  added: []
  patterns:
    - "A drawn part carries its name in data-place, and the area around it finds what has changed by comparing two values"

key-files:
  created:
    - src/frontend/user-app/src/features/resumes/section-names.ts
    - src/frontend/user-app/src/features/resumes/content-area.tsx
    - src/frontend/user-app/src/features/resumes/content-area.module.css
    - src/frontend/user-app/src/features/resumes/content-area.test.tsx
    - src/frontend/user-app/src/features/resumes/resume-content.tsx
    - src/frontend/user-app/src/features/resumes/resume-content.module.css
    - src/frontend/user-app/src/features/resumes/resume-content.test.tsx
    - src/frontend/user-app/src/features/resumes/content-item.tsx
    - src/frontend/user-app/src/features/resumes/first-difference.ts
    - src/frontend/user-app/src/features/resumes/first-difference.test.ts
  modified: []

key-decisions:
  - "The place that is brought into sight goes from the upper edge of the changed part to the end of its first line, so a new section is seen with its first item"
  - "After the last part of a list is taken out, the place is the last line before the gap and not the beginning of the part before it"
  - "The sentence that nothing is shown stands there only when no section and no contact is shown"
  - "The heading Content has 20 px / 700, as the headings of level 2 on the library page"
  - "The page gives the height of its bar in the custom property --bar-height"

patterns-established:
  - "The region has the id content, and its heading takes focus from code: the link of the bar finds the heading by aria-labelledby"

requirements-completed: [RES-01, RES-02]

coverage:
  - id: D1
    description: "The content shows every item of a resolved resume with the lines of its kind, in the order of the value, in both languages, and nothing else"
    requirement: RES-01
    verification:
      - kind: automated_ui
        ref: "src/features/resumes/resume-content.test.tsx (10 tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The first place where a new value differs is found for an added, a removed, a moved and a changed part"
    requirement: RES-02
    verification:
      - kind: unit
        ref: "src/features/resumes/first-difference.test.ts (37 tests)"
        status: pass
    human_judgment: false
  - id: D3
    description: "From 960 pixels the area scrolls in itself, takes focus, is named Content and shows what changed, and the page does not move"
    requirement: RES-02
    verification:
      - kind: automated_ui
        ref: "src/features/resumes/content-area.test.tsx (15 tests, in Chromium and in WebKit)"
        status: pass
    human_judgment: false
  - id: D4
    description: "The look of the content in the composer"
    verification: []
    human_judgment: true
    rationale: "No page draws the region before plan 20; the review of the screens of the phase judges the look"

duration: 18min
completed: 2027-01-02
status: complete
---

# Phase 06 Plan 12: The region "Content" of the composer Summary

**A region that draws a resolved resume as headings, lists and texts, scrolls in itself from 960 pixels on and brings the first changed place into sight without moving the page**

## Performance

- **Duration:** 18 min
- **Started:** 2027-01-02T11:28:07Z
- **Completed:** 2027-01-02T11:45:35Z
- **Tasks:** 2
- **Files:** 10 new ones, exactly those of the plan's list

## Accomplishments

- `ContentArea` has one prop, `resume`. It knows no choice, no tick, no mark and no state of a request.
- Every kind is drawn by one table in `content-item.tsx`, which does not compile without an entry, with the lines of
  `@/shared/library-view`. No heading and no list stands over nothing.
- An address that is not one of a web page is plain text in a contact, a run, a project and a certification (T-06-31).
  The private label of a summary is nowhere (T-06-32). No package was installed (T-06-SC).
- `firstDifference` compares two values and needs no word about the press. Equal objects are passed over at once.

## Task Commits

1. **Task 1: the full fixture reads as one page of text** - `4b9804c4` (feat)
2. **Task 2: the area scrolls in itself and shows what changed** - `6af9f4b4` (feat)

## Checks

| Check | Result |
|-------|--------|
| Tests of the feature | 3 files, 62 tests passed; the same in WebKit |
| Whole component suite after the last edit | 149 files, 3949 tests passed |
| Type check, lint of the folder | pass |
| Translations, suppressions, file names | pass |
| Duplication | 0 clones |
| `prettier --check src` | pass |

Seen failing before the code:

- Task 1: 9 of 10 tests against a region with its heading alone. The tenth, no control and the font of the page, says
  what must not be there, so an empty region passes it too.
- `firstDifference`: 36 of 37 against a function that finds nothing; the other one is the case without a difference.
- The area: 5 of 15 with the style and the Tab stop in place but without the scroll.
- The page does not move: with `scrollIntoView` in place of the own scroll three tests fail. The page stood at 267
  instead of 100 pixels, at 267 instead of 0, and below 960 pixels at 1809 instead of 100.

## Decisions Made

- **What "shows the place" means.** From the upper edge of the changed part to the end of the first line in it. A heading
  alone at the lower edge would hide the item a user has just ticked. When both do not fit, the upper edge is shown.
- **After the last part of a list is taken out** the place is the last line before the gap. The plan says "the one
  before"; for a job or a section its beginning can be far above the gap, and the area would jump up.
- **`content.nothing`** is left out when a contact is shown, because then something is shown.
- **Without a name** its text is a line and no heading, because it names nobody.
- **20 px for the heading "Content"**, by the note from the review of Phase 5. The contract says 15 px.
- **Two names would be the same:** the region is named "Content" and the area in it too, so the area is a `group`.

## Deviations from Plan

- The contract names no space between the lines of an item in the content. The roles stand 16 px in from the
  company, as the picture of the composer shows, and the spaces are 4, 8 and 16 px of the spacing scale.
- Task 2 was committed once, tests and code together, as the plan asks for a commit after each task. Its tests were seen
  failing before, as listed above.

**Total deviations:** 0 auto-fixed. **Impact on plan:** none.

## Issues Encountered

None.

## For the owner

Nothing.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- **Plan 17:** `sectionNames[kind]` has `headingKey` (namespace `library`) and `address`. `contactsName` is the entry of
  the contacts; the heading "Name and contacts" of the choices is `resumes:head.heading`.
- **Plan 20:** set `--bar-height` on the root, with its unit; without it the bar counts as 0. The region is sticky and has
  `align-self: start`, and `id="content"`. Its heading has `tabIndex={-1}`. The 24 px beside it and the 48 px above it
  below 960 pixels belong to the grid. The id of an own section is not in the content.
- **Plan 23:** a new object for each value is fine for the scroll. `ContentItem` is not drawn again only when the value
  shares its equal parts. `docs/README.md` of the app has no entry for these files yet.
- **Phase 7:** the card of the region is the place for the rendered page.
- RES-01 and RES-02 are shared with other plans of the phase, so this plan alone does not complete them.

## Self-Check: PASSED

- The ten files of `key-files` exist, and both commits are on the branch.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*
