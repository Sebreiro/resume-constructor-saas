# Phase 2 — UI Review

**Audited:** 2026-12-31
**Baseline:** `02-UI-SPEC.md` (approved design contract), with the decisions of `02-CONTEXT.md`
**Screenshots:** not captured (no server was started, by the rules of the run; no capture folder was made)
**Interaction captures:** off (no server; every interaction finding below is derived from code)

Method: a read of the source under `src/frontend/user-app/src` (paths below are relative to that folder unless they
start with another folder): the components, the CSS modules and the translation files. No test suite was run, no
server was started and no source file was changed. The 79 text rows of the contract were compared with the values
of the translation files by a script. Findings marked **[person]** are conclusions from code that only a person
looking at the pages, or listening with a screen reader, can settle.

Facts taken as given, seen earlier in a real window, in Spanish, wide and at 320 px: the sign-up form refuses a
missing consent with a red line under the box; the inbox view shows after sign-up; the verification link verifies
and its fragment leaves the address; sign-in ends on the account page with the address shown; at 320 px the header
wraps into three rows with no sideways scroll; the forgot-password page fits at 320 px.

Severity: **blocker** stops a user from finishing a task; **major** is a visible difference from the contract;
**minor** is a difference that is small, hard to reach or accepted by the contract.

---

## Pillar Scores

| Pillar | Score | Key Finding |
|--------|-------|-------------|
| 1. Copywriting | 4/4 | All 79 text rows match the translation files character for character in English and Spanish; no defect, three points for the owner's reading |
| 2. Visuals | 3/4 | The form message of the inbox view has no width cap: a result of about 110 characters runs as one line under text capped at 560 px |
| 3. Color | 4/4 | Tokens only, accent on exactly the five reserved uses; the 1.60:1 input border is the contract's accepted limit |
| 4. Typography | 4/4 | Exactly 13 / 15 / 32 px and 400 / 700; two "stays on one line" and "every text wraps" rules rest on the present texts, not on CSS |
| 5. Spacing | 4/4 | Every gap is 4, 8, 16, 24 or 32 px as declared; the row gap inside the `nav` is 0 where the contract's 8 px would apply, in a case no present text reaches |
| 6. Experience Design | 3/4 | Every state of the contract is built; four small gaps: a `failed` text that loses its trace id, a consent box that comes back ticked, a shown password without the text-input guards, alerts that are on the page at first paint |

**Overall: 22/24**

No blocker was found. One major finding, nine minor findings, and four matters of taste that are not counted as
defects.

---

## Top 3 Priority Fixes

1. **Cap the form message of the inbox view** (major, `features/account/inbox-view.tsx:142`,
   `shared/ui/form-message.module.css:1-3`) — the result of "Send the e-mail again" (row 30 or 43, about 110
   characters, roughly 850 px at 15 px) is a direct child of the `section`, so in a wide window it is one line
   across most of the 1120 px box, under two sentences capped at 560 px — wrap the buttons, the form message and
   the link of the inbox view in one block with `max-width: 560px` (or give the message that cap in
   `account-pages.module.css` and pass a class). **[person]** to confirm the look at 1280 px and wider.
2. **Keep the trace id when a problem with a code is shown as the `failed` text** (minor,
   `api/request-display-state.ts:42`, `features/account/form-texts.ts:223` and `:250`) — a problem that has a code
   but no text of its own (a missing request header, a field error for a field the screen does not have, a code
   that has no text on that page) shows "The server failed to answer" with no trace id line, though the server
   sent one; these are the cases where the line is needed most — carry `traceId` in the `problem` kind of the
   display state and add `traceIdLine` to the `failedProblem` that `toFormProblem` and `refusedProblem` return.
3. **Decide and record whether the consent box comes back ticked** (minor,
   `features/account/sign-up-screen.tsx:37`) — after "Use another address" the sign-up form opens with the consent
   ticked (`initialConsent={lastAddress !== undefined}`); the contract says only "the address kept and the password
   empty" for that return, and "not ticked at first" for the box — either pass `initialConsent={false}`, or add
   the sentence to the contract and to `QUESTIONS.md`, because the tick is the proof of consent for the second
   address.

Further fixes, in order:

4. **Guard a password that is shown as text** (minor, `shared/ui/password-field.tsx:35`) — add
   `autoCapitalize="none"`, `autoCorrect="off"` and `spellCheck={false}` to the field, so a phone keyboard does not
   capitalise or correct a readable password and no spelling service reads it.
5. **Make "on one line" a rule of `Button`** (minor, `shared/ui/button.module.css:1-14`) — add
   `white-space: nowrap` to `.button` and drop it from `.submit` and `.retry`.
6. **Let a title break** (minor, `shared/ui/page-title.module.css:1-7`) — add `overflow-wrap: anywhere`.
7. **Give the `nav` the header's row gap** (minor, `app/account-nav.module.css:5`) — `gap: 8px 16px`.

---

## Detailed Findings

Each finding: pillar, severity, file and line, the difference from the contract, the fix.

### Pillar 1: Copywriting (4/4)

Passed, with evidence:

- A script read rows 1 to 79 of "All texts" and looked for each English and each Spanish text among the values of
  `locales/en|es/account.json`, `common.json` and `legal.json`: 79 rows, 0 missing. That covers the single-character
  ellipsis (rows 5, 7, 52), the link marks of rows 21, 24 and 37, and the placeholders `{{min}}`, `{{max}}`,
  `{{email}}` and `{{version}}`.
- The footer links read `legal:terms.title` and `legal:privacy.title` (`app/page-footer.tsx:26,29`), so each link
  is the title of the page it opens, as rows 56 and 57 ask.
- Codes to texts follow "Which answer shows which text" (`features/account/form-texts.ts:81-145`): wrong address
  or password, not verified, documents changed, too many attempts, the link text per page (row 49 on reset, row 53
  on verify), the general field text for any other field code. Numbers come from the server's field error first
  and from the app's constant second (`form-texts.ts:163-168`).
- No sentence of the server has a path to the page: the display state holds a kind, a code and field codes only
  (`api/request-display-state.ts:12-22`).

Findings: no defect. For the owner's reading, as drafts of the contract and not as build defects:

- Taste — the header link is "Sign up" and the submit button is "Create account" in English, while Spanish uses
  "Crear cuenta" for both (rows 2 and 22).
- Taste — `/sign-in` shows "Iniciar sesión" three times: the header link, the title and the button (rows 1, 32, 33).
- Taste — Spanish "Volver a intentar" (button, infinitive) beside "vuelve a intentarlo" (sentences), carried over
  from Phase 1.

### Pillar 2: Visuals (3/4)

Passed: every screen is one `section` with one `h1` through `PageTitle`; a view has at most one filled button
(the submit button, or "Try again"); the secondary actions are tonal (`inbox-view.tsx:135-140`,
`sign-in-resend.tsx:49`, `verify-email-resend.tsx:24`); the header holds the `nav` and, after and outside it, the
switcher (`app/page-header.tsx:43-46`); the footer is a `footer` with two links and no `nav`
(`app/page-footer.tsx:23-32`); the dots are CSS pseudo-elements, so assistive technology does not see them; the
forms sit on `--bg` with no card. Header row, page box and footer row share `--gutter` and `--box-w`, so the product
name, the title and the first footer link start on one vertical line.

Findings:

- **Major** — `features/account/inbox-view.tsx:142` with `shared/ui/form-message.module.css:1-3`. Contract: "Two
  widths cap the content", 400 px for a form message and 560 px for a sentence. Built: in the inbox view the form
  message is outside any capped block, so it is as wide as the page box. See priority fix 1. **[person]**
- Minor — `features/account/sign-in-screen.tsx:170`, `forgot-password-screen.tsx:38`, `inbox-view.tsx:143`
  (`account-pages.module.css:39-45`). Contract: the links under a form belong to the 400 px form column. Built:
  the block of links is outside the `form` and has no cap. Nothing shows today, because the longest line (row 37 in
  Spanish) is far shorter than 400 px. Fix: `max-width: 400px` on `.links`.
- Taste, **[person]** — the `nav` is not rendered until the session answer is there (`app/account-nav.tsx:73-75`),
  as the contract asks ("No skeleton"). At 320 px the header then grows from two rows to three, and the page under
  it moves down by about 48 px on every first load. The sign-out failure line moves the page the same way.
- Taste, **[person]** — the inbox view has two tonal buttons and no filled one, so no element is the action anchor
  of that view. The contract asks for exactly this.

### Pillar 3: Color (4/4)

- No hard-coded colour and no `outline` rule in any module of this phase (a search of every `*.module.css` for
  `#`, `rgb(` and `outline` finds only the unused `.outlined` class name). `global.css` has no new token.
- Accent, the five reserved uses and nothing else: the filled button (`shared/ui/button.module.css:16-23`); the
  global focus ring (`app/global.css:63-66`); the input border under the pointer, with red kept for an input with
  an error (`shared/ui/text-field.module.css:27-34`); the text link, also after a visit
  (`shared/ui/text-link.module.css:1-9`); the fill of a ticked box (`shared/ui/checkbox-field.module.css:18`).
- Not blue: the product name (`--bright`, `app/page-header.module.css:17-24`), the header items (`--text`, and
  `--muted` while "Sign out" waits, `app/account-nav.module.css:8-33`), titles, labels, messages, tonal buttons.
- Status colours: the dot (`form-message.module.css:14-31`, `account-nav.module.css:45-54`), the border of an input
  with an error and the text of an error line (`field-error-line.module.css:3`). Messages keep `--text`.
- The waiting look applies to `aria-disabled="true"` and wins over both hover rules by its place in the file
  (`button.module.css:53-61`).

Findings:

- Minor (accepted by the contract) — `shared/ui/text-field.module.css:20`. The input border is `--line-strong`,
  1.60:1 on `--surface`, under the 3:1 of WCAG 1.4.11. The contract keeps it until UX-01 of v2; `--switch-off`
  would pass.
- **[person]** — the ticked box and its tick are the browser's own drawing under `accent-color`; the look differs
  between Chromium, Firefox and WebKit. A box with an error has no red cue of its own, only the line under it.

### Pillar 4: Typography (4/4)

- Sizes in the modules of this phase: 13 px (labels, hints, error lines, the trace id line, the term of the
  account pair, the `small` text link), 15 px (header items, product name; everything else inherits it), 32 px
  through `PageTitle`. Weights: 400 and 700 only. The input sets `font: inherit` (`text-field.module.css:24`).
- Underline only on a link: always on a text link, under the pointer and on the current page for a header item
  (`account-nav.module.css:25-28`), under the pointer for the product name. No italic, no transform, no
  letter-spacing.
- `overflow-wrap: anywhere` on every line that can hold an address or a trace id: the sentences of the views, the
  account value, labels, hints, error lines, the form message and its trace id line.

Findings:

- Minor — `shared/ui/button.module.css:1-14`, used at `features/account/inbox-view.tsx:135-140` and
  `sign-in-resend.tsx:49`. Contract: "a button grows with its label, on one line". Built: only `.submit` and
  `.retry` set `white-space: nowrap`; the tonal buttons of the inbox view and of sign-in rely on their labels being
  shorter than the column. At 320 px the longest ("Volver a enviar el correo") still fits. See fix 5.
- Minor — `shared/ui/page-title.module.css:1-7`. Contract: "Every text wraps", "No text is … clipped". Built: the
  `h1` has no `overflow-wrap`. The longest words of the present titles ("Verificación", "electrónico") fit in the
  272 px column at 32 px by estimate. See fix 6. **[person]** at 320 px, in Spanish, on a machine without
  "Noto Sans".
- Carried over from Phase 1 and accepted: no font file is shipped, so widths and wrap points differ per machine.

### Pillar 5: Spacing (4/4)

Every value against the contract:

| Where | Value | Contract |
|-------|-------|----------|
| Label to input (`text-field.module.css:8`); input to error line (`field-error-line.module.css:2`); error to hint (`text-field.module.css:37`) | 4 px | xs |
| Field's last line to "Show password" (`password-field.module.css:4`) | 8 px | sm |
| Box to label text (`checkbox-field.module.css:10`); box 16 px (`:15-16`) | 8 px | sm |
| Field to field (`account-pages.module.css:11`) | 16 px | md |
| Title or sentence to the first field (`:5`); consent above (`sign-up-screen.module.css:2`); submit (`account-pages.module.css:16`) | 24 px | lg |
| Submit to form message (`form-message.module.css:2`); message to trace id (`:34`) | 16 px, 4 px | md, xs |
| Links under a form (`account-pages.module.css:43-44`, `sign-up-screen.module.css:6`) | 16 px | md |
| Title to sentence (`account-pages.module.css:22`); first to second sentence (`:28`); text to buttons (`:36`); buttons (`:35`) | 8, 16, 24, 8/16 px | sm, md, lg |
| Status block under the title on `/verify-email` and `/account` | 8 + 16 = 24 px | lg |
| Account pair (`account-screen.module.css:17,27`) | 24 px, 4 px | lg, xs |
| Header padding, row and group gaps (`page-header.module.css:2,12,34`); failure line (`account-nav.module.css:40`) | 8 px, 8/16 px, 8 px | sm, md |
| Footer padding, gaps (`page-footer.module.css:2,9`); gap above it (`root-layout.module.css:2`) | 16 px, 8/16 px, 32 px | md, sm, xl |
| Input: height, side padding, radius (`text-field.module.css:18-21`) | 40, 8, 6 px | as declared |

Both dots have a pixel fallback before the `lh` line (`form-message.module.css:18-19`,
`account-nav.module.css:49-50`), which was fix 6 of the Phase 1 review.

Findings:

- Minor — `app/account-nav.module.css:5`. Contract: header items 16 px apart, 8 px row gap of a wrapped header.
  Built: `gap: 0 16px`, so two account items that wrapped inside the `nav` would touch. The `nav` wraps inside
  itself only when it is wider than the window, which no present text reaches at 320 px. See fix 7.
- Taste — the 24 px above a status block is made of two rules in two modules: 8 px on the wrapper
  (`account-screen.module.css:6`; `.text` reused as a wrapper at `verify-email-screen.tsx:164`) and the 16 px of
  a filled form message. It is right today and breaks silently if either rule changes. A wrapper with
  `margin-top: 24px` and a message without its own margin would say it in one place.
- Note — the 32 px above the footer is `margin-bottom` of `main` (`root-layout.module.css:2`), where the contract
  writes `margin-top` of the footer. The result on the page is the same.

### Pillar 6: Experience Design (3/4)

State coverage, from code:

| Contract | Built | Evidence |
|----------|-------|----------|
| Checks only on submit; no request after a failed check | yes | `use-form-request.ts:185-194`, `field-checks.ts:58-100` |
| Focus on the first failed field; a new `alert` when focus is already there | yes | `use-error-lines.ts:95-102,120`, `shared/ui/field-error-line.tsx:31` |
| An error line leaves when its field changes | yes | `use-error-lines.ts:110-112` |
| One mounted `status`; a new `alert` per answer; the old problem gone while a request runs | yes | `shared/ui/form-message.tsx:60-69`, `use-form-request.ts:167-174` |
| `aria-busy` on the form or block; `aria-disabled`, never `disabled`; a second press sends nothing | yes | `sign-up-form.tsx:284,291`, `inbox-view.tsx:134-135`, `use-form-request.ts:163-165` |
| Field codes of the server on their fields; a field the screen lacks shows `failed` | yes | `form-texts.ts:204-224` |
| Sign-in: "Send the e-mail again" for the answered address; leaves on submit and on a change of the e-mail field | yes | `sign-in-screen.tsx:60-62,69,84-86` |
| Inbox view; "Use another address" keeps the address | yes | `inbox-view.tsx:84-104`, `sign-up-screen.tsx:37`, `forgot-password-screen.tsx:35` |
| Reset: link view with no token; done view after the session answer | yes | `reset-password-screen.tsx:250`, `api/account-calls.ts:151` |
| Verify: one request per open; "Try again"; the small form | yes | `verify-email-screen.tsx:92-101,167-179` |
| Account: title in all three states; the last answer stays | yes | `account-screen.tsx:166-171` |
| Header: no `nav` until the answer; visitor's links on failure; sign-out states and failure line | yes | `app/account-nav.tsx:73-113`, `app/sign-out-button.tsx:63-83` |
| Focus on the title after a move, a new view, a sign-out, "Try again"; none on a first load | yes | `app/focus-after-move.ts:22-37`, `inbox-view.tsx:88-92`, `reset-password-screen.tsx:77-81`, `verify-email-screen.tsx:105-107`, `account-screen.tsx:158-162` |
| Session asked once | yes | `api/session-query.ts:26-27` |
| Keyboard use proved in a browser | yes | `e2e/keyboard.spec.ts:184-284` (seven tests; not run in this audit) |
| Not-found and error screens with translated texts (Phase 1 fix 2) | yes | `app/router.tsx:167-168` |

Input attributes match the contract: `type="email"`, `inputMode`, `autoCapitalize`, `spellCheck`
(`email-field.tsx:28`); `username` on sign-up and sign-in, `email` on forgot and verify; `new-password` and
`current-password`; no `maxLength`; `noValidate` on every form; no placeholder.

Findings:

- Minor — `api/request-display-state.ts:42`, `features/account/form-texts.ts:223,250`. Contract: the trace id line
  is shown under the four request texts "when the server sent a trace id". Built: a problem with a code drops the
  trace id, so the `failed` text shown for a code without a text of its own has no line. See priority fix 2.
- Minor — `features/account/sign-up-screen.tsx:37`. The consent box is ticked when the form comes back from the
  inbox view. The contract does not say it; CONTEXT says "not ticked at first". See priority fix 3.
- Minor — `shared/ui/password-field.tsx:35`. A shown password is an `input type="text"` with no
  `autoCapitalize`, `autoCorrect` or `spellCheck` setting. The contract is silent. See fix 4.
- Minor, **[person]** with a screen reader — `features/account/reset-password-screen.tsx:186` and
  `verify-email-screen.tsx:76,134`. A link with no token shows its text as an `alert` that is on the page at the
  first paint. An alert that is present when the page loads is often not announced. The contract asks for the
  `alert` role and no more; the title "This link does not work" says the same on the reset page, the verify page
  has only the neutral title.
- Taste, **[person]** — a request can run for up to 30 s with "Sending…" and a grey button as the only cues. The
  contract forbids a spinner.
- No destructive action exists. Registry audit: skipped, the app has no `components.json` and the contract names
  no registry.

---

## Only a person looking at the pages can judge

1. The inbox view after "Send the e-mail again", in both languages, at 1280 px and wider: the width of the result
   line against the two sentences above it (priority fix 1).
2. The header at 320 px on a first load: the jump when the account items arrive, and the jump when a sign-out
   fails.
3. Every title at 320 px in Spanish, on a machine with "Noto Sans" and on one without.
4. The ticked consent box and "Show password" box in Chromium, Firefox and WebKit: the fill, the tick, the place
   of the box beside the first line of a wrapped label.
5. The inputs in the three engines: the 1.60:1 border on a white fill, the blue border under the pointer, the red
   border, the focus ring on `--bg`.
6. With a screen reader: `/reset-password` and `/verify-email` opened with no token (is the alert read?); an error
   line read on focus; "Sending…" and the result; the title read after a change of view.
7. The focus ring on a title after a move made with the keyboard: intended by the contract, but is it pleasant?
8. The footer on a short page: it follows the content and stands in the middle of a tall window.
9. The Spanish texts, read by a reader of Spanish.

---

## Files Audited

Under `src/frontend/user-app/`:

- `src/app/`: `global.css`, `root-layout.tsx`, `root-layout.module.css`, `page-header.tsx`,
  `page-header.module.css`, `account-nav.tsx`, `account-nav.module.css`, `sign-out-button.tsx`, `page-footer.tsx`,
  `page-footer.module.css`, `router.tsx`, `session-guards.tsx`, `focus-after-move.ts`, `account-language.ts`,
  `query-client.ts`, `fallback-screens.tsx`, `fallback-screens.module.css`
- `src/shared/ui/`: `text-field.tsx`, `text-field.module.css`, `password-field.tsx`, `password-field.module.css`,
  `checkbox-field.tsx`, `checkbox-field.module.css`, `field-error-line.tsx`, `field-error-line.module.css`,
  `form-message.tsx`, `form-message.module.css`, `text-link.tsx`, `text-link.module.css`, `page-title.tsx`,
  `page-title.module.css`, `button.tsx`, `button.module.css`
- `src/features/account/`: `sign-up-screen.tsx`, `sign-up-form.tsx`, `sign-up-screen.module.css`,
  `sign-in-screen.tsx`, `sign-in-resend.tsx`, `forgot-password-screen.tsx`, `email-request-form.tsx`,
  `email-field.tsx`, `inbox-view.tsx`, `reset-password-screen.tsx`, `verify-email-screen.tsx`,
  `verify-email-resend.tsx`, `account-screen.tsx`, `account-screen.module.css`, `account-pages.module.css`,
  `try-again-button.tsx`, `use-form-request.ts`, `use-error-lines.ts`, `form-texts.ts`, `field-checks.ts`,
  `link-fragment.ts`
- `src/shared/i18n/`: `rich-text.tsx`, `language-switcher.module.css`, `locales/en/account.json`,
  `locales/es/account.json`, `locales/en/common.json`, `locales/es/common.json`, and the values of
  `locales/en/legal.json` and `locales/es/legal.json`
- `src/api/`: `request-display-state.ts`, and the session and call settings of `session-query.ts` and
  `account-calls.ts`
- `e2e/keyboard.spec.ts` (the names of its tests only)

Context read: `02-UI-SPEC.md`, `02-CONTEXT.md`, `01-UI-REVIEW.md`, `src/frontend/AGENTS.md`.
