---
phase: "2"
slug: "accounts"
status: approved
reviewed_at: "2026-12-30"
shadcn_initialized: false
preset: none
created: "2026-12-30"
---

# Phase 2 — UI Design Contract

> Visual and interaction contract for the frontend work of Phase 2: the account links in the page header, a page
> footer with the links to the two documents, five account screens with forms, the account page, and the two
> document pages. The look is a placeholder until the
> owner gives a product design (`.planning/QUESTIONS.md`, entry 9). Every value below is an existing value of the
> app, a value of the Phase 1 contract, or a default of this contract; the "Source" columns say which.

Scope of the UI in this phase:

- Page chrome: the header gets the account links, and the product name becomes a link to `/`. A new footer on
  every page holds two links, to `/terms` and to `/privacy`, so a signed-in user reads both documents without
  typing an address (ACCT-08).
- Eight pages: `/sign-up`, `/sign-in`, `/forgot-password`, `/reset-password`, `/verify-email`, `/account`, `/terms`
  and `/privacy`.
- Five new parts of `src/shared/ui`: a text field, a password field, a checkbox, a form message and a text link.
- Nothing else. No dialog, no menu, no icon, no image, no animation, no component library and no form
  library. The start screen at `/`, the not-found screen and the error screen keep their Phase 1 contract.

Source keys used in the tables: **CONTEXT** = a locked decision of `02-CONTEXT.md`; **P1** = fixed by the approved
Phase 1 contract (`01-UI-SPEC.md`); **review** = a lesson of `01-UI-REVIEW.md`; **code** = a value that exists in
`src/frontend/user-app/src` today; **default** = chosen by this contract, inside the plan's discretion ("the layout
and the CSS of the forms, the header links and the two document pages, with the existing tokens and `shared/ui`").

---

## Design System

| Property | Value | Source |
|----------|-------|--------|
| Tool | none (manual design system: CSS Modules, the custom properties of `src/app/global.css`, the components of `src/shared/ui`) | P1, CONTEXT |
| Preset | not applicable | — |
| Component library | none. No component library and no form library is added in this phase | CONTEXT |
| Icon library | none. The graphic marks are the CSS status dot of Phase 1 and the browser's own checkbox | P1, default |
| Font | `"Noto Sans", sans-serif`, as `global.css` sets it on `body`. No font file is added | code |
| Styling | One `*.module.css` beside each component; colors only through `var(--token)`; sizes written in `px` | P1 |
| Color scheme | Light only (`color-scheme: light`). No dark theme | code |
| Form checks | React state and Zod in the browser; the server checks every rule again and is the authority | CONTEXT |

Design system gate: the app has no `components.json`. The question "initialize a preset component system?" is
answered "no" by CONTEXT ("No form library and no component library is added in this phase"), so nothing was
installed and no registry is used.

`global.css` gets no new custom property and no changed value in this phase.

---

## Component Inventory

Enumerated by `ls src/shared/ui/*.tsx | grep -v '\.test\.tsx$' | wc -l` (run in `src/frontend/user-app`) — 3 components — user-app `src/shared/ui`@5354d1c (the app's own module at that commit; it is not an installed package and has no package version) — 2026-12-30.

Cross-check: `grep -c '^export {' src/shared/ui/index.ts` gives 3, the same count. This list is non-exhaustive:
it is what exists today, not a closed allowlist.

| Component | Import path | Notes |
|-----------|-------------|-------|
| `PageTitle` | `@/shared/ui` | The one `h1` of a screen: 32 px, weight 700, line height 1.25, `--bright`, no margin. Every screen and every view of this phase uses it. One change: it can take keyboard focus from code (see "Focus") |
| `PrimaryButton` | `@/shared/ui` | `Button` with `variant="filled"`: 40 px high, `--blue` background, `--on-blue` text, 15 px, weight 700. The submit button of each form, and "Try again" |
| `Button` | `@/shared/ui` | The base button. This phase uses `variant="tonal"` for the first time (`--chip` background, `--on-chip` text, 40 px), for a secondary action. The `outlined` variant and the `compact` size are not used. One change: the disabled look also applies to `aria-disabled="true"` (see "A running request") |

New parts of `src/shared/ui`, built in this phase. This contract fixes how they look and behave; their file names,
component names and props are the plan's choice.

| Part | What it is |
|------|------------|
| Text field | A visible `label`, a native `input`, an optional hint line and an error line |
| Password field | The text field with `type="password"` and a "Show password" checkbox under it |
| Checkbox | A native `input type="checkbox"` with its label text beside it; the label text may hold links |
| Form message | The status line of Phase 1 as a shared part: the 8 px dot and one message, in a mounted `status` region with an `alert` beside it, and the trace id line under it. CONTEXT calls it "form error" |
| Text link | The look of a link inside the page content and in the footer. It is used on a router link and on an `a` that opens a new tab. It inherits its font size, so the footer shows it at 13 px |

The header links, the "Sign out" button, the page footer, the draft note of the document pages and the account's
e-mail line are not shared parts: they are styled where they are used. The footer is a part of the app shell,
beside the page header, and the root layout renders it.

---

## Spacing Scale

Declared values (multiples of 4, the standard set only):

| Token | Value | Usage in this phase | Source |
|-------|-------|---------------------|--------|
| xs | 4px | Label to input; input to its error line; error line to hint line; the consent row to its error line; message to trace id line; the label and the value of the account's e-mail line | default, P1 |
| sm | 8px | Title to the sentence under it, also in the done view and the link view of the reset page; dot to message; checkbox to its label text; hint line to the "Show password" checkbox; a section heading to its paragraph; the draft note to the version line under it; side padding inside an input; row gap of a wrapped header, of wrapped buttons and of a wrapped footer; header vertical padding; the header row to the sign-out failure line | P1, default |
| md | 16px | Field to field; submit button to the form message; submit button to the links under it at rest, and form message to the links when a message shows; one link line to the next; the form message to the tonal button "Send the e-mail again" on sign-in; the first sentence of the inbox view to the second; a title to the draft note under it; gap between header items; gap between two buttons in a row; gap between the two footer links; footer vertical padding; padding of the draft note; top padding of `main` (`--box-top`) | default, code |
| lg | 24px | Title (or its sentence) to the first field; the consent checkbox to the field above it and to the submit button below it; one document section to the next; text to the status block under it; page gutter (`--gutter`) | default, P1, code |
| xl | 32px | The `margin-top` of the footer. With the 16 px bottom padding of `main` above it, the content ends 48 px above the footer's hairline | default |
| 2xl | 48px | Not used in this phase | — |
| 3xl | 64px | Not used in this phase | — |

The names xs to 3xl are names of this contract only. The app has no spacing custom properties besides `--box-top`
and `--gutter`, and this phase adds none: a module writes `8px`, `16px` and so on.

Exceptions: none in new CSS. `Button` keeps its own inner metrics (40 px height, 20 px side padding, 20 px radius).

Sizes that are not spacing steps, listed once: 1 px borders; the 8 px dot; the 16 px checkbox; the 40 px control
height (inputs, select, buttons, header items); the 6 px radius of inputs and of the draft note; the 400 px form
column; the 560 px text measure; the 1120 px page box (`--box-w`).

---

## Typography

Three sizes and two weights, the same as Phase 1. No new size and no new weight.

| Role | Size | Weight | Line Height | Color | Used for | Source |
|------|------|--------|-------------|-------|----------|--------|
| Display | 32px | 700 | 1.25 | `--bright` | The title of a screen or a view (`h1`, through `PageTitle`) | P1 |
| Heading | 15px | 700 | 1.55 | `--bright` | The product name in the header; a section heading (`h2`) of a document page. (Button labels are also 15 px / 700, inside `Button`) | P1, default |
| Body | 15px | 400 | 1.55 | `--text` | Sentences, messages, the text inside an input, checkbox labels, header links, links, document paragraphs, the account's e-mail address | P1, default |
| Label | 13px | 400 | 1.55 | `--muted` (an error line: `--red`; a footer link: `--blue`) | Field labels, hint lines, error lines, the version line of a document, the trace id line, the label of the account's e-mail line, the two footer links | P1, default |

- Sizes: 13, 15, 32. Weights: 400, 700. The 14 px of the `outlined` button variant is not used.
- 15 px / 1.55 is the `body` rule of `global.css`: new elements inherit it and set only what differs. An input sets
  `font: inherit`.
- Underline is new in this phase and has one meaning: a link. A text link in the content and in the footer is
  always underlined; a header item is underlined under the pointer and when it is the current page. No italic, no upper-case transform,
  no letter-spacing.
- No text is cut with an ellipsis or clipped. Every text wraps; an e-mail address and a trace id may break anywhere
  (`overflow-wrap: anywhere`).
- Font file: as in Phase 1, the app ships no font file, so no test asserts a text width or a pixel position.

---

## Color

| Role | Value | Usage | Source |
|------|-------|-------|--------|
| Dominant (60%) | `--bg` `#f5f6f8` | The page background and the whole `main` area. The forms sit directly on it: no card, no panel | P1 |
| Secondary (30%) | `--surface` `#ffffff` | The header bar, the language select, the inputs, the draft note. Edges: `--line` `#e1e4e9` (header bottom border, draft note border), `--line-strong` `#c8cdd5` (input and select border). The tonal button uses `--chip` `#d3ddec` with `--on-chip` `#142a45` | P1, code tokens, default use |
| Accent (10%) | `--blue` `#0b62c4` (hover `--blue-hover` `#0954a8`, text on it `--on-blue` `#ffffff`) | See the reserved list below | P1 |
| Destructive | none used | This phase has no destructive action. `--red` is used as the error color, see below | — |

Accent reserved for exactly these five things:

1. The background of the one filled button of a view: the submit button of a form, or "Try again".
2. The focus ring: the global `:focus-visible` outline, 2 px solid, offset 2 px. No component overrides or
   removes it.
3. The border of an input and of the language select while the pointer is over it. An input with an error keeps
   its `--red` border under the pointer.
4. A text link inside the page content and in the footer (`--blue`, under the pointer `--blue-hover`), always
   underlined.
5. The fill of a ticked checkbox: `accent-color: var(--blue)` fills the ticked box, and the tick inside it is the
   browser's own.

Nothing else is blue: not the product name, not a header item, not a title, not a label, not a message, not the
tonal button. A view has at most one filled button.

Semantic status colors:

| Token | Value | Where |
|-------|-------|-------|
| `--muted` | `#555d68` | The dot while a request runs or while the page checks something |
| `--green` | `#18763a` | The dot of a result that went well |
| `--red` | `#c0303d` | The dot of a problem; the border of an input that has an error; the text of a field's error line |

The state is always said by a text. The dot and the red border repeat it; the dot is hidden from assistive
technology. Phase 1 kept status colors to the dot on its one screen, and that holds there. This phase adds one use
on text, the error line of a field, because an error has to be tied to its field and be told apart from the hint
line beside it.

Text colors: `--bright` for titles, section headings and the product name; `--text` for body text, messages and
header items; `--muted` for labels and hints; `--red` for a field's error line.

Contrast, calculated with the WCAG relative-luminance formula from the token values (not measured in a browser):

| Pair | Ratio |
|------|-------|
| `--text` on `--bg` / on `--surface` | 13.55 / 14.65 |
| `--bright` on `--bg` / on `--surface` (the product name link in the header) | 17.12 / 18.51 |
| `--muted` on `--bg` / on `--surface` (a header item that waits) | 6.16 / 6.66 |
| `--red` error line on `--bg`; `--red` input border on `--surface` | 5.20 / 5.63 |
| `--red` dot on `--bg` / on `--surface` (the sign-out failure line in the header) | 5.20 / 5.63 |
| `--line` on `--bg` (the footer hairline and the border of the draft note; decorative) | 1.18 |
| `--blue` link on `--bg` / on `--surface`; `--blue-hover` link on `--bg` | 5.46 / 5.90 / 6.83 |
| `--on-blue` on `--blue` / on `--blue-hover` | 5.90 / 7.38 |
| `--on-chip` on `--chip` / on `--chip-hover` (tonal button) | 10.59 / 9.69 |
| `--text` on `--line-strong` (a button that waits; since 2027-01-01 `--muted` on `--surface-2`, 5.67, see the Phase 3 contract) | 9.17 |
| `--green` dot on `--bg` | 5.26 |
| `--line-strong` input border on `--surface` | 1.60 |

Known limit, carried over from Phase 1: the border of an input, like the border of the language select, is below
the 3:1 that WCAG 1.4.11 asks of a control's edge. Every input has a visible label above it and a white fill. It
stays, because the palette is a placeholder and WCAG 2.1 AA is requirement UX-01 of v2; the existing token
`--switch-off` (`#8a929d`, 3.14:1 on `--surface`) would pass if the owner wants it sooner.

---

## Layout and Visual Hierarchy

Every screen is one `section` inside the page box of the root layout, left-aligned with the title, as the start
screen is. A screen sets no padding of its own. Two widths cap the content:

- **Form column: 400 px.** A form, its fields, its buttons, its form message and the links under it.
- **Text measure: 560 px.** A sentence under a title, a status block, a document page.

Hierarchy on every screen, in the order the eye should take it:

1. **Focal point: the title** (`h1`, 32 px, weight 700, `--bright`), the largest and darkest element.
2. The fields, or the sentence, under it.
3. The one filled blue button, the only accent-colored block of the view: the action anchor.
4. The form message, then the links, at body size.
5. The header is quiet chrome: white bar, 15 px text, no accent.
6. The footer is the quietest element: two 13 px links under a hairline, below everything else.

### Header

```
+----------------------------------------------------------------------------------+
| Resume Constructor                     Sign in   Sign up   Language [ English v ] |   visitor
| Resume Constructor                     Account   Sign out  Language [ English v ] |   signed in
+----------------------------------------------------------------------------------+
```

| Property | Contract | Source |
|----------|----------|--------|
| Bar and inner row | Unchanged: `header` element, `--surface`, 1 px `--line` below, the page's box, not sticky | P1 |
| Product name | Now a link to `/`, on every page. Same look as before: 15 px / 700, `--bright`, never wraps inside itself, no underline; underlined under the pointer | default |
| Right group | A right group that holds the `nav` and, after it, the switcher; the switcher is outside the `nav`. The `nav` holds the account items, and the switcher stays the last element at the right. Flex row, items centred, 16 px gap, 8 px row gap. The group may wrap inside itself | default |
| Account items | Visitor: two links, "Sign in" to `/sign-in` and "Sign up" to `/sign-up`. Signed in: the link "Account" to `/account`, then the button "Sign out" | CONTEXT |
| Item look | 15 px / 400, `--text`, no underline, 40 px high (the text centred), does not wrap. Under the pointer: underlined. The link of the current page: underlined, with `aria-current="page"` | default |
| "Sign out" | A native `button` with the look of a header item: no background, no border, no padding, `font: inherit`, pointer cursor. While its request runs: `--muted` text and the `not-allowed` cursor | default |
| Session not known yet | The `nav` is not rendered. The row keeps its height, because the select is 40 px high. No skeleton | default |
| Session request failed | The visitor's two links are shown | default |
| Sign-out failure line | A second row inside the header box, 8 px under the first: the red dot, 8 px, and the message, as an `alert`. It has the dot and the message only, and no trace id line. See "Sign out" | default |
| Narrow windows | The row wraps: the right group drops under the product name, and inside it the switcher may drop under the account items. No horizontal scroll bar at a window width of 320 px, in either language, signed in or not | P1, default |

### Footer

```
------------------------------------------------------------------------------------   1px --line
 Terms of Service   Privacy Policy                                                     13/400 text links
```

| Property | Contract | Source |
|----------|----------|--------|
| Element | A `footer` element, the page's `contentinfo` landmark, rendered by the root layout under `main`, so every route has it: the eight pages of this phase, the start screen, the not-found screen and the error screen | default |
| Place | Under `main`, with `margin-top: 32px`. `main` has 16 px of bottom padding, so the visible gap from the end of the content to the footer's hairline is 48 px. It follows the content and scrolls with the page: it is not sticky and is not pinned to the bottom of the window | default |
| Look | No background of its own (the page's `--bg`), top border 1 px solid `--line`, padding 16 px top and bottom and `--gutter` left and right. The inner row is capped at `--box-w` and centred, so the first link lines up with the left edge of the screen title | default |
| Links | Two links, in this order: the terms to `/terms`, the privacy policy to `/privacy`. Each is the text link part at 13 px / 400: `--blue`, underlined, `--blue-hover` under the pointer. Each link's text is the title of the page it opens. No heading, no other text, no `nav` element | default |
| Same tab | Both open in the same tab, as router links. On `/sign-up` the links of the consent label still open a new tab, so the form keeps what was typed | default |
| Current page | On `/terms` and on `/privacy` the link of that page carries `aria-current="page"`. Its look does not change | default |
| Row layout | Flex row, left-aligned, 16 px between the links, each link on one line. The row may wrap: the second link drops under the first with an 8 px row gap. No horizontal scroll bar at a window width of 320 px, in either language | default |
| Requests and session | The footer makes no request and is the same for a visitor and for a signed-in user | default |

### Form parts

```
E-mail address                         label, 13/400 --muted
[ name@example.com               ]     input, 40px, --surface, 1px --line-strong, radius 6px
Enter a valid e-mail address, ...      error line, 13/400 --red       (only with an error)

Password
[ ************                   ]
At least 12 characters.                hint line, 13/400 --muted      (where the field has one)
[ ] Show password                      checkbox 16px, label 15/400

[ ] I accept the Terms of Service and the Privacy Policy. Both open in a new tab.

( Create account )                     PrimaryButton, 24px under the last field
● Sending…                             form message, 16px under the button
Already have an account? Sign in       16px under the form message
```

| Part | Contract | Source |
|------|----------|--------|
| Form | A native `form` with `noValidate`, so no message of the browser appears: every message is a text of the translation files. Max width 400 px. Fields are stacked, 16 px apart | default |
| Label | Above its input, 4 px gap, bound with `htmlFor`. Label style (13 px, `--muted`). No asterisk and no "required" word: every field of this phase is required, and the input carries `required` | default |
| Input | Native `input`, width 100% of the form column, height 40 px, side padding 8 px, `font: inherit`, color `--text`, background `--surface`, border 1 px solid `--line-strong`, radius 6 px. No placeholder text | P1 (the select's look), default |
| Input, pointer over it | Border color `--blue`. An input with an error keeps its `--red` border under the pointer | P1, default |
| Input, focus | The global `:focus-visible` outline | code |
| Input with an error | Border color `--red`, still 1 px, so nothing moves; `aria-invalid="true"`; the error line appears 4 px under the input | default |
| Error line | Label size, `--red`, one sentence. The field is described by it (`aria-describedby`), so it is read when focus moves to the field. When focus is already on the first failed field, as after Enter in the one field of a form, no focus move would read it: then that line is rendered as a new `alert` element on each failed submit, so it is announced every time. In every other case the line is not a live region | default |
| Hint line | Label style. It stays while an error is shown, under the error line, 4 px apart. `aria-describedby` names the error line first, then the hint line | default |
| E-mail input | `type="email"`, `inputMode="email"`, `autoCapitalize="none"`, `spellCheck={false}`. `autoComplete="username"` on sign-up and sign-in, `autoComplete="email"` on forgot-password and on the form of the verify page | default |
| Password input | `type="password"`; `autoComplete="new-password"` on sign-up and reset, `autoComplete="current-password"` on sign-in. No `maxLength`, so a pasted password is never cut silently; paste is allowed | CONTEXT, default |
| "Show password" | A checkbox 8 px under the field's last line, not ticked at first. Ticked, the input is `type="text"` and the password is readable; unticked, it is `type="password"` again. There is no second "repeat the password" field | default |
| Checkbox | A native checkbox 16 px wide and high, `accent-color: var(--blue)`, 8 px gap to its label text, which is body style and wraps; the box stays beside the first line. A click on the label text ticks it; a click on a link inside the label follows the link and does not tick | default |
| Consent checkbox | Not ticked at first. 24 px above it and 24 px below it. Its error line sits 4 px under the whole row, at the left edge. With an error line, the 24 px to the submit button is measured from the error line | CONTEXT, default |
| Submit button | `PrimaryButton`, `type="submit"`, default size, 24 px under the last field, width fits its label, label on one line | default |
| Tonal button | `Button` with `variant="tonal"`, default size, for a secondary action: "Send the e-mail again" and "Use another address". Two of them sit in one row, 16 px apart, and wrap with an 8 px row gap | code, default |
| Form message | 16 px under the submit button, so no field and no button moves when a message appears. The dot, 8 px, the message; body style, `--text`. At rest the block is empty and takes no room, and adds no gap | P1 (status line), review, default |
| Trace id line | 4 px under the message, label style. It is shown only under one of the four request-failure texts (`failed`, `offline`, `timed-out`, `invalid-response`), and only when the server sent a trace id; a problem code the app does not know is shown as `failed` and so may have it. It is never shown under a known problem text (rows 6, 23, 35, 36, 49, 53) | P1, default |
| Links under a form | Each on its own line, body size, 16 px apart. At rest the first link is 16 px under the submit button. When a message shows, the links are 16 px under the message (or under its trace id line), so they move down by the height of the message plus 16 px. The same holds for the link under the buttons of the inbox view | default |
| Text link | `--blue`, underlined, `--blue-hover` under the pointer, no other color after a visit. A link to a document inside the consent label opens a new tab (`target="_blank"`, `rel="noopener noreferrer"`); every other link, the two footer links included, stays in the tab | CONTEXT, default |

### Screens

**`/sign-up`** — form view: title; 24 px; E-mail address; Password with its hint and "Show password"; the consent
checkbox; "Create account"; form message; the line "Already have an account? Sign in". After a successful request
the inbox view takes its place.

**Inbox view** (on `/sign-up` and on `/forgot-password`):

```
Check your inbox                                              h1
We sent an e-mail to name@example.com. Open the link ...      15/400, max 560px, 8px under the title
Nothing arrived? Wait a minute, check the spam folder, ...    16px under it
( Send the e-mail again )  ( Use another address )            tonal buttons, 24px under the text
● Done. If the address still needs verifying, ...             form message, 16px under the buttons
Go to sign in                                                 text link, 16px under the form message
```

**`/sign-in`** — title; 24 px; E-mail address; Password with "Show password" and no hint; "Sign in"; form message;
the link "Forgot your password?"; the line "No account yet? Sign up". When the answer is "address not verified",
the tonal button "Send the e-mail again" appears 16 px under the form message, above the links.

**`/forgot-password`** — form view: title; the sentence 8 px under it (max 560 px); 24 px; E-mail address; "Send
the link"; form message; the link "Back to sign in". After a successful request: the inbox view, with its own text.

**`/reset-password`** — three views. Form view: title "Set a new password"; 24 px; New password with its hint and
"Show password"; "Save the password"; form message. Done view: title "Password changed"; one sentence, 8 px under
the title; the link "Go to sign in", 16 px under it. Link view: title "This link does not work"; one sentence as
an `alert`, 8 px under the title; the link "Ask for a new link" to `/forgot-password`, 16 px under it.

**`/verify-email`** — the title, then a status block 24 px under it, as on the start screen:

```
E-mail verification                                           h1
● Verifying your e-mail address…                              status block, max 560px
```

Verified: the green dot, the message, and the link "Go to sign in" 16 px under it. Link does not work: the red dot
and the message as an `alert`; 24 px under it a small form (E-mail address, the tonal button "Send the e-mail
again", its own form message); then the link "Go to sign in". Request failed: the red dot, the shared text of the
kind, the trace id line and "Try again" (`PrimaryButton`): the same look as the start screen; the live regions and
the waiting button follow "A running request". When "Try again" succeeds and leaves the page, focus goes to the
title.

**`/account`** — the title "Your account" is shown in all three states: checking, failed and loaded. Checking and
failed: a status block 24 px under the title, as on `/verify-email`. Checking is the muted dot and "Checking your
session…". Failed is the red dot, the shared text of the kind, the trace id line and "Try again"
(`PrimaryButton`): the same look as the start screen; the live regions and the waiting button follow "A running
request". Loaded: 24 px under the title, one pair: the label "E-mail address" (label style) and, 4 px under it,
the address (body style, may break anywhere, max 560 px). Nothing else. The pair is a description list with one
term and one value.

**`/terms` and `/privacy`** — max width 560 px:

```
Terms of Service                                              h1
+----------------------------------------------------------+
| This text is a draft. It is not the final legal text ...  |  draft note: --surface, 1px --line, radius 6px,
+----------------------------------------------------------+  padding 16px, 16px under the title, role="note"
Version 2026-12-draft                                         13/400 --muted, 8px under the note
                                                              (24px)
The service                                                   h2, 15/700 --bright
Resume Constructor is a web app. You keep your ...            p, 8px under its heading; sections 24px apart
```

No skeleton, no spinner, no transition and no animation in this phase.

---

## Interaction Contract

### Who sees which page

| Page | Visitor | Signed-in user | Source |
|------|---------|----------------|--------|
| `/`, `/terms`, `/privacy` | Shown | Shown | CONTEXT |
| `/sign-up`, `/sign-in` | Shown at once, without waiting for the session answer | Sent to `/account` as soon as the session answer says "signed in" | CONTEXT, default |
| `/forgot-password`, `/reset-password`, `/verify-email` | Shown | Shown: a signed-in user may reset the password too | default |
| `/account` | Sent to `/sign-in`, and brought back to `/account` after sign-in | Shown | CONTEXT |

- `/account` shows its title in every state. While the session is not known: under the title, one `status` line
  with the muted dot and the text "Checking your session…". When the session request fails: the red dot, the
  shared text of the kind as an `alert`, the trace id line and "Try again". It has the same look as the start
  screen; the live regions and the waiting button follow "A running request". When "Try again" succeeds and leaves
  the page, focus goes to the title.
- A redirect replaces the entry in the browser's history, so "Back" does not return to a page that redirects again.
- After sign-in the app goes to the address the visitor came from only when its path matches a route of the app;
  in every other case it goes to `/account`. A leading `/` alone is not the test: it would admit `/\host`, which a
  browser reads as another site.
- A `401` with no problem code the app knows marks the session as stale, and the app asks for the session again. A
  `401` that carries a known code, such as "wrong address or password" (row 35), shows the text of that code and
  does not touch the session. While the app asks again, the last answer stays: the header keeps its items and does
  not go blank, and `/account` keeps what it shows and does not fall back to "Checking your session…". The header
  and the guards then follow the new answer; when it says "signed out" on `/account`, the app goes to `/sign-in`.
  No message is shown.
- The document title stays "Resume Constructor" on every page, as Phase 1 fixed. A title per page belongs to UX-01
  (v2).

### Session and header

| Behaviour | Contract | Source |
|-----------|----------|--------|
| Session request | One request when the app opens; its answer is shared by the header and the guards. It is not asked again on window focus or on reconnect | CONTEXT, review |
| After sign-in | The header shows "Account" and "Sign out" at once, with no reload | default |
| Language of the account | After sign-in the app takes the account's language only when this browser has no saved choice. A signed-in user who changes the language select also saves it to the account. When that save fails, nothing is shown: the page and the browser keep the new language, and the account keeps the old one | CONTEXT, default |

### Sign out

- "Sign out" sends the request at once, with no confirmation: nothing is lost by signing out.
- While the request runs, the button has `aria-disabled="true"` and ignores a second press, and the `nav` has
  `aria-busy="true"`. The waiting item shows it: its text is `--muted` and the cursor over it is `not-allowed`.
- When it succeeds, and also when the server answers that there is no session, the header shows the visitor's
  links. On `/account` the user is sent to `/sign-in`; on a public page the user stays on that page, and keyboard
  focus goes to the title of that page, because the button has left.
- When it fails, the sign-out failure line shows the shared text of the kind (`failed`, `offline`, `timed-out`,
  `invalid-response`) as an `alert`, and the button works again. The line has the dot and the message only: no
  trace id line. It leaves on the next press and on a change of page.

### Forms

| Behaviour | Contract | Source |
|-----------|----------|--------|
| First paint | Empty fields, the consent box not ticked, no error, no message. Focus is not moved on a first load | CONTEXT, default |
| Checks in the browser | Only on submit, never while the user types or leaves a field. E-mail: not empty after trimming, and shaped like an address. Password on sign-up and reset: not empty, at least 12 and at most 128 characters (constants of the app). Password on sign-in: not empty only. Consent: ticked | CONTEXT, default |
| A failed check | No request is sent. Each failed field gets its error line, and focus moves to the first field with an error, in the order of the form. When focus is already on that field, its error line is a new `alert` element on each failed submit (see "Error line") | default |
| Clearing an error | A field's error line leaves when the user changes that field, and every error line is set anew by the next submit | default |
| Submit | Enter in a field and a press on the submit button both submit. The e-mail address is trimmed before it is sent; a password is sent as typed | default |
| Field errors of the server | The server's field codes are shown on their fields with the same texts as the browser's checks, and focus moves to the first of them. A number in a text (the least or the greatest length) is the server's value. A code the app does not know shows the general field text. An error for a field the screen does not have shows the `failed` text in the form message | CONTEXT, default |
| Problems of the server | A problem code is shown as its text in the form message, as an `alert`, with no trace id line under it. A code the app does not know shows the `failed` text, with the trace id line when the server sent one. The `title` and the `detail` of a problem are never shown, and the server sends no sentence | CONTEXT, P1 |
| Failed request | The four kinds of the shared mapper show their Phase 1 texts in the form message, with the trace id line when the server sent one. These four texts are the only ones that get a trace id line. There is no "Try again" button in a form: the submit button is the retry | P1, default |
| What the user typed | It stays after every failure: no field is emptied. A password is never shown in a message | default |
| Who has an account | No screen says whether an address has an account: sign-up, forgot-password and "Send the e-mail again" show the same result for every address | CONTEXT |

### A running request

Lessons of the Phase 1 review, applied to every request a user starts in this phase:

- The form message has one `status` element that is on the page for the whole life of the screen. While the
  request runs it holds "Sending…" with the muted dot; a result that went well is written into the same element,
  with the green dot. So a screen reader announces both.
- A problem is shown in an `alert` beside it. The alert is a new element for every new answer, so the same problem
  twice in a row is announced twice. While a new request runs, the old problem text is gone.
- The form (on the verify page and in the inbox view: the block with the button) has `aria-busy="true"` while the
  request runs.
- The button that started the request gets `aria-disabled="true"`, not `disabled`, so keyboard focus stays on it.
  It shows the existing disabled look of `Button` (`--line-strong` background, `--text`, `not-allowed` cursor),
  and a second press or a second Enter sends nothing. The fields stay editable.
  (Note of 2027-01-01: the colors of this look are now `--surface-2` and `--muted`, by the Phase 3 contract,
  "Changes to the Phase 2 contract".)
- No delay is added to make "Sending…" visible, and there is no spinner.

### Focus

- On the first load of a page the app moves no focus. A first load that redirects counts as a first load: a
  visitor who opens `/account` and is sent to `/sign-in` gets no focus move.
- After a move inside the app (a link, a redirect, the move after sign-in or sign-out) and after one view takes the
  place of another on the same page (the inbox view, the done view, the link view), keyboard focus is on the title
  of the screen now shown. The title takes focus from code only (`tabIndex={-1}`); Tab never stops on it. This
  replaces the Phase 1 known limit "focus returns to the document" for the screens of this phase; the start
  screen's "Try again" keeps its Phase 1 behaviour.
- Focus also goes to the title when the control that had it leaves the page with no move and no new view: after
  "Sign out" succeeds on a public page, and after "Try again" succeeds on `/verify-email` or on `/account`.
- The title shows the global focus ring when it receives focus after keyboard navigation, by the browser's own
  `:focus-visible` rule. This is intended: nothing hides the ring on the title.
- After a failed submit with field errors, focus is on the first field with an error. After a problem in the form
  message, focus stays where it was.
- Tab order follows the reading order. On `/sign-up`: product name, "Sign in", "Sign up", the language select,
  E-mail address, Password, "Show password", the consent checkbox, the two document links, "Create account", the
  "Sign in" link, and last the two footer links, the terms before the privacy policy. On every page the footer
  links are the last two stops.
- Keyboard use is proved by tests, in a browser: a sign-up with the keyboard alone (Tab to each field, Space ticks
  the consent, Enter submits); focus on the first field with an error after a failed submit; focus on the title
  after the inbox view appears; Tab reaches the header items in their order; a signed-in user reaches a footer
  link by Tab, and Enter opens the document in the same tab; Enter in the empty field of the forgot-password form
  sends nothing, keeps focus in the field and shows its error line as an `alert`, and a second Enter shows a new
  `alert`.

### Screen by screen

**Sign up.** The request carries the e-mail address, the password, the acceptance, the two version names from the
app's constant, and the interface language. Success shows the inbox view with the address as typed (trimmed). The
problem "the documents changed" is shown in the form message. In the inbox view, "Send the e-mail again" asks for
the verification e-mail again for that address and shows the result in the form message; "Use another address"
brings the form back with the address kept and the password empty, with focus on the title.

**Sign in.** Success goes to the return address or to `/account`. "Wrong address or password" is one text. "Address
not verified" shows its text and the tonal button "Send the e-mail again". The button sends the address of the
submit that the server answered "not verified" for, not what the field holds later. Its result is written into
the same form message. The button stays on the page, with keyboard focus on it, through its own request and its
result. It leaves on the next submit of the form and when the e-mail field changes. "Too many attempts" is one
text, also for a locked account.

**Forgot password.** Success shows the inbox view with its own text. "Send the e-mail again" sends the same request
again; "Use another address" brings the form back.

**Reset password.** The page reads the account id and the token from the fragment of the address and removes the
fragment from the address bar at once. With no token in the address it shows the link view and sends nothing. The
request is sent only by the form. The server's code for a used, expired or broken link shows the link view. A
field error of the password stays in the form view. A reset ends every session of the account, also the one of
this browser. So after a successful reset the app asks for the session again, and shows the done view when that
answer has come. In the done view the header shows the visitor's links, "Sign in" and "Sign up", also for a user
who was signed in when the page opened; when the session request fails, the done view is shown all the same, with
the visitor's links. So "Go to sign in" opens `/sign-in` and is never sent on to `/account`.

**Verify e-mail.** The page reads the fragment as the reset page does, and sends its request by itself when it
opens: once per open, also when the development build mounts a component twice. With no token in the address it
shows "the link does not work" and sends nothing. "Try again", after a failed request, sends the same request
again. The small form of the "link does not work" state asks for a new verification e-mail for the address typed
there.

**Documents.** The pages make no request. The version name is the app's constant for that document, the same value
the sign-up request carries. The constant lives in a module that both the sign-up feature and the document pages
may import, a shared module or the api module, because rule F-28 forbids one feature importing another. Each page opens in a new tab from the sign-up form, so the form keeps what was typed,
and in the same tab from the footer of any page.

### Changes to the Phase 1 contract

Stated openly, so nothing is changed by accident. Everything else of `01-UI-SPEC.md` stands.

| Phase 1 said | From this phase on | Why |
|--------------|--------------------|-----|
| The product name is "not a link in this phase (there is one route)" | It is a link to `/` | There are nine routes now, and no other way back to the start screen |
| "The select is the first control in the tab order" | The order is: product name, the account items, the language select. The keyboard test of `e2e/language.spec.ts` reaches the select by Tab in that order | The header has more controls, and the tab order follows the reading order |
| "No underline" | Underline marks a link | Links are new |
| "This phase does not edit `button.module.css`" | One rule is added: the disabled look also applies to `aria-disabled="true"` | Focus stays on a button that waits (review, fix 3) |
| The root layout renders the header above `main`, and nothing under it; the scope had "no navigation menu" | A `footer` under `main` on every route, the start screen included, with the two document links | A signed-in user has to reach both documents without typing an address (ACCT-08) |
| Accent reserved for three things | Five things: the three, plus the text link (in the content and in the footer) and the fill of a ticked checkbox | Forms and links are new |
| Status colors "only on the dot, never on text" | Also the border of an input with an error and the text of a field's error line | See "Color" |

---

## Copywriting Contract

Every text below lives in the translation files, in English and in Spanish; none is a literal in a component.
Spanish is one neutral variant under `es`, with the informal "tú". The texts are drafts of this phase
(`.planning/QUESTIONS.md`, entries 15, 26 and 34). The key names and the namespaces are the plan's choice; the
column "Where" says only which texts are shared. Two rows that read the same may share one key.

| Element | Copy |
|---------|------|
| Primary CTA | "Create account" / "Crear cuenta", the submit button of `/sign-up`. The other forms: "Sign in" / "Iniciar sesión", "Send the link" / "Enviar el enlace", "Save the password" / "Guardar la contraseña" |
| Empty state heading | Not applicable: this phase shows no list. The nearest case, "nothing to do here until the e-mail arrives", is the inbox view: "Check your inbox" / "Revisa tu bandeja de entrada" |
| Empty state body | "We sent an e-mail to {{email}}. Open the link in it to continue." / "Enviamos un correo a {{email}}. Abre el enlace que contiene para continuar.", with the next steps: wait, check the spam folder, send it again |
| Error state | Each a problem and a way out: seven field texts (rows 12 to 18), six problem texts (rows 6, 23, 35, 36, 49, 53) and the four request texts of Phase 1 |
| Destructive confirmation | None. This phase has no destructive action: "Sign out" loses nothing and asks nothing |

### All texts

Texts that come back from Phase 1 unchanged, and are not listed again: the product name, the language select, the
four request texts (`failed`, `offline`, `timed-out`, `invalid-response`), "Try again", the trace id line, and the
texts of the not-found screen and the error screen.

| # | Element | English | Spanish | Where |
|---|---------|---------|---------|-------|
| 1 | Header link, visitor | Sign in | Iniciar sesión | shared |
| 2 | Header link, visitor | Sign up | Crear cuenta | shared |
| 3 | Header link, signed in | Account | Cuenta | shared |
| 4 | Header button, signed in | Sign out | Cerrar sesión | shared |
| 5 | Form message while a request runs | Sending… | Enviando… | shared |
| 6 | Problem: too many attempts | Too many attempts. Wait a few minutes and try again. | Demasiados intentos. Espera unos minutos y vuelve a intentarlo. | shared |
| 7 | `/account` while the session is not known | Checking your session… | Comprobando tu sesión… | shared |
| 8 | Field label; label of the account's e-mail line | E-mail address | Correo electrónico | shared |
| 9 | Field label | Password | Contraseña | shared |
| 10 | Field label, reset | New password | Nueva contraseña | account |
| 11 | Password hint, sign-up and reset | At least {{min}} characters. | Al menos {{min}} caracteres. | shared |
| 12 | Field error: e-mail empty | Enter your e-mail address. | Escribe tu correo electrónico. | shared |
| 13 | Field error: e-mail not an address | Enter a valid e-mail address, such as name@example.com. | Escribe un correo electrónico válido, como nombre@ejemplo.com. | shared |
| 14 | Field error: password empty | Enter a password. | Escribe una contraseña. | shared |
| 15 | Field error: password too short | The password needs {{min}} characters or more. | La contraseña necesita {{min}} caracteres o más. | shared |
| 16 | Field error: password too long | The password can have {{max}} characters at most. | La contraseña puede tener {{max}} caracteres como máximo. | shared |
| 17 | Field error: consent not ticked | Accept the terms and the privacy policy to create an account. | Acepta los términos y la política de privacidad para crear una cuenta. | account |
| 18 | Field error: a code the app does not know | This value is not accepted. | Este valor no se acepta. | shared |
| 19 | Checkbox of a password field | Show password | Mostrar contraseña | shared |
| 20 | Sign-up: title | Create your account | Crea tu cuenta | account |
| 21 | Sign-up: consent label | `I accept the <terms>Terms of Service</terms> and the <privacy>Privacy Policy</privacy>. Both open in a new tab.` | `Acepto los <terms>Términos del servicio</terms> y la <privacy>Política de privacidad</privacy>. Ambos se abren en una pestaña nueva.` | account |
| 22 | Sign-up: submit button | Create account | Crear cuenta | account |
| 23 | Sign-up problem: the documents changed | The terms or the privacy policy changed while this page was open. Reload the page, read them again and create your account. | Los términos o la política de privacidad cambiaron mientras esta página estaba abierta. Recarga la página, vuelve a leerlos y crea tu cuenta. | account |
| 24 | Sign-up: line under the form | `Already have an account? <link>Sign in</link>` | `¿Ya tienes una cuenta? <link>Inicia sesión</link>` | account |
| 25 | Inbox view: title | Check your inbox | Revisa tu bandeja de entrada | account |
| 26 | Inbox view after sign-up: text | We sent an e-mail to {{email}}. Open the link in it to continue. | Enviamos un correo a {{email}}. Abre el enlace que contiene para continuar. | account |
| 27 | Inbox view: help | Nothing arrived? Wait a minute, check the spam folder, or send the e-mail again. | ¿No llegó nada? Espera un minuto, revisa la carpeta de correo no deseado o vuelve a enviar el correo. | account |
| 28 | Tonal button | Send the e-mail again | Volver a enviar el correo | account |
| 29 | Tonal button | Use another address | Usar otro correo | account |
| 30 | Result of "Send the e-mail again", verification | Done. If the address still needs verifying, a new e-mail is on its way. E-mails are sent at most once a minute. | Listo. Si el correo aún no está verificado, un nuevo mensaje va en camino. Se envía como máximo un mensaje por minuto. | account |
| 31 | Link | Go to sign in | Ir a iniciar sesión | account |
| 32 | Sign-in: title | Sign in | Iniciar sesión | account |
| 33 | Sign-in: submit button | Sign in | Iniciar sesión | account |
| 34 | Sign-in: link | Forgot your password? | ¿Olvidaste tu contraseña? | account |
| 35 | Sign-in problem: wrong address or password | The e-mail address or the password is wrong. Check both and try again. | El correo electrónico o la contraseña no son correctos. Revisa ambos y vuelve a intentarlo. | account |
| 36 | Sign-in problem: address not verified | This e-mail address is not verified yet. Open the link in the e-mail we sent you, or send the e-mail again. | Este correo electrónico aún no está verificado. Abre el enlace del correo que te enviamos o vuelve a enviar el correo. | account |
| 37 | Sign-in: line under the form | `No account yet? <link>Sign up</link>` | `¿Aún no tienes una cuenta? <link>Crea una</link>` | account |
| 38 | Forgot password: title | Forgot your password? | ¿Olvidaste tu contraseña? | account |
| 39 | Forgot password: sentence | Enter the e-mail address of your account, and we will send you a link to set a new password. | Escribe el correo electrónico de tu cuenta y te enviaremos un enlace para crear una nueva contraseña. | account |
| 40 | Forgot password: submit button | Send the link | Enviar el enlace | account |
| 41 | Forgot password: link | Back to sign in | Volver a iniciar sesión | account |
| 42 | Inbox view after forgot-password: text | If {{email}} has an account, we sent it a link to set a new password. The link works once and for a limited time. | Si {{email}} tiene una cuenta, le enviamos un enlace para crear una nueva contraseña. El enlace funciona una sola vez y por tiempo limitado. | account |
| 43 | Result of "Send the e-mail again", reset | Done. If the address has an account, a new e-mail is on its way. E-mails are sent at most once a minute. | Listo. Si el correo tiene una cuenta, un nuevo mensaje va en camino. Se envía como máximo un mensaje por minuto. | account |
| 44 | Reset: title of the form view | Set a new password | Crea una nueva contraseña | account |
| 45 | Reset: submit button | Save the password | Guardar la contraseña | account |
| 46 | Reset: title of the done view | Password changed | Contraseña cambiada | account |
| 47 | Reset: text of the done view | Your new password is saved, and every device is signed out. Sign in with the new password. | Tu nueva contraseña está guardada y se cerró la sesión en todos los dispositivos. Inicia sesión con la nueva contraseña. | account |
| 48 | Reset: title of the link view | This link does not work | Este enlace no funciona | account |
| 49 | Reset: text of the link view | The link was already used, is too old, or is incomplete. Ask for a new one. | El enlace ya se usó, es demasiado antiguo o está incompleto. Pide uno nuevo. | account |
| 50 | Reset: link of the link view | Ask for a new link | Pedir un enlace nuevo | account |
| 51 | Verify: title | E-mail verification | Verificación del correo electrónico | account |
| 52 | Verify: checking | Verifying your e-mail address… | Verificando tu correo electrónico… | account |
| 53 | Verify problem: the link does not work | This link does not work: it was already used, is too old, or is incomplete. If your address is already verified, sign in. If not, ask for a new e-mail below. | Este enlace no funciona: ya se usó, es demasiado antiguo o está incompleto. Si tu correo ya está verificado, inicia sesión. Si no, pide un nuevo correo aquí abajo. | account |
| 54 | Verify: verified | Your e-mail address is verified. You can sign in now. | Tu correo electrónico está verificado. Ya puedes iniciar sesión. | account |
| 55 | Account: title | Your account | Tu cuenta | account |
| 56 | Terms: title; link text in row 21; footer link | Terms of Service | Términos del servicio | shared |
| 57 | Privacy: title; link text in row 21; footer link | Privacy Policy | Política de privacidad | shared |
| 58 | Draft note, both documents | This text is a draft. It is not the final legal text, and it will be replaced before the public launch. | Este texto es un borrador. No es el texto legal definitivo y se reemplazará antes del lanzamiento público. | legal |
| 59 | Version line, both documents | Version {{version}} | Versión {{version}} | legal |
| 60 | Terms, section 1: heading | The service | El servicio | legal |
| 61 | Terms, section 1: text | Resume Constructor is a web app. You keep your work experience in one library and build resumes from it. | Resume Constructor es una aplicación web. Guardas tu experiencia laboral en una sola biblioteca y creas currículums a partir de ella. | legal |
| 62 | Terms, section 2: heading | Your account | Tu cuenta | legal |
| 63 | Terms, section 2: text | You need an account to use the service. You must be at least 16 years old. Keep your password secret: you are responsible for what is done through your account. | Necesitas una cuenta para usar el servicio. Debes tener al menos 16 años. Mantén tu contraseña en secreto: eres responsable de lo que se haga con tu cuenta. | legal |
| 64 | Terms, section 3: heading | Your content | Tu contenido | legal |
| 65 | Terms, section 3: text | What you enter stays yours. You are responsible for it: it must be true, and you must have the right to use it. | Lo que escribes sigue siendo tuyo. Eres responsable de ello: debe ser verdadero y debes tener derecho a usarlo. | legal |
| 66 | Terms, section 4: heading | Acceptable use | Uso aceptable | legal |
| 67 | Terms, section 4: text | Do not use the service to break the law, to harm other people, or to disturb the service for others. | No uses el servicio para infringir la ley, para perjudicar a otras personas ni para entorpecer el servicio a los demás. | legal |
| 68 | Terms, section 5: heading | Changes | Cambios | legal |
| 69 | Terms, section 5: text | The service is provided as it is, and it can change or stop. These terms can change too; each new version gets a new version name, shown at the top of this page. | El servicio se ofrece tal como es, y puede cambiar o dejar de funcionar. Estos términos también pueden cambiar; cada versión nueva recibe un nombre de versión nuevo, que se muestra al principio de esta página. | legal |
| 70 | Privacy, section 1: heading | What we store | Qué guardamos | legal |
| 71 | Privacy, section 1: text | Your e-mail address, a protected form of your password (never the password itself), the interface language you chose, which version of each document you accepted and when, and a count of recent failed sign-ins. | Tu correo electrónico, una forma protegida de tu contraseña (nunca la contraseña misma), el idioma de la interfaz que elegiste, qué versión de cada documento aceptaste y cuándo, y un recuento de los inicios de sesión fallidos recientes. | legal |
| 72 | Privacy, section 2: heading | Why we store it | Para qué lo guardamos | legal |
| 73 | Privacy, section 2: text | To let you sign in, to send you the e-mails of your account, and to keep a record that you accepted these documents. | Para que puedas iniciar sesión, para enviarte los correos de tu cuenta y para dejar constancia de que aceptaste estos documentos. | legal |
| 74 | Privacy, section 3: heading | Cookies and browser storage | Cookies y almacenamiento del navegador | legal |
| 75 | Privacy, section 3: text | The app sets one cookie, which keeps you signed in. Your language choice is kept in the storage of your browser. There is no advertising cookie and no tracking cookie. | La aplicación usa una sola cookie, que mantiene tu sesión iniciada. Tu elección de idioma se guarda en el almacenamiento de tu navegador. No hay cookies de publicidad ni de seguimiento. | legal |
| 76 | Privacy, section 4: heading | Who receives your data | Quién recibe tus datos | legal |
| 77 | Privacy, section 4: text | This draft names no outside service. The final text will name each service that handles your data, such as the one that delivers e-mail. | Este borrador no nombra ningún servicio externo. El texto definitivo nombrará cada servicio que trate tus datos, como el que entrega el correo. | legal |
| 78 | Privacy, section 5: heading | Your rights | Tus derechos | legal |
| 79 | Privacy, section 5: text | You can ask what is stored about you, and you can ask to have it deleted. The final text will say how. | Puedes preguntar qué se guarda sobre ti y pedir que se elimine. El texto definitivo dirá cómo. | legal |

Rules for the texts:

- **Placeholders** are the same in both languages: `{{min}}` and `{{max}}` (rows 11, 15, 16), `{{email}}` (rows 26,
  42), `{{version}}` (row 59). Rows 21, 24 and 37 hold link marks (`<terms>`, `<privacy>`, `<link>`): the words
  between the marks are the link, and each language places them in its own word order. How the marks become links
  is the plan's choice, inside the rule that only `shared/i18n` imports the translation library.
- Row 11 gets its number from the app's constant. Rows 15 and 16 get it from the server's field error when the
  server sent one, and from the app's constant after a check in the browser.
- **Which answer shows which text.** The names of the contract's codes are the plan's choice; the meanings are
  fixed: wrong address or password (row 35), address not verified (row 36), the documents' version names are not
  the current ones (row 23), the link is used, expired or broken (rows 48 and 49 on the reset page, row 53 on the
  verify page), too many requests, also for a locked account (row 6). The field codes: empty (rows 12, 14, 17 by
  field), not an e-mail address (row 13), too short (row 15), too long (row 16); any other field code is row 18.
  Any other problem code, and a refused request with no code, is the Phase 1 text of the kind `failed`.
- **No text tells who has an account.** Rows 26, 30, 42 and 43 read the same for every address, and none of them
  says that an account was made. Row 35 names both fields.
- **Rows 58 to 79 are stand-ins.** They say only what the product does in this phase, they claim no legal review,
  and row 63 names 16 as the minimum age (`.planning/QUESTIONS.md`, entries 26 and 27). A later phase that stores
  more, or sets another cookie, changes rows 71 and 75 with it.
- **The footer adds no text.** Its two links show rows 56 and 57, so a link reads exactly as the title of the
  page it opens, in both languages. The footer is on every page, so these two rows are shared texts now.
- Spanish says "correo electrónico" for an address and "correo" or "mensaje" for one e-mail. "Resume" stays
  "currículum", as in Phase 1.
- The ellipsis is the single character "…". Sentences end with a full stop or a question mark; titles, labels,
  buttons, header items and links that stand alone do not.
- Spanish runs longer than English. Every text wraps, and a button grows with its label, on one line.

Roles and names a test can rely on: the `banner` landmark with one `navigation` inside it; links named by rows 1 to
3 and a button named by row 4; one heading of level 1 on every view; text boxes named by rows 8 to 10; checkboxes
named by row 19 and by the text of row 21; buttons named by rows 22, 28, 29, 33, 40 and 45; one `status` region
and, with a problem, one `alert` in a form message; a `note` on each document page; the `contentinfo` landmark
with two links named by rows 56 and 57. On `/sign-up` the consent label holds two links with the same names, so a
test finds a footer link inside the `contentinfo` landmark. A test finds a header link inside the `navigation`
landmark, for the same reason: `/sign-up` has two links named "Sign in" (the header's and the one of row 24), and
`/sign-in` has two links named "Sign up" (the header's and the one of row 37).

---

## UI Considerations

Applicable state considerations resolved: not run yet. The state probe runs after this contract is approved and
replaces the rows below with its results. Until then this table lists each element with the states this contract
fixes; the copy of each state is in the Copywriting Contract and is not repeated here.

| Element | Kind | States this contract fixes |
|---------|------|----------------------------|
| E1 Header account items: the links "Sign in" and "Sign up" for a visitor, the link "Account" and the button "Sign out" for a signed-in user, inside a navigation element | nav | loading: nothing is rendered while the session is not known. error: the visitor's links when the session request fails. overflow and long-text: the right group wraps, no horizontal scroll at 320 px in either language |
| E2 "Sign out" button in the header | interactive-control | loading: `aria-disabled` on the button and `aria-busy` on the navigation. error: the sign-out failure line with the shared request text, and the button works again. long-text: the label stays on one line and the header wraps |
| E3 Sign-up form: e-mail address, password, consent checkbox, submit button | form | empty: empty fields, the box not ticked, no message. partial: a failed check marks each failed field and sends nothing. loading: "Sending…", `aria-busy`, the button waits. error: field errors of the server, the problems "documents changed" and "too many attempts", the four request kinds with the trace id. long-text: labels, errors and the consent sentence wrap inside 400 px |
| E4 Inbox view: a title, two sentences, the buttons "Send the e-mail again" and "Use another address", a link to sign-in | interactive-control, static-content | loading: "Sending…" and the button waits. error: "too many attempts" and the four request kinds in the form message. long-text and overflow: a long e-mail address breaks anywhere; the two buttons wrap |
| E5 Sign-in form: e-mail address, password, submit button, two links | form | empty, partial, loading as E3. error: "wrong address or password", "address not verified" with the button "Send the e-mail again", "too many attempts", field errors, the four request kinds. long-text: messages wrap inside 400 px |
| E6 Forgot-password form: e-mail address, submit button, a link | form | empty, partial, loading as E3. error: field errors, "too many attempts", the four request kinds. long-text: the sentence is at most 560 px wide |
| E7 Reset-password form: new password, submit button, with a done view and a "link does not work" view | form | empty: the form, or the link view when the address has no token. partial: a failed check marks the field. loading as E3. error: field errors stay in the form; a used, expired or broken link shows the link view; the four request kinds. long-text: titles and sentences wrap |
| E8 Verify e-mail status block: a status line that reports the verification request the page sends by itself, with "Try again" | interactive-control | loading: "Verifying…" with the muted dot. error: "the link does not work" as an alert, or one of the four request kinds with the trace id and "Try again". long-text: the message is at most 560 px wide and wraps |
| E9 Form on the verify page for a new verification e-mail: e-mail address and a button | form | empty: one empty field. partial: a failed check marks the field. loading and error as E4 |
| E10 Account page: a title and the account's e-mail address | static-content | long-text and overflow: a long address breaks anywhere inside 560 px. The page also fixes: the line "Checking your session…" while the session is not known, and the failure block with "Try again" when the session request fails |
| E11 Document pages: a title, the draft note, the version line, five sections of a heading and a paragraph | static-content | overflow and long-text: every text wraps inside 560 px; nothing is cut; the page scrolls |
| E12 Shared field parts: text field, password field with "Show password", checkbox | form | empty: no placeholder text. error: red border, `aria-invalid`, the error line above the hint line. long-text: a long label or error wraps; a long value scrolls inside the input |
| E13 Page footer: two navigation links, to the terms page and to the privacy page, in a footer landmark on every page | nav | populated: both links are in the first paint of every page, the same for a visitor and for a signed-in user. loading and error: none, because the footer makes no request and does not wait for the session. overflow and long-text: each link stays on one line, the second link wraps under the first, no horizontal scroll at 320 px in either language. current page: `aria-current="page"` on the link of the open document, with no change of look |

---

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|----------|-------------|-------------|
| none | none | not applicable — no component registry is initialized or used, and no third-party block enters this phase |

The design system is manual: CSS Modules, the tokens of `global.css` and the app's own `shared/ui`. This phase adds
no dependency to the web app (CONTEXT).

---

## Checker Sign-Off

- [ ] Dimension 1 Copywriting: PASS
- [ ] Dimension 2 Visuals: PASS
- [ ] Dimension 3 Color: PASS
- [ ] Dimension 4 Typography: PASS
- [ ] Dimension 5 Spacing: PASS
- [ ] Dimension 6 Registry Safety: PASS
- [ ] Dimension 7 Inventory Provenance: PASS

**Approval:** pending
