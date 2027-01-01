---
phase: 04-library-core
plan: 11
subsystem: ui
tags: [react, forms, validation, i18n, library, accessibility, vitest]

requires:
  - phase: 04-library-core
    provides: shared/forms (04-02), SelectField and the library texts (04-03), the problem codes of the library (04-06), shared/formatted-text (04-04, 04-07)
provides:
  - ProfileFields, ContactFields, JobFields, NewJobFields and RoleFields, groups of fields without state and without checks
  - The checks of a profile, a contact, a job, a new job, a role and a bullet, with the codes and limits of the server
  - The values of each form, made from a stored item and turned into the members of a request
  - useLibraryTexts, the text of every field code and every problem code
  - useDateTexts, the text of a date and of the dates of a role
affects: [04-15, 04-17, 04-18, 04-19, 04-24, phase-05]

actuals:
  tokens: 26950
  tasks: 3
  commits: 5
plan_head_before: 32b1081cd52827d3807fd7f580fed757b57a48d3
plan_head_after: 962c12691e6c71f18027caba14fff472a99f515b

tech-stack:
  added: []
  patterns:
    - "A group of fields takes values, inputs, lineOf and onChange(change, changedFields), so one group stands in several forms"
    - "A check gives codes by field, and one hook turns the codes of the browser and of the server into the same texts"

key-files:
  created:
    - src/frontend/user-app/src/features/library/item-values.ts
    - src/frontend/user-app/src/features/library/library-field-checks.ts
    - src/frontend/user-app/src/features/library/library-texts.ts
    - src/frontend/user-app/src/features/library/date-texts.ts
    - src/frontend/user-app/src/features/library/role-fields.tsx
    - src/frontend/user-app/src/features/library/contact-fields.tsx
    - src/frontend/user-app/src/features/library/job-fields.tsx
    - src/frontend/user-app/src/features/library/profile-fields.tsx
    - src/frontend/user-app/src/features/library/partial-date.ts
    - src/frontend/user-app/src/features/library/library-limits.ts
  modified: []

key-decisions:
  - "The value of a contact is a plain text input for every kind, because the browser changes what is typed into an e-mail or address input and a change of the kind has to keep it"
  - "A change of the kind takes all error lines of the contact away, because other rules hold then"
  - "A new job has its own group, NewJobFields, which holds JobFields, the line First role and RoleFields"
  - "A bullet error is told as runs or runs.link, by the order of the server, so the browser and the server name the same field"

patterns-established:
  - "onChange names the fields whose error lines no longer hold; the form hides them"

requirements-completed: [LIB-01, LIB-03, LIB-04]

coverage:
  - id: D1
    description: "The fields of a role: order, labels, month list, typed year, and end fields that leave and come back with the box"
    requirement: LIB-03
    verification:
      - kind: automated_ui
        ref: "src/features/library/role-fields.test.tsx#has the fields in the order of the contract with their labels"
        status: pass
      - kind: automated_ui
        ref: "src/features/library/role-fields.test.tsx#hides the end fields while the box is ticked and brings back what was typed"
        status: pass
    human_judgment: false
  - id: D2
    description: "No check runs while a user types or leaves a field, and no field cuts a long text"
    requirement: LIB-03
    verification:
      - kind: automated_ui
        ref: "src/features/library/role-fields.test.tsx#runs no check while a user types or leaves a field"
        status: pass
      - kind: automated_ui
        ref: "src/features/library/role-fields.test.tsx#keeps a pasted title whole and says that it is too long"
        status: pass
      - kind: automated_ui
        ref: "src/features/library/item-fields.test.tsx#no field of a form limits the length of a text"
        status: pass
    human_judgment: false
  - id: D3
    description: "The fields of the profile, a contact, a job and a new job"
    requirement: LIB-01
    verification:
      - kind: automated_ui
        ref: "src/features/library/item-fields.test.tsx#starts a new contact with E-mail"
        status: pass
      - kind: automated_ui
        ref: "src/features/library/item-fields.test.tsx#keeps what was typed when the kind changes"
        status: pass
      - kind: automated_ui
        ref: "src/features/library/item-fields.test.tsx#shows First role above the role fields of a new job and no such line in the edit form"
        status: pass
    human_judgment: false
  - id: D4
    description: "The checks of every kind follow the rules, the limits and the order of the server"
    requirement: LIB-04
    verification:
      - kind: unit
        ref: "src/features/library/library-field-checks.test.ts#gives every wrong field its error, not only the first"
        status: pass
      - kind: unit
        ref: "src/features/library/library-field-checks.test.ts#adds https:// before it checks an address"
        status: pass
    human_judgment: false
  - id: D5
    description: "Every field code and problem code has its text or the common one, and no code is shown"
    requirement: LIB-04
    verification:
      - kind: unit
        ref: "src/features/library/library-texts.test.ts#has a text for every field and every field code of the server, and shows no code"
        status: pass
      - kind: unit
        ref: "src/features/library/library-texts.test.ts#has an entry for every problem code of the contract"
        status: pass
    human_judgment: false
  - id: D6
    description: "Dates in English and Spanish, with and without a month, and for a current role"
    requirement: LIB-03
    verification:
      - kind: automated_ui
        ref: "src/features/library/date-texts.test.tsx#the dates follow a language change"
        status: pass
    human_judgment: false
  - id: D7
    description: "The look of an error line under a year field of 96 px"
    verification: []
    human_judgment: true
    rationale: "The line follows the contract, but it wraps to three to six short lines; whether that looks right is a judgement"

duration: 30min
completed: 2027-01-01
status: complete
---

# Phase 4 Plan 11: Fields, checks and texts of the library forms Summary

**The fields of the profile, a contact, a job and a role, with checks that give the server's own codes and limits, and one
text in two languages for every code and every date**

## Performance

- **Duration:** about 30 min
- **Started:** about 2027-01-01T10:58Z
- **Completed:** 2027-01-01T11:27Z
- **Tasks:** 3
- **Files created:** 17, all in `src/frontend/user-app/src/features/library/`

## Accomplishments

- Each group of fields holds no state and runs no check. The form that uses it checks on a submit.
- The checks were compared with the code of `ResumeConstructor.Core.Domain`, not only with the plan: what counts as
  white space, the refused characters, the order of the refusals, the limits, and the comparison of two dates.
- A check of the browser and a field error of the server show the same text, also where one code has two meanings: a
  wrong end, and a bullet that is too long.
- The maps of texts are total over the contract enums, so a new code fails the type check.

## Task Commits

1. **Task 1: a role is typed, checked and becomes the values of a request** - `0f2b328` (feat)
2. **Task 2: the profile, the contact, the job and the bullet** - `0140c54` (test), `b4a6ab7` (feat)
3. **Task 3: the texts of every code and of a date** - `04dd12f` (test), `962c126` (feat)

## Checks

| Check | Result |
|---|---|
| `pnpm run typecheck`, `check:translations`, ESLint on the feature | passed, 0 warnings |
| `vitest run --project component src/features/library src/shared/i18n` | 291 of 291 passed |
| `vitest run --project component`, once before this summary | 2104 of 2104 passed, 81 files |
| `pnpm run duplication` | 0 clones |
| `check:suppressions`, `check:file-names`, `prettier --check` on the feature | passed |

The tests ran on Chromium. WebKit was not run.

## RED and GREEN

For Tasks 2 and 3 the tests and the code were both drafted before the RED run. For that run the code was taken out and
stand-ins without behaviour were put in its place, so the failures prove that the tests need the code, not that the
code came second. The RED commits pass the type check; lint was not run on them.

- **Task 2:** 72 of 187 tests failed on the stand-ins. The evidence check gave `RED_EVIDENCE_OK` for "gives every wrong
  field its error, not only the first" and "starts a new contact with E-mail".
- **Task 3:** 42 of 246 tests failed. The evidence check gave `RED_EVIDENCE_OK` for "tells a bullet that is too long from
  one that is too mixed" and "the dates follow a language change".
- The evidence check cannot read the `tap-flat` report when a failure message has several lines. The `junit` report works.

## Decisions Made

- The value of a contact is a plain text input with the keyboard of its kind.
- The requests carry texts on one line, as the server stores them. So typed values can be compared with stored ones
  through the two `to…Request` functions.
- `LocationField` is shared by the profile and the role and stands in `role-fields.tsx`.

## Deviations from Plan

None in behaviour or scope, and no file outside the plan's list changed. Three additions the plan does not name:

- `NewJobFields` beside `JobFields`, so that the edit form cannot show the first role.
- Functions that fill a form from a stored item (`roleFormValues(role)` and the like), which the edit forms need.
- The checks of a bullet also check the addresses in it, in the server's order, as `runs.link`. The editor sets no limit
  on a pasted address.

## Issues Encountered

- The lint rule about refs refuses `ref={inputs.title}`. A component takes each ref out by a name that ends in `Ref`.

## Known limits

- An error line under a year is as narrow as the year field, 96 px, so it wraps to three to six lines. That follows the
  design contract; the visual review may want it wider.
- The limits are copies. A test fixes the checks at each limit, but nothing compares the app with Domain by itself.
- An address is read by `URL` in the browser and by `Uri` on the server. Where the two differ, the server refuses it
  and the field shows its text.

## Known Stubs

None.

## For the owner

Nothing to do.

## Notes for later plans

- **A form (17, 18, 19):** `useErrorLines(roleFields, inputs, (field, error) => fieldErrorText(field, error, values))`. Pass
  the values of a contact and of a role; for a new job pass `values.role`. Without them the value of a contact shows the
  general text. `role-fields.test.tsx` holds a whole small form as an example.
- **onChange:** merge the change into the values, then `changedFields.forEach(hide)`.
- **The request hook:** `fields` are the same lists (`contactFields`, `newJobFields`, …), and `problemText` comes from
  `useLibraryTexts()`. `NotFound`, `ItemChanged`, `OrderChanged` and `LastRole` have no text there.
- **Plan 18:** `contactKinds` and `contactValueKinds` are in `item-values.ts`. Bind them to the enum of the client there.
- **Plan 19:** `checkBullet({ runs })` gives `runs` or `runs.link`. Both belong to the one field, so give both the ref of
  the area and show the line of the one that has an error. The request of a bullet is not built here, because its wire
  form belongs to `library-runs.ts`.
- **Plan 15:** the feature has no `index.ts` yet.
- LIB-01, LIB-03 and LIB-04 stay open in `REQUIREMENTS.md`: the ready check lists them as blocked by other plans.

## Next Phase Readiness

The pages can put any of the five forms together from tested parts. No blocker.

## Self-Check: PASSED

The 17 files exist, and the five commits are on this branch.

---
*Phase: 04-library-core*
*Completed: 2027-01-01*
