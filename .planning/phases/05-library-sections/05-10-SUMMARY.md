---
phase: 05-library-sections
plan: 10
subsystem: ui
tags: [react, library, forms, dates, formatted-text, refactoring]

requires:
  - phase: 04-library-core
    provides: "The forms of the profile, a contact, a job, a role and a bullet, FormattedTextField and isSafeWebLink"
  - phase: 05-library-sections
    provides: "Plan 05: KindForm and ItemKind; plan 07: the shared cases of forms and lists"
provides:
  - "DateField, DateGroup and DateRange: one date, a group of dates with a hint, and two dates that may be missing"
  - "TextPart and useTextPart: the formatted text for any form"
  - "WebLinkField and StoredLink: the field of a web address and a stored address that is a link only when it is safe"
  - "DatedTextFields, DatedTextLines and useDatedText: dates and a text that may all be missing, as one part"
  - "field-rules.ts: the checks every kind uses; field-texts.ts: error texts found by kind and field in a table"
affects: [05-library-sections, 06-composer]

actuals:
  tokens: 37360
  tasks: 3
  commits: 5
plan_head_before: 8f02d3e320bf190d1281a7d29f436d3e3bf2152b
plan_head_after: fa7272ecc038b9078ed67215ead5f9aa686f6865

tech-stack:
  added: []
  patterns:
    - "A form has a table FieldTexts with an entry for each field, and useFieldErrorText turns it into the function a form needs"
    - "A group of fields takes its words, values and elements from the form and knows no kind"

key-files:
  created:
    - src/frontend/user-app/src/features/library/date-fields.tsx
    - src/frontend/user-app/src/features/library/date-fields.test.tsx
    - src/frontend/user-app/src/features/library/text-part.tsx
    - src/frontend/user-app/src/features/library/text-part.test.tsx
    - src/frontend/user-app/src/features/library/web-link.tsx
    - src/frontend/user-app/src/features/library/web-link.test.tsx
    - src/frontend/user-app/src/features/library/dated-text.tsx
    - src/frontend/user-app/src/features/library/dated-text.test.tsx
    - src/frontend/user-app/src/features/library/field-rules.ts
    - src/frontend/user-app/src/features/library/field-rules.test.ts
    - src/frontend/user-app/src/features/library/field-texts.ts
  modified:
    - src/frontend/user-app/src/features/library/library-texts.ts
    - src/frontend/user-app/src/features/library/library-texts.test.ts
    - src/frontend/user-app/src/features/library/library-field-checks.ts
    - src/frontend/user-app/src/features/library/date-texts.ts
    - src/frontend/user-app/src/features/library/date-texts.test.tsx
    - src/frontend/user-app/src/features/library/role-fields.tsx
    - src/frontend/user-app/src/features/library/role-fields.test.tsx
    - src/frontend/user-app/src/features/library/role-form.tsx
    - src/frontend/user-app/src/features/library/job-form.tsx
    - src/frontend/user-app/src/features/library/profile-part.tsx
    - src/frontend/user-app/src/features/library/contact-fields.tsx
    - src/frontend/user-app/src/features/library/contact-form.tsx
    - src/frontend/user-app/src/features/library/bullet-form.tsx
    - src/frontend/user-app/src/features/library/bullet-form.test.tsx
    - src/frontend/user-app/src/features/library/item-form-cases.tsx
    - src/frontend/user-app/src/features/library/kind-form.test.tsx
    - src/frontend/user-app/src/features/library/library-fields.module.css
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "An entry of a table of texts may be a function of the values, so the value of a contact and a wrong date need no branch by kind"
  - "The texts about the box of two dates take the key of the words of the box, so they always name it as the form shows it"
  - "A role keeps its own start and end and shares only the single date, because its start is required"
  - "In a wide form the style sheet keeps every field but the text at 400 pixels, so no form sets a width"

patterns-established:
  - "A new form is a list of ready fields, a table of texts and a check made of the rules of field-rules.ts"

requirements-completed: [LIB-05, LIB-07, LIB-09, LIB-10, LIB-11]

coverage:
  - id: D1
    description: "The forms of the profile, a contact, a job, a role and a bullet behave as before on the shared parts"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src (121 files, 2955 tests, Chromium)"
        status: pass
      - kind: e2e
        ref: "src/frontend/user-app/e2e/library-{contacts,jobs,bullets}.spec.ts (Chromium and WebKit)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Two dates that may be missing follow each row of the contract, with the text under the right date"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/date-fields.test.tsx"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/field-rules.test.ts"
        status: pass
    human_judgment: false
  - id: D3
    description: "A stored address that is no http or https address is plain text and never a link"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/web-link.test.tsx"
        status: pass
    human_judgment: false
  - id: D4
    description: "A formatted text works in a form with other fields: typed link, Enter, width, focus and cursor"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/text-part.test.tsx"
        status: pass
    human_judgment: false
  - id: D5
    description: "Dates with a text pass when nothing is filled, and a stored item comes back as the same request"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/library/dated-text.test.tsx"
        status: pass
    human_judgment: false

duration: 44min
completed: 2027-01-02
status: complete
---

# Phase 5 Plan 10: The shared fields of the library forms Summary

**Dates, formatted text and web address each have one field, one check and one table of words, proved on the five old forms, and dates with a text are one ready part for the forms to come**

The requirements in the frontmatter are the ones this plan works for. None is finished by it, and nobody ticks them before
the end of the phase.

## Task Commits

1. **Open point: the WebKit failures of "is gone"** - `0a19089` (test)
2. **Task 1: error texts by kind and field, and one date** - `800a089` (feat)
3. **Task 2: two dates that may be missing** - `81f85f9` (feat)
4. **Open point: the missing test of a bullet's `enter`** - `8f84808` (test)
5. **Task 3: the text, the link, and dates with a text** - `fa7272e` (feat)

## How a new form uses the parts

Plans 18 to 20 read this. The README of the app has the same in general words.

| Need | Take |
|------|------|
| Dates and a text that may be missing (education, project, item of an own section) | `datedTextFields`, `datedTextValuesOf(stored)`, `isSameDatedText`, `toDatedTextRequest`, `checkDatedText`, `useDatedText()`, `DatedTextFields` (`boxLabel`, `textLabel`, `onEnter`), `DatedTextLines` |
| The two dates of a certification | `DateGroup` (`label`, `hint`) around two `DateField`s with their own labels, `checkOptionalDate`, `checkLaterDate`, `dateTexts({ month, year, tooEarly: "expiresBeforeIssued" })`, `issuedText`, `validUntilText` |
| A text that has to be there (summary) | `TextPart`, `useTextPart`, `checkRequiredText`, `formattedTexts("summaryRequired")`; hand on `enter`, because the text is the first field |
| A web address that may be missing | `WebLinkField`, `checkOptionalWebLink`, `writtenLinkOf` for the request, `linkTexts()`, and `StoredLink` to show it |
| The words of errors | a table such as `{ name: lineTexts(…), ...dateRangeTexts("field.studiesHere"), ...formattedTexts() }` with `useFieldErrorText(table)` |

- Give `dateRangeTexts` the key of the same words that `boxLabel` shows.
- `requestOf` of the kind must add `isLinkTyped`, as the one of a bullet does. Without it a typed address that is not set
  yet is no change for the form.
- A form with a text has `isWide: true`, and its fields stand in an element with the class `fields`.
- `optionalMember` in `item-values.ts` is private. Export it when a kind needs it.

## The two open points

**"The item is gone" in WebKit.** Safari gives no focus to a button that is pressed with the pointer. The test pressed
"Cancel" with the pointer and then expected focus on it. With the keyboard, focus stays there in both engines, and after the
read it goes to the right place in all cases, so the page is not at fault. The test uses the keyboard now, and no
expectation changed. The fault was in the shared case, so contacts and roles had it as well as bullets.

**The `enter` of a bullet.** Without it all 53 tests of the bullet form passed, because the editor put the cursor at the end
a moment later by itself. The new test reads the cursor in the step in which the area gets focus: 2,000 characters before
it, and in the window. Without `enter` it finds 0, in both engines.

## Proofs beside the tests

Each fault was put in alone and taken out again.

| Fault | Result |
|-------|--------|
| No `enter` in the bullet form | 1 failed in Chromium, 1 in WebKit |
| The rule "a start without an end needs the box" removed | 11 failed |
| The rule "the box needs a start" removed | 7 failed |
| The box takes away only the line of the end | 1 failed |
| `StoredLink` makes a link of any address | 7 failed |
| Other fields as wide as the form | 1 failed |

The tests of the new files failed before their code was written, because the parts did not exist. A test of
`dated-text.test.tsx` for the distance of the lines first expected a wrong thing and was corrected, not the code.

## Checks

| Check | Result |
|-------|--------|
| All component tests in Chromium, after the last edit of the code | 2955 passed, 121 files |
| Specs of contacts, jobs and bullets, unchanged, Chromium and WebKit | 30 passed |
| `bullet-form`, `date-fields`, `text-part`, `web-link`, `dated-text`, `field-rules` in WebKit | all passed |
| `contacts-part` in WebKit | **5 failed, and the same 5 fail without this plan**; see below |
| Type check, lint, translations, matrix, suppressions, file names, formatting | passed |
| Duplication | 0 clones |

`FormattedTextField` is used in `text-part.tsx` only, `src/shared` and tests apart. `dated-text.tsx` names no kind.

## Deviations from Plan

- **Files outside the plan's list.** `item-form-cases.tsx` and `bullet-form.test.tsx` for the two open points.
  `kind-form.test.tsx` used the function that task 1 replaced, which the plan had missed; its expectations are unchanged.
- `role-fields.test.tsx` changed in its imports and in the line that takes the function of the texts, and nowhere else.
- `useLibraryTexts` gives only `problemText` now. The texts of fields come from `useFieldErrorText`.
- `DateGroup` and `checkLaterDate` are not named in the plan. A certification needs both, and the range uses them.
- The address a request carries comes from `writtenLinkOf` in `field-rules.ts`, beside `writtenDateOf`, because the check
  needs the same value.
- That dates stay editable while a form saves is proved in `dated-text.test.tsx`, where a real form saves, and not in
  `date-fields.test.tsx`.

## Left for a later plan

- **Five tests of `contacts-part.test.tsx` fail in WebKit**, with and without this plan. The default run uses Chromium, so
  no check shows it. Run as a whole file, WebKit also crashed in some runs, on both sides.
  - Three expect focus on a button after a press with the pointer, as "is gone" did: a new contact that is not found (two
    cases) and a delete that fails. The lines are in `item-form-cases.tsx` and `section-cases.tsx`.
  - Two moves expect "The app cannot reach the server." and get "The server failed to answer." Both use the mock that
    answers "offline". The cause was not looked for, so it is open whether only the mock or also the app in Safari tells
    a lost connection wrongly. This is worth a look.
- `aria-required="true"` is fixed in `src/shared/formatted-text/bare-editor.tsx`. A text that may be missing is announced as
  required. This has to change before the first form with such a text is finished.
- `bulletText`, `bulletRuns` and `bulletCharacters` in `library-limits.ts` and the texts `bulletTooMixed` and
  `bulletLinkInvalid` are used for every formatted text now and still carry the name of the bullet.

## For the owner

Nothing.

## Self-Check: PASSED

The eleven created files and the five commits are there.
