---
phase: "1"
slug: "local-run-and-interface-languages"
status: approved
reviewed_at: "2026-12-30"
shadcn_initialized: false
preset: none
created: "2026-12-30"
---

# Phase 1 — UI Design Contract

> Visual and interaction contract for the frontend work of Phase 1: the page header with the language switcher,
> and the start screen at `/` with its status line. The look is a placeholder until the owner gives a product
> design (`.planning/QUESTIONS.md`, entry 9). Every value below is an existing value of the app or a default of
> this contract; the "Source" columns say which.

Scope of the UI in this phase:

- One new piece of page chrome: a header with the product name and the language switcher, on every route.
- One screen: the start screen at `/`, in place of the sample screen. It shows a title, one sentence about the
  product, and one status line about the service.
- Nothing else. No form, no list, no dialog, no navigation menu, no icon, no image, no animation.

Source keys used in the tables: **CONTEXT** = a locked decision of `01-CONTEXT.md`; **code** = a value that exists
in `src/frontend/user-app/src` today; **default** = chosen by this contract, inside the plan's discretion
("the layout and the CSS of the page header and of the status line, with the existing tokens").

---

## Design System

| Property | Value | Source |
|----------|-------|--------|
| Tool | none (manual design system: CSS Modules, the custom properties of `src/app/global.css`, the components of `src/shared/ui`) | CONTEXT |
| Preset | not applicable | — |
| Component library | none. No component library, no form library is added in this phase | CONTEXT |
| Icon library | none. No icon set is added; the one graphic mark is a CSS circle (the status dot) | CONTEXT |
| Font | `"Noto Sans", sans-serif`, as `global.css` sets it on `body`. No font file is added | code |
| Styling | One `*.module.css` beside each component; colors only through `var(--token)`; sizes written in `px`, as the existing modules do | code |
| Color scheme | Light only (`color-scheme: light`). No dark theme | code |

Design system gate: the app has no `components.json`. The question "initialize a preset component system?" is
answered "no" by CONTEXT ("It adds no component library, no form library and no icon set"), so nothing was
installed and no registry is used.

`global.css` gets no new custom property and no changed value in this phase. A new color, a new font size or a new
token is outside this contract.

---

## Component Inventory

Enumerated by `ls src/shared/ui/*.tsx | grep -v '\.test\.tsx$' | wc -l` (run in `src/frontend/user-app`) — 3 components — user-app `src/shared/ui`@3162022 (the app's own module at that commit; it is not an installed package and has no package version) — 2026-12-30.

Cross-check: `grep -c '^export {' src/shared/ui/index.ts` gives 3, the same count. This list is non-exhaustive:
it is what exists today, not a closed allowlist.

| Component | Import path | Notes |
|-----------|-------------|-------|
| `PageTitle` | `@/shared/ui` | The one `h1` of a screen: 32 px, weight 700, line height 1.25, `--bright`, no margin. The start screen uses it unchanged |
| `PrimaryButton` | `@/shared/ui` | `Button` with `variant="filled"`: 40 px high, `--blue` background, `--on-blue` text, 15 px, weight 700. The "Try again" button uses it unchanged, default size |
| `Button` | `@/shared/ui` | The base button (`filled`, `tonal`, `outlined`; `default` 40 px, `compact` 36 px). Not used directly in this phase |

Not in `shared/ui` today, and needed by this phase: a page header and a language select. This contract fixes how
they look and behave. Where their files live and what they are called is the plan's choice, inside the layer rules
(only the `shared/i18n` module imports the translation library).

---

## Spacing Scale

Declared values (multiples of 4, the standard set only):

| Token | Value | Usage in this phase | Source |
|-------|-------|---------------------|--------|
| xs | 4px | Gap between the status message and the trace id line | default |
| sm | 8px | Header vertical padding; gap between the switcher label and the select; gap between the status dot and the message; gap between the title and the sentence; side padding inside the select; row gap of a wrapped header | default |
| md | 16px | Top padding of `main` (`--box-top`, existing); gap between the product name and the switcher; gap between the status text and the "Try again" button | code, default |
| lg | 24px | Page gutter left and right (`--gutter`, existing), for the header and for `main`; gap between the sentence and the status block | code, default |
| xl | 32px | Not used in this phase | — |
| 2xl | 48px | Not used in this phase | — |
| 3xl | 64px | Not used in this phase | — |

The names xs to 3xl are names of this contract only. The app has no spacing custom properties besides `--box-top`
and `--gutter`, and this phase adds none: a module writes `8px`, `16px` and so on.

Exceptions: none in new CSS. Two notes, so nothing is copied by mistake:

- `PrimaryButton` is used unchanged, with its own inner metrics (40 px height, 20 px side padding). This phase does
  not edit `button.module.css`.
- The sample screen's `gap: 12px` goes away with the sample screen. New CSS uses 8 px or 16 px instead.

---

## Typography

Three sizes and two weights, all of them values the app already uses.

| Role | Size | Weight | Line Height | Color | Used for | Source |
|------|------|--------|-------------|-------|----------|--------|
| Display | 32px | 700 | 1.25 | `--bright` | The screen title (`h1`, through `PageTitle`) | code |
| Heading | 15px | 700 | 1.55 | `--bright` | The product name in the header. (The button label is also 15 px / 700, inside the existing `Button`) | default, code |
| Body | 15px | 400 | 1.55 | `--text` | The sentence, the status message, the text inside the select | code |
| Label | 13px | 400 | 1.55 | `--muted` | The label of the language select, the trace id line | code |

- Sizes: 13, 15, 32. Weights: 400, 700. No other size or weight appears in new CSS. The 14 px of the `outlined`
  button variant is not used in this phase.
- 15 px / 1.55 is the `body` rule of `global.css`: new elements inherit it and set only what differs.
- No italic, no underline, no upper-case transform, no letter-spacing.
- Font file: `global.css` names "Noto Sans", and the app ships no font file and loads none from another site. A
  browser without that font shows its own sans-serif. This phase keeps that; so no test asserts a text width or a
  pixel position. The owner's design, or the first phase that ships fonts from the app's own address, settles it.

---

## Color

| Role | Value | Usage | Source |
|------|-------|-------|--------|
| Dominant (60%) | `--bg` `#f5f6f8` | The page background (`body`) and the whole `main` area | code |
| Secondary (30%) | `--surface` `#ffffff` | The header bar and the background of the language select. Its edges: `--line` `#e1e4e9` (header bottom border), `--line-strong` `#c8cdd5` (select border) | code tokens, default use |
| Accent (10%) | `--blue` `#0b62c4` (hover `--blue-hover` `#0954a8`, text on it `--on-blue` `#ffffff`) | See the reserved list below | code |
| Destructive | none used. `--red` `#c0303d` exists as a token | This phase has no destructive action | — |

Accent reserved for exactly these three things:

1. The background of the "Try again" button (`PrimaryButton`), which exists only in the two failure states.
2. The focus ring: the global `:focus-visible` outline, 2 px solid, offset 2 px (existing rule; no component
   overrides or removes it).
3. The border of the language select while the pointer is over it.

Nothing else is blue: not the product name, not the title, not any text, not the status dot. A healthy screen
with no focused control shows no accent color at all.

Semantic status colors, each used only on the 8 px status dot, never on text:

| Token | Value | Meaning |
|-------|-------|---------|
| `--muted` | `#555d68` | Checking: no answer yet |
| `--green` | `#18763a` | Ready |
| `--red` | `#c0303d` | Not ready, and request failed |

The state is always said by the text; the dot repeats it and is hidden from assistive technology.

Text colors: `--bright` for the title and the product name, `--text` for body text, `--muted` for labels and the
trace id. A disabled "Try again" button keeps the existing rule of `Button` (`--line-strong` background, `--text`).

Contrast, calculated with the WCAG relative-luminance formula from the token values (not measured in a browser):

| Pair | Ratio |
|------|-------|
| `--text` on `--bg` / on `--surface` | 13.55 / 14.65 |
| `--bright` on `--bg` / on `--surface` | 17.12 / 18.51 |
| `--muted` on `--bg` / on `--surface` | 6.16 / 6.66 |
| `--on-blue` on `--blue` / on `--blue-hover` | 5.90 / 7.38 |
| `--blue` ring on `--bg` / on `--surface` | 5.46 / 5.90 |
| `--green` dot / `--red` dot on `--bg` | 5.26 / 5.20 |
| `--line-strong` select border on `--surface` | 1.60 |

Known limit: the select border is below the 3:1 that WCAG 1.4.11 asks of a control's edge. The select is still
found by its visible label, its text and the browser's own arrow, and the existing `outlined` button has the same
border. It stays, because the palette is a placeholder and WCAG 2.1 AA is requirement UX-01 of v2.

---

## Layout and Visual Hierarchy

```
+--------------------------------------------------------------------------+
| Resume Constructor                              Language [ English    v ] |  header, --surface, 1px --line below
+--------------------------------------------------------------------------+
   One library, many resumes                                                   h1, 32/700, focal point
   Keep your experience in one library and build a tailored resume ...         15/400, max 560px
                                                                               (24px)
   ● The service is ready.                                                     status line, 15/400
```

Failure states add two things under the status message:

```
   ● The server did not answer in time. Try again.
   Trace ID: 0af7651916cd43dd8448eb211c80319c                                  13/400 --muted, only when there is one
   ( Try again )                                                               PrimaryButton, 16px below
```

Hierarchy, in the order the eye should take it:

1. **Focal point: the screen title** (`h1`, 32 px, weight 700, `--bright`). It is the largest and darkest element.
2. The sentence under it.
3. The status line. It is secondary information at body size.
4. The header is quiet chrome: white bar, 15 px text, no accent.

In a failure state the filled blue "Try again" button is the only accent-colored element on the page, so it
becomes the action anchor.

### Header

| Property | Contract | Source |
|----------|----------|--------|
| Element | A `header` element, the page's `banner` landmark, rendered by the root layout above `main`, so every route has it | CONTEXT |
| Bar | Full window width, background `--surface`, bottom border 1 px solid `--line`. Not sticky: it scrolls with the page | default |
| Inner row | Same box as the page: padding 8 px top and bottom and `--gutter` left and right; content capped at `--box-w` (1120 px) and centred. The left edge of the product name lines up with the left edge of the screen title | default |
| Row layout | Flex row, items centred vertically, product name at the left, switcher at the right, 16 px least gap. One row is 56 px high (8 + 40 + 8) plus the border | default |
| Narrow windows | The row may wrap: the switcher drops under the product name with an 8 px row gap. No horizontal scroll bar at a window width of 320 px, in either language | default |
| Product name | Plain text, 15 px / 700, `--bright`, never wraps inside itself. Not a heading and not a link in this phase (there is one route) | default |

### Language switcher

| Property | Contract | Source |
|----------|----------|--------|
| Element | A native `select` with a visible `label` bound to it. No custom menu | CONTEXT |
| Label | To the left of the select, 8 px gap, 13 px / 400, `--muted`, does not wrap | default |
| Select | Height 40 px (the height of `Button`), side padding 8 px, width fits the longest option, `font: inherit` (15 px / 400), color `--text`, background `--surface`, border 1 px solid `--line-strong`, radius 6 px (the radius of the `outlined` button), pointer cursor | default |
| Hover | Border color `--blue` | default |
| Focus | The global `:focus-visible` outline | code |
| Native parts | `appearance` is left as the browser sets it: the arrow and the open list are the browser's own. Where an engine ignores a border, a radius or a height on a native select, that is accepted: no engine-specific workaround, and no test asserts the pixels of the select | default |
| Options | One per interface language, in the fixed order English, Español. The order does not change with the interface language | CONTEXT, default |

### Start screen (`/`)

| Property | Contract | Source |
|----------|----------|--------|
| Container | One `section` inside the page box of the root layout. It sets no padding of its own: the root layout gives the 16 px top offset and the 24 px gutter | code |
| Title | `PageTitle`, the only heading on the page | code |
| Sentence | A `p`, 8 px under the title, body style, no margin of its own, max width 560 px | default |
| Status block | 24 px under the sentence; every part is left-aligned with the title | default |
| Status line | The dot, 8 px gap, the message. Body style. The message wraps freely; the dot stays beside its first line | default |
| Status dot | A circle 8 px wide and high, filled with the state's color, drawn in CSS, `aria-hidden="true"` | default |
| Trace id line | 4 px under the message, label style (13 px, `--muted`), wraps anywhere so a long id never widens the page | code (style), default |
| "Try again" | `PrimaryButton`, default size, 16 px under the status text, width fits its label | code |

Sizes that are not spacing steps, listed once: 1 px borders; the 8 px dot; the 40 px control height; the 6 px
select radius; the 560 px text measure; the 1120 px page box (`--box-w`).

No skeleton, no spinner, no transition and no animation in this phase.

---

## Interaction Contract

### Interface language

| Behaviour | Contract | Source |
|-----------|----------|--------|
| First paint | The first paint is already in the resolved language, and `lang` on the `html` element matches it. A Spanish reader never sees English flash by | CONTEXT (bundled files), default |
| Which language | The saved choice; else the first language of the browser's list that the app has (`es` or `es-…` gives Spanish, `en` or `en-…` gives English); else English | CONTEXT |
| The select shows | The current interface language as its value | CONTEXT |
| Changing it | Every text on the page changes at once, with no reload, no confirmation and no message. `lang` on the `html` element follows. The choice is saved, and a reload shows the same language | CONTEXT |
| Storage that fails | Storage that cannot be read or written counts as "no saved choice". The switch still applies to the open page, and no error is shown | default |
| Status request | A language change sends no request. The status line keeps its state and shows the same state in the new language | default |
| Address | The language never appears in the address | CONTEXT |
| Page title | The document title stays "Resume Constructor" in every language | CONTEXT |
| Keyboard | Native: Tab reaches the select; arrow keys and typing a letter change it. The select is the first control in the tab order | default |

### Status line

The screen asks the backend once when it opens. There is no timer and no polling.

| State | When | Dot | Message | Trace id | "Try again" | Announced as |
|-------|------|-----|---------|----------|-------------|--------------|
| Checking | No answer yet | `--muted` | "Checking" text | no | no | `role="status"` |
| Ready | The backend answered "ready" | `--green` | "Ready" text | no | no | `role="status"` |
| Not ready | The backend answered "not ready" | `--red` | "Not ready" text | when the answer has one | yes | `role="alert"` |
| Request failed | The request failed; the shared display mapper gives one of four kinds | `--red` | The text of that kind | when the answer has one | yes | `role="alert"` |

Rules:

- "Checking" shows only while the screen has no answer at all: on the first load, and during the one automatic
  re-ask after an aborted request. No delay is added to make it visible.
- An aborted request is never shown as a failure. The screen stays on "Checking" and asks once more by itself;
  when that request is aborted too, it shows "Request failed" with the kind `failed`. This is today's behaviour of
  the sample screen, kept.
- "Try again" repeats the request. While that request runs, the current message stays, and the button is disabled;
  the line does not jump back to "Checking". The same holds for any other re-ask after a first answer.
- The alert region holds the message only. The trace id line and the button are outside it, as on the sample screen.
- An answer the app cannot read, including a status value it does not know, is the kind `invalid-response`.
- The `title` and the `detail` of a problem answer are never shown. No file path, database name or error text of
  the server reaches the page.
- The trace id is shown as the server sent it, as selectable text.
- Known limit: when "Try again" succeeds, the button leaves the page and keyboard focus returns to the document.
  No focus handling is added in this phase; it belongs to UX-01 (v2).

---

## Copywriting Contract

Every text below lives in the translation files, in English and in Spanish; none is a literal in a component.
Spanish is one neutral variant under `es`, with the informal "tú", and avoids direct address where it can. The
texts are drafts of this phase (`.planning/QUESTIONS.md`, entries 8 and 9). The key names and the namespaces are the
plan's choice; the column "Where" says only which texts are shared by later screens.

| Element | Copy |
|---------|------|
| Primary CTA | "Try again" / "Volver a intentar". It exists only in the two failure states. A healthy start screen has no call to action: no account exists before Phase 2, so there is no next step to offer |
| Empty state heading | Not applicable: this phase shows no list and no stored data. The nearest case, "no answer yet", is the Checking state |
| Empty state body | "Checking the service…" / "Verificando el servicio…". It needs no next step: the line changes by itself when the answer arrives |
| Error state | Five messages, each a problem and a way out: "not ready" and the four kinds of a failed request below, each followed by the "Try again" button |
| Destructive confirmation | None. This phase has no destructive action: nothing is deleted, and a language change loses nothing |

### All texts

| # | Element | English | Spanish | Where |
|---|---------|---------|---------|-------|
| 1 | Product name (header, document title) | Resume Constructor | Resume Constructor | shared |
| 2 | Language select label | Language | Idioma | shared |
| 3 | Option for English | English | English | shared |
| 4 | Option for Spanish | Español | Español | shared |
| 5 | Screen title (`h1`) | One library, many resumes | Una biblioteca, muchos currículums | start screen |
| 6 | Sentence | Keep your experience in one library and build a tailored resume for every job in minutes. | Guarda tu experiencia en una sola biblioteca y crea en minutos un currículum adaptado a cada puesto. | start screen |
| 7 | Status: checking | Checking the service… | Verificando el servicio… | start screen |
| 8 | Status: ready | The service is ready. | El servicio está listo. | start screen |
| 9 | Status: not ready | The service is not ready yet. Try again in a moment. | El servicio aún no está listo. Vuelve a intentarlo en un momento. | start screen |
| 10 | Request failed, kind `failed` | The server failed to answer. Try again. | El servidor no pudo responder. Vuelve a intentarlo. | shared |
| 11 | Request failed, kind `offline` | The app cannot reach the server. Check your connection and try again. | La aplicación no puede conectarse con el servidor. Revisa tu conexión y vuelve a intentarlo. | shared |
| 12 | Request failed, kind `timed-out` | The server did not answer in time. Try again. | El servidor no respondió a tiempo. Vuelve a intentarlo. | shared |
| 13 | Request failed, kind `invalid-response` | The server sent an answer the app cannot read. Reload the page and try again. | El servidor envió una respuesta que la aplicación no puede leer. Recarga la página y vuelve a intentarlo. | shared |
| 14 | Button | Try again | Volver a intentar | shared |
| 15 | Trace id line | Trace ID: {{traceId}} | ID de seguimiento: {{traceId}} | shared |

Rules for the texts:

- **Rows 1, 3 and 4 read the same in both languages on purpose.** The product name is not translated. A language
  is listed by its own name, whatever the interface language is: each option shows the name that the language's
  own translation files give it, and carries that language's code in its `lang` attribute. So a later language
  brings its own name with its files.
- Row 5 is the owner's core value from `.planning/PROJECT.md`, used as the title, because the header already shows
  the product name and a screen has one `h1`. Row 6 is the "one sentence that says what the product is".
- Row 15 has one placeholder, `{{traceId}}`, the same in both languages.
- The ellipsis is the single character "…", in both languages. Sentences end with a full stop; the title, the
  labels and the button do not.
- Spanish for "resume" is "currículum" (plural "currículums") in this phase. The final word is the owner's
  choice, open for Phase 12.
- No text is cut with an ellipsis or clipped. Spanish runs longer than English; every text wraps, and the button
  and the select grow with their text.
- The texts of the sample screen ("Sample greeting", "Loading the greeting…", "Mood: …") leave with it.

Roles and names a test can rely on: the `banner` landmark; a select named "Language" / "Idioma"; one heading of
level 1; a `status` region for Checking and Ready; an `alert` for the two failure states; a button named
"Try again" / "Volver a intentar".

---

## UI Considerations

Applicable state considerations resolved: all. The probe ran on the five elements of this contract after the
checker approved it. Each row is a truth the build must make true; the copy of each state is in the Copywriting
Contract and is not repeated here.

| Element | Category | Status | Truth |
|---------|----------|--------|-------|
| E1 Page header | populated | resolved (explicit) | The header shows the product name and the language select in the first paint, with no request |
| E1 Page header | overflow, long-text | resolved (explicit) | At 320 px the header row wraps, the product name stays on one line, and the page has no horizontal scroll |
| E1 Page header | empty, loading, error, partial, zero-one-many | dismissed | The header makes no request and holds no list and no stored data |
| E2 Language select | populated | resolved (explicit) | The select lists "English" and "Español", shows the active language, and a change applies at once and is still there after a reload |
| E2 Language select | error | resolved (explicit) | When the browser's storage cannot be read or written the switch still applies for the visit, and nothing is shown; an unknown saved value falls back to detection |
| E2 Language select | long-text, overflow | resolved (explicit) | The select is as wide as its longest option, and the header wraps instead of clipping it |
| E2 Language select | empty, loading, partial, zero-one-many | dismissed | The language files are bundled, and the list of languages is fixed by the app |
| E3 Screen title and sentence | overflow, long-text | resolved (explicit) | The title and the sentence wrap, the sentence is at most 560 px wide, and nothing is cut off |
| E4 Status line | loading | resolved (explicit) | While no answer has arrived the line shows the checking text |
| E4 Status line | populated | resolved (explicit) | When the backend answers ready the line shows the ready text |
| E4 Status line | error | resolved (explicit) | "Not ready" and each of the four kinds of a failed request show their own text and the "Try again" button, with the trace id when the server sent one; the problem's title and detail are never shown |
| E4 Status line | long-text, overflow | resolved (explicit) | A long message wraps, the dot stays on the first line, and the trace id may break anywhere |
| E4 Status line | empty, partial, zero-one-many | dismissed | The answer is one status value, never a list and never a part of one |
| E5 "Try again" button | loading | resolved (explicit) | While its request runs the button is disabled and the current message stays |
| E5 "Try again" button | error | resolved (explicit) | When the new request fails the failure state stays and the button is enabled again |
| E5 "Try again" button | long-text | resolved (explicit) | The button grows with its label, on one line |

---

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|----------|-------------|-------------|
| none | none | not applicable — no component registry is initialized or used, and no third-party block enters this phase |

The design system is manual: CSS Modules, the tokens of `global.css` and the app's own `shared/ui`. The only new
frontend dependencies of the phase are the two translation packages that CONTEXT names (`i18next`,
`react-i18next`); they bring no styles and no visual components.

---

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS
- [x] Dimension 7 Inventory Provenance: PASS

**Approval:** pending
