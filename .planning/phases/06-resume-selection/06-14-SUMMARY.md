---
phase: 06-resume-selection
plan: 14
subsystem: ui
tags: [react, library, delete-question, i18n, bidi, shared-ui]

requires:
  - phase: 06-resume-selection
    provides: "The text delete.leavesResumes (04), the sections on the shared views (05), the answer in sight in page-parts (07)"
provides:
  - "QuestionBox in src/shared/ui: the drawn question with its red button, the button that keeps, and its message"
  - "Every delete question of the library ends with the sentence that the item also leaves the resumes"
  - "isolatedName(name: string): string, exported by src/shared/i18n/index.ts"
  - "wholeQuestion in section-cases.tsx: the whole text of a question for the component tests"
affects: [06-13, 06-17, 06-22]

actuals:
  tokens: 21108
  tasks: 3
  commits: 4
plan_head_before: ce87c76338b2758566cbb3be79926a073ce83783
plan_head_after: dc2906907ac497bb103b68e330d8587cf2bf4e15

tech-stack:
  added: []
  patterns:
    - "A name that a user typed goes into a sentence through isolatedName; the name of a button, a link, a title or a card stays plain"
    - "A shared drawn part takes finished texts, the state and its functions, and knows no request and no page"

key-files:
  created:
    - src/frontend/user-app/src/shared/ui/question-box.tsx
    - src/frontend/user-app/src/shared/ui/question-box.module.css
    - src/frontend/user-app/src/shared/ui/question-box.test.tsx
    - src/frontend/user-app/src/shared/i18n/isolated-name.ts
    - src/frontend/user-app/src/shared/i18n/isolated-name.test.ts
  modified:
    - src/frontend/user-app/src/features/library/delete-question.tsx
    - src/frontend/user-app/src/features/library/section-cases.tsx
    - src/frontend/user-app/src/features/library/item-section.tsx
    - src/frontend/user-app/src/features/library/summaries-section.tsx

key-decisions:
  - "QuestionBox has one more required prop than the plan names, messageRef: the page needs the element of the message to bring an answer into the window"
  - "QuestionBox itself calls nothing while a button is unavailable, so no page has to repeat that check"
  - "The sentence is joined in delete-question.tsx and the shared test cases join it in one helper, so no kind and no test file of a kind can leave it out"

patterns-established:
  - "A test that expects a question of the library uses wholeQuestion; a spec writes the sentence out"

requirements-completed: [RES-02]

coverage:
  - id: D1
    description: "Every delete question of the library says in the same paragraph that the item also leaves the resumes"
    requirement: RES-02
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/delete-question.test.tsx#says in one paragraph that the contact also leaves the resumes, and nothing runs out of 320 pixels"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/section-cases.tsx#a delete is asked for, sent once and announced (10 kinds), and the cases of jobs, roles and bullets"
        status: pass
      - kind: e2e
        ref: "playwright test --project=chromium --project=webkit --workers=4, six specs of the library (70 passed)"
        status: pass
    human_judgment: false
  - id: D2
    description: "The question works as before: the red button, Keep it, the wait, the last role, the message under it, and focus"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/delete-question.test.tsx, use-item-delete.test.tsx, role-item.test.tsx"
        status: pass
    human_judgment: false
  - id: D3
    description: "A page beside the library can draw the same question with its own texts and functions"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/shared/ui/question-box.test.tsx"
        status: pass
    human_judgment: false
  - id: D4
    description: "A name that a user typed reads in its own direction inside a question or an announcement and turns nothing around it"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/certifications-section.test.tsx#a name of Arabic letters ends where it is read to its end, in the question and the announcement"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/isolated-name.test.ts"
        status: pass
    human_judgment: false
  - id: D5
    description: "The wording of the sentence in both languages"
    verification: []
    human_judgment: true
    rationale: "The sentence is a draft; the owner decides on the words and on whether it should count the resumes"

duration: 47min
completed: 2027-01-02
status: complete
---

# Phase 6 Plan 14: The delete question of the library names the resumes Summary

**Each of the thirteen delete questions of the library says that the item also leaves every resume that shows it, a shared
`QuestionBox` draws it, and `isolatedName` keeps the direction of a typed name to itself inside a sentence**

RES-02 is copied from the plan. Other plans of the phase declare it too, so this plan does not finish it and does not
tick it.

## Performance

- **Duration:** 47 min
- **Started:** 2027-01-02T11:11:15Z
- **Completed:** 2027-01-02T11:58Z
- **Tasks:** 3
- **Files:** every path of the plan's list and no other

## Accomplishments

- `QuestionBox` draws the question, and `delete-question.tsx` keeps only the state, the focus and the answer in sight.
- The sentence `delete.leavesResumes` is added in one place, after the question of the kind, in the same paragraph. It
  neither counts nor names the resumes, and the page asks for none.
- A name in a question or an announced move stands between U+2068 and U+2069.

## Task Commits

1. **Task 1: the shared box and the sentence** - `3d39c81f` (feat)
2. **Task 2: a name stands on its own in a sentence** - `a5c7644a` (test, red), `e55a714a` (feat)
3. **Task 3: every other question and announcement** - `dc290690` (test)

## Where a name goes through `isolatedName`

| File in `src/features/library/` | Text |
|---------------------------------|------|
| `item-section.tsx` | `announce.moved`, for the moves of every list |
| `summaries-section.tsx` | `announce.moved` and `delete.item` |
| `certifications-section.tsx`, `education-section.tsx`, `languages-section.tsx`, `projects-section.tsx` | `delete.item` |
| `job-card.tsx` | `delete.job`, `delete.jobWithBullets` |
| `role-item.tsx` | `delete.role`, `delete.roleWithBullets` |
| `skills-section.tsx` | `delete.item` for a skill; `delete.item` and `delete.itemWithParts` for a group |
| `own-sections-section.tsx` | `delete.item` for an item; `delete.item` and `delete.itemWithParts` for a section |
| `use-item-delete.test.tsx` | `delete.role`, in the page of the test |

## Which test expects the sentence for each kind

| Kind | Test file |
|------|-----------|
| contact | `delete-question.test.tsx` (both languages), `contacts-part.test.tsx` |
| summary | `summaries-section.test.tsx` (with and without a label) |
| job | `job-card.test.tsx` (both languages) |
| role | `role-item.test.tsx` (both languages) |
| bullet | `bullets-list.test.tsx` |
| education entry | `education-section.test.tsx` |
| skill group | `skills-section.test.tsx` (both languages) |
| skill | `skill-form.test.tsx` |
| language | `languages-section.test.tsx` |
| project | `projects-section.test.tsx` |
| certification | `certifications-section.test.tsx` (both languages) |
| own section | `own-sections-section.test.tsx` (both languages) |
| item of an own section | `own-item-form.test.tsx` |

## The measured mark (red, then green)

A certification with a name of Arabic letters and an exclamation mark at its end. With the plain name the right edge of
the mark stood at 102.2 px and the left edge of the letters at 70.0 px in English (125.5 and 93.4 in Spanish): the mark
was on the wrong side, and the two cases failed on exactly that line. With `isolatedName` the mark is left of the
letters. The check of the red report gave `RED_EVIDENCE_OK`, and the target failed on the planned assertion.

## The checks

| Check | Result |
|-------|--------|
| Whole component suite after the last edit | 3822 passed, 1 failed (see below) |
| Type check, lint of `src` and `e2e`, Prettier on `src` and `e2e` | passed |
| `check:translations`, `check:file-names`, `check:suppressions`, `check:matrix`, `duplication` (0 clones) | passed |
| The six specs of the plan, Chromium and WebKit, four workers | 70 passed |
| `library-narrow`, `library-two-tabs`, `library-isolation`, both browsers | 40 passed, 4 over the time limit under load; the 4 pass alone |

**The red case that stays** is in `section-links.test.tsx`: "a move that ends well leaves the user at the section of the
link" expects `E-mail: now 2 of 2.` without the two signs. Plan 13 of this wave moves that file and makes the case true
for both texts, so this plan did not touch it.

**The renamed setting.** These were the first browser runs with `RateLimits__ContentChange__PermitLimit`. The host started
with it in every run, and no change was answered with 429. That does not prove that the value arrives: no account of
these specs comes near the 600 changes of the default.

**Six WebKit cases ran into 30 s while other work ran on the machine.** Their traces show steady progress up to the end
and no step that hangs; even an empty new page took up to 2 s. Measured again:

| Case | Under load | On the quiet machine |
|------|-----------|----------------------|
| `library-keyboard:325` | 30.7 s | 14.2 s alone, 18.2 s with four workers |
| `library-keyboard:332` | 30.4 s | 15.3 s alone, 14.8 s with four workers |
| `library-isolation:133` | 31.4 s | 15.7 s alone |
| `library-narrow:218` | 34.9 s | 7.1 s alone |
| `library-two-tabs:141` | 30.8 s | 6.1 s alone |
| `library-two-tabs:181` | 30.9 s | 11.3 s alone |

No limit was raised.

## Decisions Made

See `key-decisions`. In a spec the sentence is written out, because the shared file of the specs is not in the list of
this plan.

## Deviations from Plan

**1. [Rule 3 - Blocking] `QuestionBox` has the required prop `messageRef`**
- **Found during:** Task 1
- **Issue:** the plan names no way to the element of the message, and the answer in sight needs it.
- **Fix:** a required prop, because a component has at most three optional ones. A page that needs none passes `null`.
- **Committed in:** `3d39c81f`

**2. [Process] The red report was checked after the code of task 2 was written**
- **Issue:** the first report was refused for its form: a compared list goes over several lines. This was seen only
  after the function had been written.
- **Fix:** the plain function was put back, the target ran again and failed as planned, and that report was accepted.
  The commits stand in the right order.

**3. `question-box.tsx` also imports `useId` and the type `Ref` of React.** The plan allows only neighbours and the style;
the name of the group needs an id. It imports nothing else.

**Total deviations:** 3. **Impact:** none on what the user sees.

## Issues Encountered

None beyond the slow WebKit runs above.

## For the owner

- The sentence is a draft in both languages: "It also disappears from every resume that shows it." and "También
  desaparece de los currículums que incluyen este elemento." It does not say how many resumes show the item; a question
  in `.planning/QUESTIONS.md` asks whether it should.

## User Setup Required

None.

## Next Phase Readiness

- **Plan 13:** `section-links.test.tsx` needs the name through `isolatedName`. `docs/README.md` of the app does not name
  `QuestionBox` among the shared controls, `isolatedName` in the part on `src/shared/i18n/`, or the added sentence and
  the shared box in the part on `DeleteQuestion`.
- **Plan 17:** `isolatedName` is exported by `@/shared/i18n`. It is for a name inside a sentence only.
- **Plan 22:** `QuestionBox` needs no style of its own. It takes finished texts, `message`, `messageRef` (the ref that
  `useAnswerInSight` gives) and `isWaiting`, and `ref` and `id` for focus. It does not take focus by itself: the page
  gives it. It ignores a press while it waits.
- **Plan that changes the specs next:** the WebKit cases in the table above have the least room under the limit of 30 s.

---
*Phase: 06-resume-selection*
*Completed: 2027-01-02*

## Self-Check: PASSED

The created files exist, the four commits are in the history, and the criteria of each task were checked again after the
last edit.
