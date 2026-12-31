---
phase: 02-accounts
plan: 04
subsystem: ui
tags: [i18n, i18next, react-i18next, translations, react]

# Dependency graph
requires:
  - phase: 01-foundation
    provides: "shared/i18n with one translation instance, the saved language choice and the language select"
provides:
  - "The namespaces account (51 texts) and legal (24 texts) and the group header of common (4 texts), in English and Spanish"
  - "RichText: a text with link marks rendered with the caller's elements"
  - "hasSavedLanguage and adoptLanguage"
  - "The prop onChoose of LanguageSwitcher"
affects: [02-accounts, account screens, app shell, legal pages]

actuals:
  tokens: 10798
  tasks: 3
  commits: 6
plan_head_before: 468c308d5231c3137d3a6ed65015d244fe934398
plan_head_after: 7e7b006c15e6792dab22cc3aac22abf6dbe4ee1d

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A text with marks is written `<name>words</name>` and rendered by RichText of shared/i18n; no other module imports the translation library"
    - "Named marks are renamed to `mark-<name>` by a post-processing step of the instance before the library reads the text"
    - "A new namespace is one JSON file per language, listed by hand in resources.ts in the object and in its type"

key-files:
  created:
    - src/frontend/user-app/src/shared/i18n/locales/en/account.json
    - src/frontend/user-app/src/shared/i18n/locales/es/account.json
    - src/frontend/user-app/src/shared/i18n/locales/en/legal.json
    - src/frontend/user-app/src/shared/i18n/locales/es/legal.json
    - src/frontend/user-app/src/shared/i18n/locales.test.ts
    - src/frontend/user-app/src/shared/i18n/rich-text.tsx
    - src/frontend/user-app/src/shared/i18n/rich-text.test.tsx
  modified:
    - src/frontend/user-app/src/shared/i18n/locales/en/common.json
    - src/frontend/user-app/src/shared/i18n/locales/es/common.json
    - src/frontend/user-app/src/shared/i18n/resources.ts
    - src/frontend/user-app/src/shared/i18n/instance.ts
    - src/frontend/user-app/src/shared/i18n/instance.test.tsx
    - src/frontend/user-app/src/shared/i18n/language-switcher.tsx
    - src/frontend/user-app/src/shared/i18n/language-switcher.test.tsx
    - src/frontend/user-app/src/shared/i18n/index.ts

key-decisions:
  - "RichText types ns and i18nKey from the resources with two type parameters; a key that is not in the English file fails the type check, with no cast"
  - "Named marks are renamed before the library reads a text, because the library reads a mark named link as an HTML element with no content"
  - "The instance keeps no HTML element of a text, so only the marks the caller named become elements"
  - "adoptLanguage answers through a promise, because applying a language is asynchronous"

patterns-established:
  - "Marked text: `<RichText ns=\"account\" i18nKey=\"signUp.haveAccount\" marks={{ link: <a href=\"…\" /> }} />`; a mark name is letters and digits"
  - "Tests of texts take their expected words from the resources object"

requirements-completed: [ACCT-01, ACCT-02, ACCT-03, ACCT-04, ACCT-05, ACCT-08]

coverage:
  - id: D1
    description: "The namespaces account and legal and the group header of common hold the keys of the plan in both languages, with the same placeholders and the same link marks"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/locales.test.ts#the account namespace holds the keys of the plan"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/locales.test.ts#every language has the same link marks in every text"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/locales.test.ts#the header texts are in the common namespace"
        status: pass
      - kind: other
        ref: "pnpm run check:translations"
        status: pass
    human_judgment: false
  - id: D2
    description: "Every text reads word for word as the table of the UI contract has it, and rows 26, 30, 42 and 43 read the same for every address"
    verification: []
    human_judgment: true
    rationale: "The plan marks both prohibitions as verified by judgment. The texts of rows 5 to 79 were copied from the table by a script, not typed, and rows 1 to 4 were compared with the table; no test compares the files with the contract."
  - id: D3
    description: "RichText turns each named mark of a text into the element the caller gives, fills placeholders, follows a change of language and shows everything else as text"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/rich-text.test.tsx#a mark becomes the element the caller gave"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/rich-text.test.tsx#two marks of one text become two elements, in the order of the language"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/rich-text.test.tsx#a placeholder beside marks is filled"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/rich-text.test.tsx#the text follows a change of language"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/rich-text.test.tsx#a value put into a text is shown as text, never as a mark"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/rich-text.test.tsx#markup of a text that is not a mark the caller named stays text"
        status: pass
    human_judgment: false
  - id: D4
    description: "hasSavedLanguage tells whether an interface language is saved, and adoptLanguage applies and saves a language of the app only when nothing is saved"
    requirement: ACCT-03
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/instance.test.tsx#hasSavedLanguage is false in a browser with no choice and true after a choice"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/instance.test.tsx#hasSavedLanguage is false when the storage cannot be read"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/instance.test.tsx#adoptLanguage applies and saves a language when nothing is saved"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/instance.test.tsx#adoptLanguage keeps a saved choice"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/instance.test.tsx#adoptLanguage ignores a code that is not a language of the app"
        status: pass
    human_judgment: false
  - id: D5
    description: "The language select calls onChoose with the chosen language after it has applied it, and works without the prop"
    requirement: ACCT-03
    verification:
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/language-switcher.test.tsx#the select calls onChoose with the chosen language after applying it"
        status: pass
      - kind: unit
        ref: "src/frontend/user-app/src/shared/i18n/language-switcher.test.tsx (the six earlier tests, unchanged)"
        status: pass
    human_judgment: false

# Metrics
duration: 27min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 04: Texts in two languages, rich text and the saved-language exports Summary

**The 79 texts of the account screens in English and Spanish in the namespaces `common`, `account` and `legal`, a
`RichText` component that turns the link marks of a text into the caller's elements, and the exports
`hasSavedLanguage`, `adoptLanguage` and `onChoose` of `shared/i18n`**

## Performance

- **Duration:** 27 min
- **Started:** 2026-12-31T01:13:46Z
- **Completed:** 2026-12-31T01:40:25Z
- **Tasks:** 3
- **Files modified:** 15

## Accomplishments

- Every text of the phase can be asked for by key in both languages: `account` holds rows 5 to 55 of the contract
  (51 texts), `legal` holds rows 56 to 79 (24 texts), and the group `header` of `common` holds rows 1 to 4.
- `RichText` renders the consent sentence and the two lines under the forms with real links, in the word order of
  each language. Its `ns` and `i18nKey` are typed from the resources, so a key that does not exist fails the type
  check.
- `hasSavedLanguage()` and `adoptLanguage(code)` let the app shell join the account's language with the browser's
  choice without reaching into the module. `adoptLanguage` accepts only a member of `languages` (threat T-02-10).
- `LanguageSwitcher` has the optional prop `onChoose(language)`, called after the page has switched and the choice
  is saved.

## Task Commits

Each task was built test first and committed on its own: a commit with the failing tests, then a commit with the
code.

1. **Task 1: The 79 texts in both languages, in three namespaces** - `e83650b` (test), `0e036ae` (feat)
2. **Task 2: RichText turns the link marks of a text into elements** - `5d3565b` (test), `c1d6be3` (feat)
3. **Task 3: The saved-language exports and the select's callback** - `2d09a48` (test), `7e7b006` (feat)

No refactor commit was needed.

### Failing-test evidence

| Task | Target test | Why it failed before the code |
|------|-------------|-------------------------------|
| 1 | `locales.test.ts` "the account namespace holds the keys of the plan" | The namespaces did not exist: both key lists were empty |
| 2 | `rich-text.test.tsx` "a mark becomes the element the caller gave" | The component rendered nothing: no link was found |
| 3 | `instance.test.tsx` "adoptLanguage applies and saves a language when nothing is saved" | The function did nothing: the page stayed in English |

Each target ran and failed on its own assertion, with no load fault and no fixture fault. The failing run of each
task was recorded as a JUnit report and passed the evidence check; the TAP report of the test runner did not pass
its strict reading, because the runner writes the expected and the received value over several lines.

## Files Created/Modified

All under `src/frontend/user-app/src/shared/i18n/`:

- `locales/en/account.json`, `locales/es/account.json` - the texts of the account screens
- `locales/en/legal.json`, `locales/es/legal.json` - the draft texts of the two document pages
- `locales/en/common.json`, `locales/es/common.json` - the group `header` added; no existing key changed
- `resources.ts` - lists `account` and `legal` for both languages, in the object and in its type
- `locales.test.ts` - the keys, the link marks and the header texts of both languages
- `rich-text.tsx`, `rich-text.test.tsx` - `RichText`, its prop types and the step that renames named marks
- `instance.ts`, `instance.test.tsx` - `hasSavedLanguage`, `adoptLanguage`, the registration of the mark step and
  the option that keeps no HTML element of a text
- `language-switcher.tsx`, `language-switcher.test.tsx` - the prop `onChoose`
- `index.ts` - exports `RichText`, `RichTextProps`, `hasSavedLanguage`, `adoptLanguage` and
  `LanguageSwitcherProps`

## What later plans can rely on

- Keys: the table "Choices this plan makes" of the plan, unchanged. A text the UI contract calls shared, such as
  the field labels, is in `account` as the plan chose, not in `common`.
- `RichText` props: `ns`, `i18nKey`, `marks` (an object from mark name to one React element; the words between
  the marks become the children of that element) and the optional `values`. It adds no element around the text.
  A mark name is letters and digits. A mark the caller does not name is shown as text.
- `adoptLanguage(code: string): Promise<boolean>` answers `true` when it switched the language, and `false` when a
  choice is saved or the code is not a language of the app. `hasSavedLanguage(): boolean`.
- `onChoose` is called once per choice, after `setLanguage` has finished.

## Decisions Made

- **Typed keys with no cast.** `RichTextProps<Ns, Key>` takes the namespace and the key as type parameters; the
  component passes them to the library's component, and the type check accepts it. The fallback of the plan
  (keys as strings) was not needed.
- **`adoptLanguage` answers through a promise.** The plan says it "answers whether it did"; applying a language is
  asynchronous, so the answer arrives when the texts of the language are active.
- **`adoptLanguage` answers `true` when the storage cannot be written.** The language is applied to the open
  page, as a choice in the select is; `setLanguage` already ignores a failed write.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A mark named `link` lost its words**
- **Found during:** Task 2
- **Issue:** The library's component reads a mark as an HTML tag, and its reader treats a tag named after an HTML
  element with no content (`link`, `br`, `img`, …) as empty. For rows 24 and 37 the link was rendered empty and the
  words "Sign in" came after it as plain text. The contract fixes the mark name `<link>`, so the texts could not
  change.
- **Fix:** `rich-text.tsx` holds a post-processing step of the translation instance. `RichText` asks for it with
  the names of its marks, and it renames those marks, and only those, to `mark-<name>` before the library reads the
  text; the elements are passed under the same names. `instance.ts` registers the step.
- **Files modified:** `rich-text.tsx`, `instance.ts`
- **Verification:** "a mark becomes the element the caller gave" and "the text follows a change of language"
  failed before the fix and pass after it.
- **Committed in:** `c1d6be3`

**2. [Rule 2 - Missing Critical] Only named marks become elements (threat T-02-09)**
- **Found during:** Task 2
- **Issue:** By default the library turns `<br/>`, `<strong>`, `<i>` and `<p>` written in a text into HTML
  elements. The mitigation of T-02-09 says that only the named marks become the caller's elements.
- **Fix:** The instance starts with `react: { transSupportBasicHtmlNodes: false, transKeepBasicHtmlNodesFor: [] }`.
  Two tests were added: markup of a text that is no named mark stays text, and a value put into a placeholder is
  shown as text and never becomes a mark.
- **Files modified:** `instance.ts`, `rich-text.test.tsx`
- **Verification:** both tests pass; the 35 earlier and new tests of the module passed with the option set.
- **Committed in:** `c1d6be3`

### Other differences

- **`instance.ts` changed in Task 2 too.** The plan lists it under Task 3. The two changes above belong to
  `RichText`, so they are in the commit of Task 2.
- **More tests than the behaviour lists name.** Task 2 has eight tests (the four of the list, the two of T-02-09,
  one for the mark step with no names, one type test). Task 3 has one more: a saved value that is not an interface
  language counts as no choice.
- **"A placeholder beside marks is filled" uses a text with a placeholder and no marks.** No text of the contract
  has both, so the test renders `account:inbox.verifyText`; the test of T-02-09 renders the same text with a mark
  named and a value that looks like that mark.
- **`LanguageSwitcherProps` is exported from the index.** The plan does not list it; every other component of the
  shared modules exports its props type.
- **The commits with the failing tests of Tasks 2 and 3 hold code files.** `rich-text.tsx`, `instance.ts` and
  `language-switcher.tsx` got their signatures with bodies that did nothing, so the tests failed on their
  assertions and not on a missing export.
- **`dotnet build-server shutdown` was not run.** This plan built no .NET project, so no compiler holds a file of
  this worktree, and the command would stop the compilers of the plans that run beside it.

---

**Total deviations:** 2 auto-fixed (1 bug, 1 missing critical)
**Impact on plan:** Both are needed for `RichText` to do what the plan says. No file outside the plan's list
changed.

## Checks run

| Check | Result |
|-------|--------|
| `pnpm run typecheck` | passed, after every task |
| `pnpm run check:translations` | passed |
| `pnpm exec prettier --check src/shared/i18n` | passed |
| `pnpm exec eslint --max-warnings 0 src/shared/i18n` | passed, no warning |
| `pnpm exec vitest run --project component src/shared/i18n` | 5 files, 43 tests passed |

The whole test suite, `pnpm check` and the e2e tests were not run: they run once when the phase is finished.

## Issues Encountered

- The component tests of every worktree use one fixed port for the browser. While another plan ran its tests the
  port was taken, and a run ended with no tests. Each run waited for the port and was tried again; no run of
  another plan was stopped.

## For the owner

- The texts are drafts of this phase (`.planning/QUESTIONS.md`, entries 15, 26 and 34), the document texts
  included. The build uses them as the UI contract has them: rows 58 to 79 claim no legal review, and the draft
  note says so on the page.
- A language adopted from the account counts as this browser's choice from then on: a later change of the
  account's language on another device does not change this browser (assumption of the plan for ACCT-03).

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- The screens of the later waves find every text and every export ready.
- Plan 32 joins the account's language with the browser's choice in the app shell with `hasSavedLanguage`,
  `adoptLanguage` and `onChoose`.
- No blocker.

## Self-Check: PASSED

- The 15 files of the plan exist and are committed; no other file changed.
- The six task commits are in the history of the branch: `e83650b`, `0e036ae`, `5d3565b`, `c1d6be3`, `2d09a48`,
  `7e7b006`.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
