# Phase 1 — UI Review

**Audited:** 2026-12-30
**Baseline:** `01-UI-SPEC.md` (approved design contract)
**Screenshots:** not captured (unattended run: no server was started, by the rules of the run)
**Interaction captures:** off (no server; every interaction finding below is derived from code)

Method: a read of the source under `src/frontend/user-app/src` (paths below are relative to that folder unless they
start with another folder). No test suite was run and no source file was changed. Contrast ratios were calculated
again from the token values of `app/global.css` with the WCAG relative-luminance formula. Findings marked
**[browser]** are conclusions from code that need a look in a real browser before they are acted on.

---

## Pillar Scores

| Pillar | Score | Key Finding |
|--------|-------|-------------|
| 1. Copywriting | 3/4 | All 15 texts match the contract in both languages; an unknown address and a render error fall to the router's built-in English texts, and the document title is a second literal in `index.html` |
| 2. Visuals | 3/4 | Hierarchy and structure match; the status message has no width cap (up to about 790 px under a 560 px sentence), and a running "Try again" has no visible cue besides the disabled button |
| 3. Color | 4/4 | Tokens only, accent on exactly the three reserved uses, every ratio of the contract confirmed; the 1.60:1 select border is the contract's accepted limit |
| 4. Typography | 4/4 | Exactly 13 / 15 / 32 px and 400 / 700; the only open point is the font file the contract defers |
| 5. Spacing | 4/4 | Every new value is 4, 8, 16 or 24 px as declared; the dot's vertical place depends on the `lh` unit |
| 6. Experience Design | 3/4 | All four states are built and tested; the query asks again on window focus and reconnect (contract: once), no not-found or error screen, and two screen-reader gaps around "Try again" |

**Overall: 21/24**

No BLOCKER was found: no defect in the code stops a user from reading the screen, switching the language or
retrying. Every finding below is a WARNING.

---

## Top 3 Priority Fixes

1. **The status query asks again on window focus and on reconnect** (`app/query-client.ts:8-12`,
   `features/start/start-screen.tsx:144`) — the contract says "asks the backend once when it opens. There is no
   timer and no polling". With the library defaults (`staleTime` 0, `refetchOnWindowFocus` and `refetchOnReconnect`
   on) a return to the tab sends a request; a "ready" line can turn into an alert without any user action, and in a
   failure state the button goes disabled by itself — set `refetchOnWindowFocus: false` and
   `refetchOnReconnect: false` (in the query options of the status, or as client defaults), and add a component
   test that a focus event sends no request. **[browser]**
2. **No not-found screen and no error screen** (`app/router.tsx:21`) — the router is created with no
   `defaultNotFoundComponent` and no `defaultErrorComponent`, so any address other than `/` and any render error
   show the router's built-in English texts under the header, in both interface languages. This breaks "every text
   a user reads comes from the translation files", and `local/no-literal-text` cannot see it because the text is in
   a package — add both components with texts in `common` (two languages), and a test for an unknown address.
   **[browser]** (confirm what the pinned router version renders)
3. **The result of "Try again" can be silent for a screen reader** (`features/start/start-screen.tsx:114`,
   `:122`) — (a) on success the `alert` node is replaced by a new `status` node that already holds its text
   (`key={role}`); a live region inserted with content is often not announced, and focus has gone to the document
   (the contract's known limit), so the user hears nothing; (b) when the retry fails with the same kind the text
   does not change, so nothing is announced either; (c) while the request runs (up to 30 s, see
   `api/transport.ts:27-31`) nothing says that it runs — keep one `status` container mounted for the whole life of
   the screen and put the alert beside it, and mark the running request (`aria-busy` on the block, or
   `aria-disabled` instead of `disabled` so focus stays on the button). **[browser]** with a screen reader

Further fixes, in order:

4. **Cap the status message** (`features/start/start-screen.module.css:36-39`) — the longest text (Spanish
   `request.invalidResponse`, 105 characters) runs as one line of about 790 px in a 1120 px box, under a sentence
   capped at 560 px. Add `max-width: 560px` to `.status` (or to `.message` and `.trace`). **[browser]**
5. **Read the document title from one place** (`index.html:6`, `shared/i18n/locales/*/common.json:2`) — row 1 of
   the contract lists the document title with the texts that live in the translation files; today it is a second
   literal that no check compares with `productName`. Either set `document.title` from `productName` after
   `initI18n()`, or add a check that the two are equal.
6. **Give the dot a fallback offset** (`features/start/start-screen.module.css:23`) — in a browser without the `lh`
   unit (before Chrome 109, Firefox 120, Safari 16.4) the whole declaration is dropped and the dot sits at the top
   of the line box. The app declares no browser support list. Put `margin-top: 8px` before the `calc` line (15 px ×
   1.55 = 23.25 px; (23.25 − 8) / 2 ≈ 7.6 px). **[browser]**
7. **Prove the keyboard contract** (`shared/i18n/language-switcher.test.tsx`, `e2e/language.spec.ts`) — no test
   presses Tab or an arrow key. The contract rows "the select is the first control in the tab order" and "arrow
   keys change it" rest on native behaviour only. One e2e test: Tab, expect the select focused, ArrowDown, expect
   Spanish.

---

## Detailed Findings

### Pillar 1: Copywriting (3/4)

Passed, with evidence:

- All 15 rows of "All texts" match character for character in `locales/en/common.json`, `locales/es/common.json`,
  `locales/en/start.json` and `locales/es/start.json`: the single-character ellipsis in row 7, full stops on
  sentences and none on the title, the labels and the button, and one placeholder `{{traceId}}` in row 15 of both
  languages.
- No screen text is a literal in a component. `app/page-header.tsx:20`, `shared/i18n/language-switcher.tsx:31,36`
  and `features/start/start-screen.tsx:69-75,119,123,151-152` read every text by key. The option names come from
  each language's own file and carry `lang` (`language-switcher.tsx:35-36`), as the contract asks.
- The mapper returns a kind and a trace id only (`api/request-display-state.ts:48-60`); no `title` or `detail` of a
  problem has a path to the page.
- The only string literal with letters in a `.tsx` file is the thrown developer error in `app/main.tsx:10`, which
  no user reads.

Findings:

- WARNING — **Built-in router texts are reachable** (`app/router.tsx:21`). See priority fix 2. A user who opens a
  mistyped address in Spanish gets the header in Spanish and an English line that no translation file holds.
- WARNING — **The document title is a duplicate literal** (`index.html:6`). See fix 5. The lint rule covers
  `src/**/*.tsx` only (`eslint.config.ts:360-366`), so `index.html` is outside every text check; `e2e/app.spec.ts:10`
  pins the title's value but not its source.
- Note (contract wording, not a build defect): when both the first request and its automatic re-ask are aborted,
  the line says "The server failed to answer" (`start-screen.tsx:146`), although the server was never the cause.
  The contract asks for exactly this.
- Note for the owner: the Spanish button is an infinitive ("Volver a intentar") while the sentences use the "tú"
  imperative ("Vuelve a intentarlo"). Both are the contract's drafts; a reader of Spanish should confirm them.

### Pillar 2: Visuals (3/4)

Passed: one `h1` through `PageTitle` (32 px / 700 / `--bright`) is the focal point; the header is a `header`
element with a `span` for the product name, no heading and no link (`app/page-header.tsx:18-23`); the dot is
`aria-hidden` (`start-screen.tsx:113`); there is no icon-only control; the header row and the page box share
`--gutter` and `--box-w` (`app/page-header.module.css:2,13-14`, `app/root-layout.module.css:2,6-7`), so the product
name and the title start on one vertical line.

Findings:

- WARNING — **No width cap on the status message** (`start-screen.module.css:36-39`). See fix 4. The contract caps
  only the sentence, so this is not a contract breach, but the block reads as two different measures. **[browser]**
- WARNING — **A running "Try again" has one visual cue only**: the grey disabled button
  (`start-screen.tsx:122`, `shared/ui/button.module.css:53-59`). The message, still worded as a failure, stays for
  up to 30 s. The contract forbids a spinner and keeps the message, so the fix belongs to the contract first
  (for example the checking text beside the kept message). **[browser]**
- WARNING — **Dot position depends on `lh`** (`start-screen.module.css:23`). See fix 6.
- **[browser]** to confirm, none expected to fail from code: the wrap of the header at 320 px in Spanish
  ("Idioma" is shorter than "Language", so English is the wider case); the Spanish title at 32 px in a 272 px
  column (longest word "currículums"); the native select's height, border and radius in Firefox and WebKit, which
  the contract leaves to the engine; the page in Windows forced-colors mode, where the dot's background is replaced
  (the text still says the state).

### Pillar 3: Color (4/4)

- No hard-coded colour in the new CSS modules: `page-header.module.css`, `language-switcher.module.css` and
  `start-screen.module.css` use `var(--token)` only, and `global.css` has no new token.
- Accent use is exactly the reserved list: the button background (existing `Button`), the global `:focus-visible`
  ring (`global.css:63-66`, not overridden by any new rule), and the select border on hover
  (`language-switcher.module.css:25-27`). The product name, the title, the texts and the dot are not blue.
- Status colours are on the dot only (`start-screen.module.css:25,28-34`); the text keeps `--text`.
- 60/30/10: `--bg` on `body`, `--surface` on the header bar and the select, blue only in a failure state, on focus
  or on hover.

Ratios, calculated again; all equal the contract's table:

| Pair | Ratio |
|------|-------|
| `--text` on `--bg` / `--surface` | 13.55 / 14.65 |
| `--bright` on `--bg` / `--surface` | 17.12 / 18.51 |
| `--muted` on `--bg` / `--surface` (label, trace id, 13 px) | 6.16 / 6.66 |
| `--on-blue` on `--blue` / `--blue-hover` | 5.90 / 7.38 |
| `--blue` ring on `--bg` / `--surface` | 5.46 / 5.90 |
| `--green` / `--red` / `--muted` dot on `--bg` | 5.26 / 5.20 / 6.16 |
| Disabled button: `--text` on `--line-strong` (not in the contract's table) | 9.17 |
| `--line-strong` select border on `--surface` | 1.60 |

Findings:

- WARNING (accepted by the contract) — **the select border is 1.60:1** (`language-switcher.module.css:17`), under
  the 3:1 of WCAG 1.4.11. The contract records it as a known limit until UX-01 of v2. It is listed so it is not
  lost; `--switch-off` (`#8a929d`) is an existing token that would pass, if the owner wants it sooner.
- Note — the hover border (`--blue` against the resting `--line-strong`: 3.70:1) is a colour-only change. It is a
  pointer nicety; keyboard users get the focus ring.

### Pillar 4: Typography (4/4)

- Sizes in new CSS: 15 px (`page-header.module.css:19`), 13 px (`language-switcher.module.css:8`,
  `start-screen.module.css:44`), and 32 px through `PageTitle`. Weights: 700 (`page-header.module.css:20`) and 400
  (`language-switcher.module.css:9`). Nothing else.
- Body text, the status message and the select inherit 15 px / 1.55 from `body` (`font: inherit` at
  `language-switcher.module.css:21`). The trace line sets the size and the colour and inherits weight 400 and line
  height 1.55.
- No italic, underline, upper-case transform or letter-spacing anywhere in the new modules.

Findings:

- WARNING (accepted by the contract) — **"Noto Sans" is named but not shipped** (`global.css:56`), so every
  machine without the font shows its own sans-serif, with other widths. The wrap points of the header and of the
  Spanish title therefore differ per machine. **[browser]** on one machine with the font and one without.
- Note — the `h1` has no `overflow-wrap`. No word of the two titles is long enough to overflow at 320 px, so
  nothing breaks today; a later, longer title in a third language could.

### Pillar 5: Spacing (4/4)

Every value against the contract:

| Where | Value | Contract |
|-------|-------|----------|
| Header padding (`page-header.module.css:2`) | 8 px / `--gutter` | sm / lg |
| Header row gap (`:12`) | 8 px row, 16 px column | sm / md |
| Label to select (`language-switcher.module.css:4`) | 8 px | sm |
| Select side padding (`:16`), height (`:15`), radius (`:18`) | 8 px, 40 px, 6 px | as declared |
| Title to sentence (`start-screen.module.css:3`) | 8 px | sm |
| Sentence to status block (`:10`) | 24 px | lg |
| Dot to message (`:16`), dot size (`:21-22`) | 8 px, 8 px | sm |
| Message to trace line (`:42`) | 4 px | xs |
| Status text to button (`:50`) | 16 px | md |
| Sentence measure (`:2`) | 560 px | as declared |

No 12 px value survived the sample screen, no arbitrary value, and `button.module.css` is unchanged.

Findings:

- WARNING — the only computed value, `calc((1lh - 8px) / 2)` (`start-screen.module.css:23`), has no fallback.
  See fix 6.
- Note — the controls are 40 px high. That meets the contract and WCAG 2.5.8 (24 px); it is under the 44 px that
  touch guidelines advise, which matters when the app is used on a phone. Outside this contract.

### Pillar 6: Experience Design (3/4)

State coverage of the status line, from `features/start/start-screen.tsx`:

| State | Built | Evidence |
|-------|-------|----------|
| Checking | yes | `kind = answer?.kind ?? "checking"` (`:105`), `role="status"`, grey dot, no button |
| Ready | yes | `answerOf` (`:37`), `role="status"`, green dot via `data-tone` (`:113`) |
| Not ready | yes | an answer, not an error (`:37`), `role="alert"`, red dot, button, trace id only when present |
| Failed, four kinds | yes | `useStatusMessage` (`:72-75`), trace id line outside the region (`:118-120`), button outside it (`:121-125`) |
| Retry running | yes | `disabled={isAsking}` (`:122`); `useLastAnswer` keeps the message (`:50-56`) |
| Aborted request | yes | `use-abort-reask.ts:51-61`, one re-ask, then the `failed` kind |
| Storage that fails | yes | `shared/i18n/instance.ts:17-23` |
| First paint in the resolved language | yes | `await initI18n()` before the render (`app/main.tsx:13`); `lang` follows (`instance.ts:33-38,48`) |

Language select: a native `select` with a `label` bound by `useId` (`language-switcher.tsx:19,30,33`), no custom
menu, fixed option order from `resources.ts:9`, `lang` on each option. It is the first focusable element of the
page, because the header precedes `main` (`app/root-layout.tsx:17-18`). The focus ring is the global rule and no
module removes it.

Findings:

- WARNING — **Requests the contract does not allow** (`app/query-client.ts:8-12`). See priority fix 1. This is the
  one place where the built behaviour and the Interaction Contract differ.
- WARNING — **No not-found and no error component** (`app/router.tsx:21`), and no error boundary anywhere in
  `src`. See priority fix 2. A render error in any later screen takes the page to the router's default.
- WARNING — **Announcements around "Try again"** (`start-screen.tsx:114,122`). See priority fix 3. The first-load
  path is sound: the `status` node exists from the first render and its text changes inside it, and a new `alert`
  node is announced on insertion.
- WARNING — **Focus while the button is disabled** (`start-screen.tsx:122`). A focused native button that becomes
  `disabled` loses keyboard focus in some engines, so a keyboard user who retried and failed again may have to Tab
  back to the button. The contract lists the loss of focus only for the success case. **[browser]** in Chromium,
  Firefox and WebKit.
- WARNING — **Long silent waits.** One call can take up to 30 s (`api/transport.ts:27-31`: 10 s per attempt, two
  retries). For that time the first load shows a static "Checking the service…" and a retry shows a disabled
  button, with no change on the screen. The contract forbids animation; this is a point for the owner's design.
- WARNING — **The keyboard contract has no test.** See fix 7.
- Note — a page whose script fails to load is blank: `index.html` has no `noscript` text. Outside this contract.
- No destructive action exists, so no confirmation is needed. Registry audit: skipped, the app has no
  `components.json` and the contract names no registry.

---

## Needs a look in a real browser

1. Return to the tab after it lost focus, in the ready state and in a failure state: is a request sent (fix 1)?
2. Open `/anything` in Spanish: what does the page show (fix 2)?
3. "Try again" with a screen reader: success, the same failure again, and the wait in between (fix 3); where
   keyboard focus is after each.
4. The failure states in Spanish at 1280 px: the width of the message against the sentence (fix 4), and the trace
   id line under it.
5. The header at 320 px and around 360 to 420 px in both languages; the Spanish title at 320 px.
6. The select in Firefox and WebKit: height, border, radius, the hover border, the focus ring on `--surface`.
7. The dot beside the first line of a wrapped message, in each engine (fix 6).
8. A machine without "Noto Sans".

---

## Files Audited

Under `src/frontend/user-app/`:

- `index.html`
- `src/app/global.css`, `main.tsx`, `app.tsx`, `router.tsx`, `query-client.ts`, `root-layout.tsx`,
  `root-layout.module.css`, `page-header.tsx`, `page-header.module.css`
- `src/shared/i18n/language-switcher.tsx`, `language-switcher.module.css`, `i18n-provider.tsx`, `instance.ts`,
  `resources.ts`, `detect-language.ts`, `locales/en/common.json`, `locales/es/common.json`,
  `locales/en/start.json`, `locales/es/start.json`
- `src/features/start/start-screen.tsx`, `start-screen.module.css`, `use-abort-reask.ts`
- `src/shared/ui/button.tsx`, `button.module.css`, `primary-button.tsx`, `page-title.tsx`, `page-title.module.css`
- `src/api/request-display-state.ts`, `service-status-query.ts`, `transport.ts`
- `eslint.config.ts` and `tooling/eslint-rules/no-literal-text.ts` (the scope of the text rule only)

Context read: `01-UI-SPEC.md`, `01-CONTEXT.md`, `01-02-SUMMARY.md`, `01-12-SUMMARY.md`, `01-13-SUMMARY.md`,
`src/frontend/AGENTS.md`.
