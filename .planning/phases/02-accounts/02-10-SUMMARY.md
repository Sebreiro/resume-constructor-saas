---
phase: 02-accounts
plan: 10
subsystem: ui
tags: [react, tanstack-router, i18n, legal, footer, accessibility, css-modules, vitest]

# Dependency graph
requires:
  - phase: 02-accounts
    provides: plan 04, the texts of the namespace legal in both languages (titles, five sections per document, the draft note, the version line)
  - phase: 02-accounts
    provides: plan 06, textLinkClassName of shared/ui (the small text link look) and PageTitle
  - phase: 02-accounts
    provides: plan 02, the version names Documents:TermsVersion and Documents:PrivacyVersion in the backend's settings file
provides:
  - the shared module src/shared/legal with documentVersions (terms, privacy), both 2026-12-draft
  - the feature src/features/legal with TermsScreen and PrivacyScreen (base DocumentScreen, hook useDocumentProps)
  - the routes /terms and /privacy
  - PageFooter, the contentinfo landmark with the two document links, rendered by the root layout on every route
  - a tooling test that keeps the app's version names equal to the backend's settings file
affects: [02-19, 02-28, sign-up screen, page header, e2e]

# Actuals
actuals:
  tokens: 10342
  tasks: 2
  commits: 4
plan_head_before: fd5420ac30a1c9b473598e851106c3d6585f409d
plan_head_after: 56c92f11ada03176a1131342bb2b4375d47400c2

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A page of fixed texts: a base screen that takes finished texts as props, a hook that reads the props of one variant by its name, and variant screens of one line"
    - "A component test reads its expected texts through useTranslation with renderHook, so it copies no sentence of the translation files"
    - "A shell part with router links takes the look of a text link through textLinkClassName"

key-files:
  created:
    - src/frontend/user-app/src/shared/legal/document-versions.ts
    - src/frontend/user-app/src/shared/legal/index.ts
    - src/frontend/user-app/tooling/document-versions.test.ts
    - src/frontend/user-app/src/features/legal/document-screen.tsx
    - src/frontend/user-app/src/features/legal/document-screen.module.css
    - src/frontend/user-app/src/features/legal/terms-screen.tsx
    - src/frontend/user-app/src/features/legal/privacy-screen.tsx
    - src/frontend/user-app/src/features/legal/legal-screens.test.tsx
    - src/frontend/user-app/src/features/legal/index.ts
    - src/frontend/user-app/src/app/page-footer.tsx
    - src/frontend/user-app/src/app/page-footer.module.css
    - src/frontend/user-app/src/app/page-footer.test.tsx
  modified:
    - src/frontend/user-app/src/app/root-layout.tsx
    - src/frontend/user-app/src/app/root-layout.module.css
    - src/frontend/user-app/src/app/router.tsx
    - src/frontend/user-app/src/app/app.test.tsx
    - src/frontend/user-app/docs/README.md

key-decisions:
  - "The version names live in src/shared/legal; the sign-up screen and the document pages import them through the module's index"
  - "TermsScreen and PrivacyScreen are one line each: useDocumentProps reads a document's texts and its version by its name, so the two screens share no copied block"
  - "The 32 px above the footer is the bottom margin of main in the root layout; the footer itself sets no outer gap"
  - "Tests read expected texts through the translation hook, because the resources object is not exported by the index of shared/i18n"

patterns-established:
  - "Document pages: DocumentScreen (title, draft note, version, sections) plus useDocumentProps(name)"
  - "Expected texts of a test outside shared/i18n: renderHook(() => useTranslation(namespace))"

requirements-completed: [ACCT-08]

coverage:
  - id: D1
    description: "The app's version names of the two documents equal the version names of the backend's settings file"
    requirement: "ACCT-08"
    verification:
      - kind: unit
        ref: "src/frontend/user-app/tooling/document-versions.test.ts#the app names the document versions of the backend settings"
        status: pass
    human_judgment: false
  - id: D2
    description: "The pages /terms and /privacy show one level-1 title, the draft note as a note, the version line with the app's version name, and five sections of a heading and a paragraph"
    requirement: "ACCT-08"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#the terms page shows its title, the draft note and its version"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#the privacy page shows its title, the draft note and its version"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a document page has five sections"
        status: pass
    human_judgment: false
  - id: D3
    description: "A document page follows the interface language and makes no request"
    requirement: "ACCT-08"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a document page follows the language"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a document page makes no request"
        status: pass
    human_judgment: false
  - id: D4
    description: "E11: every text of a document page wraps inside 560 px, nothing is cut, and there is no horizontal scroll bar at 320 px in either language"
    requirement: "ACCT-08"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a long document text wraps and is not cut"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a document page has no horizontal scroll bar at 320 px and is 560 px wide in a wide window"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/features/legal/legal-screens.test.tsx#a document page keeps the looks and the gaps of the contract"
        status: pass
    human_judgment: false
  - id: D5
    description: "E13: a footer landmark under main on every route holds two links, the terms before the privacy policy, each named as the title of the page it opens; no heading, no other text, no nav element; no request"
    requirement: "ACCT-08"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/page-footer.test.tsx#the footer is the contentinfo landmark with two links"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/page-footer.test.tsx#the footer has no heading and no navigation element"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/page-footer.test.tsx#the footer makes no request"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/app.test.tsx#the footer is on the start screen, on a document page and on the not-found screen"
        status: pass
    human_judgment: false
  - id: D6
    description: "E13: the footer links open in the same tab, a click opens the document, and the link of the open document carries aria-current page with no change of look"
    requirement: "ACCT-08"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/page-footer.test.tsx#a footer link opens in the same tab"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/page-footer.test.tsx#the footer marks the open document"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/app.test.tsx#a footer link opens the document"
        status: pass
    human_judgment: false
  - id: D7
    description: "E13: each footer link stays on one line, the second wraps under the first with an 8 px row gap, and there is no horizontal scroll bar at 320 px in either language; the footer is a quiet row with a hairline above"
    requirement: "ACCT-08"
    verification:
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/page-footer.test.tsx#the footer has no horizontal scroll bar at 320 px in Spanish"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/page-footer.test.tsx#in a narrow box the second footer link wraps under the first with an 8 px row gap"
        status: pass
      - kind: automated_ui
        ref: "src/frontend/user-app/src/app/page-footer.test.tsx#the footer is a quiet row: a hairline above, no background, 13 px links 16 px apart"
        status: pass
    human_judgment: false
  - id: D8
    description: "The texts of both documents are stand-ins that claim no legal review; the final legal texts are the owner's"
    requirement: "ACCT-08"
    verification: []
    human_judgment: true
    rationale: "The draft note is tested on both pages, but whether the stand-in texts are fit to ship until the final texts replace them is the owner's judgment"

# Metrics
duration: 32min
completed: 2026-12-31
status: complete
---

# Phase 2 Plan 10: The two document pages, the shared document versions and the footer Summary

**The terms and the privacy policy are pages at `/terms` and `/privacy` that show the app's version name of the
document, the version names live in the new shared module `shared/legal` and are checked against the backend's
settings file, and a footer with both document links sits under `main` on every route.**

## Performance

- **Duration:** 32 min
- **Started:** 2026-12-31T02:04:36Z
- **Completed:** 2026-12-31T02:36:24Z
- **Tasks:** 2
- **Files modified:** 17 (12 created, 5 modified)

## Accomplishments

- `shared/legal` holds `documentVersions` (`terms`, `privacy`), both `2026-12-draft`. A tooling test reads the
  settings file of the backend host and fails when the app and the backend name different versions.
- `/terms` and `/privacy` show the title, the draft note as a `note`, the version line and five sections, in English
  and in Spanish. The column is 560 px wide at most, every text wraps, also a word with no place to break, and the
  pages make no request.
- The footer is the `contentinfo` landmark with two router links, the terms before the privacy policy, each named
  as the title of the page it opens. The link of the open document carries `aria-current="page"` and keeps its
  look. The footer reads no session and makes no request.
- The root layout renders the header, `main` and the footer in that order on every route: the start screen, a
  document page and the not-found screen are tested.

## Task Commits

Each task was built test first and has two commits:

1. **Task 1: The version constant and the two document pages**
   - `6be790b` (test): the failing tests, with empty version names and screens that render an empty section
   - `5111d5f` (feat): `documentVersions`, `DocumentScreen`, `useDocumentProps`, the two screens, the two routes
2. **Task 2: The footer on every route**
   - `7d37410` (test): the failing tests, with a footer that renders an empty element
   - `56c92f1` (feat): `PageFooter`, the footer in the root layout, the section "Structure" of the app docs

## Files Created/Modified

- `src/frontend/user-app/src/shared/legal/document-versions.ts` - `documentVersions`
- `src/frontend/user-app/src/shared/legal/index.ts` - exports `documentVersions`
- `src/frontend/user-app/tooling/document-versions.test.ts` - 1 test: the app and the backend name the same versions
- `src/frontend/user-app/src/features/legal/document-screen.tsx` - `DocumentScreen`, `useDocumentProps`, their types
- `src/frontend/user-app/src/features/legal/document-screen.module.css` - the column, the note, the version line,
  the sections
- `src/frontend/user-app/src/features/legal/terms-screen.tsx` - `TermsScreen`
- `src/frontend/user-app/src/features/legal/privacy-screen.tsx` - `PrivacyScreen`
- `src/frontend/user-app/src/features/legal/legal-screens.test.tsx` - 8 tests
- `src/frontend/user-app/src/features/legal/index.ts` - exports the two screens
- `src/frontend/user-app/src/app/page-footer.tsx` - `PageFooter`
- `src/frontend/user-app/src/app/page-footer.module.css` - the hairline, the padding, the wrapping row
- `src/frontend/user-app/src/app/page-footer.test.tsx` - 8 tests
- `src/frontend/user-app/src/app/root-layout.tsx` - renders `PageFooter` after `main`; the TSDoc says so
- `src/frontend/user-app/src/app/root-layout.module.css` - `main` has a bottom margin of 32 px
- `src/frontend/user-app/src/app/router.tsx` - the routes `/terms` and `/privacy`; the TSDoc lists them
- `src/frontend/user-app/src/app/app.test.tsx` - 2 new tests; the render helper takes the address; the 8 earlier
  tests are unchanged
- `src/frontend/user-app/docs/README.md` - the section "Structure" names `page-footer.tsx`, `src/features/legal/`
  and `src/shared/legal/`

## How later plans use the parts

- **The sign-up screen** imports `documentVersions` from `@/shared/legal` and sends `documentVersions.terms` and
  `documentVersions.privacy` with the sign-up request. A feature never imports `features/legal`.
- **A link to a document** from the page content uses the addresses `/terms` and `/privacy`. The consent label of
  the sign-up form opens them in a new tab; the footer opens them in the same tab.
- **A new version of a document** is a new name in `document-versions.ts` and in the backend's settings file, in
  one pull request; the tooling test fails until both are changed.
- **A test that needs a translated text** outside `shared/i18n` reads it with
  `renderHook(() => useTranslation("<namespace>"), { wrapper: I18nProvider })` and `result.current.t("<key>")`.
- **A test that renders the whole app at an address** uses `renderShellAt(address)` of `app.test.tsx`.
- **Every page now ends with the footer.** A browser test that counts the links of a page, or that expects `main`
  to be the last element of the page, has two more links and one more landmark to count.

## Decisions Made

- **The 32 px above the footer belongs to the layout.** The plan says the root layout renders the footer "with
  32 px above it" and lists `root-layout.module.css`. `main` has a bottom margin of 32 px and the footer sets no
  outer gap, so the visible result is the UI contract's: 32 px from `main` to the hairline and 48 px from the end
  of the content. A test measures both numbers.
- **The row keeps the links on one line.** `white-space: nowrap` is a rule of the row, which the links inherit.
  The row holds the two links only, and each link keeps just the class of the shared text link.
- **The router marks the open page.** The footer passes no active options: the router's own rule sets
  `aria-current="page"` on the link whose address is open. The test proves the mark on `/`, `/terms` and `/privacy`
  and that color, weight and underline stay the same.
- **The draft note is a paragraph with `role="note"`**, and each section is a block with a level-2 heading and a
  paragraph. The heading is the key of a section in the list, so two sections of one document must not share a
  heading.
- **The column breaks a word anywhere when it has to** (`overflow-wrap: anywhere`), so a long word of a later
  legal text cannot widen the page.
- **Tests beyond the behaviour lists.** The document pages have two more tests (the 560 px column with no
  horizontal scroll bar at 320 px in both languages; the looks and the gaps of the contract) and the footer has
  three more (the wrap with the 8 px row gap; the looks; no request), because this plan runs no browser test of
  `e2e/` and these numbers are in the UI contract.

## Test-first record

- **Task 1, failing first.** The first commit holds the tests, empty version names and screens that render an
  empty section, so every test loads, runs and fails on its own expectation and not on a missing module. The
  tooling test failed (expected `2026-12-draft`, got an empty name) and all 8 tests of `legal-screens.test.tsx`
  failed (no level-1 heading on the page). The evidence check accepted the target tests "the app names the
  document versions of the backend settings" and "the terms page shows its title, the draft note and its version".
- **Task 1, passing.** After the second commit the tooling test and the 8 component tests pass.
- **Task 2, failing first.** With a footer that renders an empty element and a root layout that does not render
  it, the 8 tests of `page-footer.test.tsx` failed (expected two links, got none) and the 2 new tests of
  `app.test.tsx` failed (no `contentinfo` landmark on the page); the 8 earlier tests of `app.test.tsx` passed. The
  evidence check accepted the target test "the footer is the contentinfo landmark with two links".
- **Task 2, passing.** After the second commit all 65 tests of `src/app` and `src/features` pass.
- **The reports.** The evidence check reads a report only when the error of the failing test is one line. The
  first form of two tests failed with a multi-line error (an object compared as a whole; a locator that finds
  nothing), so the tooling test compares the two names one by one and the page tests count the titles before they
  read them. The accepted reports are unchanged output of the real runs; they are kept in the ignored evidence
  folder of the worktree and are removed with it.

## Checks run

| Check | Result |
|-------|--------|
| `pnpm run typecheck` | pass (after each task and at the end) |
| `pnpm exec eslint --max-warnings 0 src/shared/legal src/features/legal src/app tooling/document-versions.test.ts` | pass, no finding |
| `pnpm exec vitest run --project tooling tooling/document-versions.test.ts` | pass, 1 of 1 |
| `pnpm exec vitest run --project component src/features/legal` | pass, 8 of 8 |
| `pnpm run duplication` | pass, 0 clones |
| `pnpm exec vitest run --project component src/app src/features` | pass, 5 files, 65 of 65 |
| `pnpm exec prettier --check docs/README.md` (and the changed source files) | pass |

The whole test suite, `pnpm check` and the e2e tests were not run: they run once, at the end of the phase.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The tests read expected texts through the translation hook, not from the resources object**
- **Found during:** Task 1 (writing the tests)
- **Issue:** The plan says a test takes its expected texts "from the resources object of `shared/i18n`". The index
  of `shared/i18n` does not export that object, a test outside the module may import only the index (rule F-30),
  and the index is not in this plan's file list.
- **Fix:** The tests read each expected text with `renderHook(() => useTranslation("legal"))`, the hook the screens
  use. No test holds a copied sentence, which is what the plan's sentence protects. The index of `shared/i18n`
  is unchanged.
- **Files modified:** `legal-screens.test.tsx`, `page-footer.test.tsx`, `app.test.tsx`
- **Verification:** the tests fail on a wrong key and pass with the right one; the lint of the import boundaries
  passes
- **Committed in:** `6be790b`, `7d37410`

**2. [Rule 1 - Bug] The two document screens were a copied block for the duplication check**
- **Found during:** Task 1 (the duplication check after the first passing run)
- **Issue:** Two screens that each read their texts and listed their five sections had the same first 11 lines,
  which the duplication check reports, and each held logic of its own, which rule F-34 forbids for a variant.
- **Fix:** `useDocumentProps(name)` in `document-screen.tsx` reads the title, the draft note, the five sections
  and the version of a document by its name. `TermsScreen` and `PrivacyScreen` are one line each:
  `<DocumentScreen {...useDocumentProps("terms")} />`. `DocumentScreen` keeps the props the plan gives it.
- **Files modified:** `document-screen.tsx`, `terms-screen.tsx`, `privacy-screen.tsx`
- **Verification:** `pnpm run duplication` finds 0 clones; the 8 tests pass; the keys stay typed (the type check
  fails on a key the English file does not hold)
- **Committed in:** `5111d5f`

**3. [Rule 3 - Blocking] The tooling test imports the file of the constant, not the index of the module**
- **Found during:** Task 1 (writing the tooling test)
- **Issue:** The tooling tests belong to the TypeScript project that resolves modules the Node way, where a
  relative import carries its file extension. The index of a module under `src/` writes none, so importing
  `src/shared/legal/index.ts` from `tooling/` fails that project's type check (TS2835, checked).
- **Fix:** The test imports `../src/shared/legal/document-versions.ts`, the file that holds the constant and
  imports nothing. The import boundaries cover `src/` only; code under `src/` still uses the index.
- **Files modified:** `tooling/document-versions.test.ts`
- **Verification:** `pnpm run typecheck` passes; the test passes
- **Committed in:** `6be790b`

**4. [Rule 1 - Bug] Two fixes of the new tests ride in the implementation commits**
- **Found during:** Task 1 and Task 2 (the first passing runs)
- **Issue:** The duplication check reported the hook that clears the saved language followed by the first test,
  the same lines as in `app.test.tsx`. The test "the footer marks the open document" read the hover color on the
  first link, because the click of the test before it leaves the pointer there.
- **Fix:** The hook moved above the helpers of `legal-screens.test.tsx`. The look test first moves the pointer to
  the footer's own padding. The footer test also restores its fetch spy in a `finally` block and clears the saved
  language in the one test that changes it.
- **Files modified:** `legal-screens.test.tsx`, `page-footer.test.tsx`
- **Verification:** 0 clones; 65 of 65 tests pass
- **Committed in:** `5111d5f`, `56c92f1`

---

**Total deviations:** 4 auto-fixed (2 blocking, 2 bugs)
**Impact on plan:** No file outside the plan's list was changed and no check was weakened. The public parts are
the ones the plan names, plus the hook `useDocumentProps` inside the feature.

## Files changed outside the plan's list

None. The 17 changed files are the 17 files of the plan's list.

## Issues Encountered

- **The shared browser port of the component tests was taken twice** by a run of another worktree; the run ended
  with "no tests". Each time the same command was run again after a wait and passed. Nothing was stopped.
- **`ACCT-08` is not marked complete by this plan.** Other plans of the phase declare the same requirement, so the
  ready check reports it as blocked until they finish. `REQUIREMENTS.md` is unchanged.

## For the owner

- The texts of both documents are stand-ins (`.planning/QUESTIONS.md`, entries 26 and 27). Both pages ship them
  with the draft note until the final legal texts replace the translation texts.
- When a final text replaces a draft, its version name changes in `src/shared/legal/document-versions.ts` and in
  the backend's settings file in one pull request.

## User Setup Required

None - no external service configuration required.

## Known Stubs

None. The document texts are stand-ins by design and are listed under "For the owner".

## Next Phase Readiness

- The sign-up screen can import `documentVersions` and link to `/terms` and `/privacy`.
- The browser tests of `e2e/` were not run by this plan; the plan that runs them meets the footer on every page.
- The page header's TSDoc still says the header holds no link; that is true until the plan that adds the account
  items changes the header.

## Self-Check: PASSED

- The 12 created files exist on disk.
- The four task commits `6be790b`, `5111d5f`, `7d37410` and `56c92f1` are ancestors of the branch head.
- Every acceptance criterion of both tasks and both verify commands were run again at the branch head and pass.

---
*Phase: 02-accounts*
*Completed: 2026-12-31*
