---
phase: "3"
slug: "google-sign-in"
status: approved
reviewed_at: "2026-12-31"
shadcn_initialized: false
preset: none
created: "2026-12-31"
---

# Phase 3 — UI Design Contract

> Visual and interaction contract for the frontend work of Phase 3: a "Continue with Google" button on the sign-in
> page and on the sign-up page, the consent page `/sign-up/google`, the section "Ways to sign in" on the account
> page, and the texts for every result the Google callback sends the browser back with. The look is a placeholder
> until the owner gives a product design (`.planning/QUESTIONS.md`, entries 9 and 71). This contract builds on the
> approved Phase 2 contract (`02-UI-SPEC.md`): every token, component, text rule, focus rule and alert rule of
> Phase 2 stands, and only what is new or changed is written here. The "Source" columns say where a value comes
> from.

Scope of the UI in this phase:

- `/sign-in` and `/sign-up`: one new block under the password form, the word "or" and the button "Continue with
  Google". `/sign-in` also gets a page notice under its title, for the result of a trip to Google.
- One new page, `/sign-up/google`: the consent page that finishes a Google sign-up.
- `/account`: a new section "Ways to sign in" with two rows, Password and Google.
- Changed texts on two existing pages: the "verified" text of `/verify-email` and three paragraphs of `/privacy`.
- Nothing else. No Google logo, no image, no icon, no dialog, no menu, no confirmation step, no animation, no new
  dependency, no new custom property in `global.css`, and no new part of `src/shared/ui`.

Outside this contract: the page of the local stand-in provider (a developer page in English, served by the backend
in Development only; CONTEXT records it as the one exception to the translation rule), and the texts of e-mails.

Source keys used in the tables: **CONTEXT** = a locked decision of `03-CONTEXT.md`; **P2** = fixed by the approved
Phase 2 contract; **P1** = fixed by the approved Phase 1 contract; **review** = a finding of `02-UI-REVIEW.md` that
new screens must not repeat; **code** = a value that exists in `src/frontend/user-app/src` today; **default** =
chosen by this contract with the safest value, inside the plan's discretion ("the layout and the CSS of the Google
button, the consent page and the 'Ways to sign in' section, with the existing tokens and `shared/ui`"). The owner
answered no question in this run; every **default** is listed again in "Defaults chosen without the owner".

---

## Design System

| Property | Value | Source |
|----------|-------|--------|
| Tool | none (manual design system: CSS Modules, the custom properties of `src/app/global.css`, the components of `src/shared/ui`) | P1, P2 |
| Preset | not applicable | — |
| Component library | none. No dependency is added to the web app in this phase | CONTEXT |
| Icon library | none. The graphic marks are the CSS status dot and the browser's own checkbox. No Google logo is used | P2, CONTEXT |
| Font | `"Noto Sans", sans-serif`, as `global.css` sets it on `body`. No font file is added | code |
| Styling | One `*.module.css` beside each component; colors only through `var(--token)`; sizes written in `px` | P1 |
| Color scheme | Light only (`color-scheme: light`). No dark theme | code |
| Form checks | React state and Zod in the browser; the server checks every rule again and is the authority | P2 |

Design system gate: the app has no `components.json`. The question "initialize a preset component system?" is
answered "no" by CONTEXT ("No dependency is added to the web app"), so nothing was installed and no registry is
used.

`global.css` gets no new custom property and no changed value in this phase.

---

## Component Inventory

Enumerated by `ls src/shared/ui/*.tsx | grep -v '\.test\.tsx$' | wc -l` (run in `src/frontend/user-app`) — 9 components — user-app `src/shared/ui`@1ecb699 (the app's own module at that commit; it is not an installed package and has no package version) — 2026-12-31.
Mismatch: `grep -c '^export {' src/shared/ui/index.ts` reported 8, filesystem has 9.

The ninth file, `field-error-line.tsx`, is an inner part of the fields and is not exported; the 8 export lines of
`index.ts` export the 8 components below and two functions, `focusPageTitle` and `textLinkClassName`. This list is
non-exhaustive: it is what exists today, not a closed allowlist.

| Component | Import path | Notes for this phase |
|-----------|-------------|----------------------|
| `PageTitle` | `@/shared/ui` | The one `h1` of every screen and view; takes focus from code (`focusPageTitle`) |
| `PrimaryButton` | `@/shared/ui` | The one filled button of a view: "Create account" on the consent page, "Add a password" on the account page, "Try again" |
| `Button` | `@/shared/ui` | `variant="tonal"`, default size (40 px): "Continue with Google", "Connect Google", "Disconnect Google", "Remove password". The `outlined` variant and the `compact` size stay unused |
| `TextField` | `@/shared/ui` | Not used directly; the password field wraps it |
| `PasswordField` | `@/shared/ui` | The one field of the add-password form, with its hint and "Show password". One change, see "Changes to the Phase 2 contract" |
| `CheckboxField` | `@/shared/ui` | The consent box of the consent page |
| `FormMessage` | `@/shared/ui` | Every message of this phase: the page notice, the message of the Google block, the message of each row, the message of the consent form, the status blocks. Its `status` element has two tones, `progress` (the muted dot) and `success` (the green dot); a problem is its `alert` with the red dot. The cancelled notice (row 83) uses `progress` |
| `TextLink` | `@/shared/ui` | The link "Back to sign up"; the two document links inside the consent label |

Parts of the account feature that this phase uses again and does not copy (`src/features/account`): the consent
label with its two document links (now used by two forms, so it is one part of the feature), the request hook of
the forms, the hook of the error lines, the button "Try again", the description-list look of the account's e-mail
line. `RichText` of `@/shared/i18n` turns the link marks of a text into links.

No new part of `src/shared/ui` is built. The word "or", the Google block, the page notice, the section, its rows
and the sentence under an unavailable button are styled where they are used, in the account feature.

---

## Spacing Scale

Declared values (multiples of 4, the standard set only). The table lists the uses this phase adds; every use of
Phase 2 stands.

| Token | Value | New usage in this phase | Source |
|-------|-------|-------------------------|--------|
| xs | 4px | The name of a row to its state value | default |
| sm | 8px | The state value of a row to the row's button; a button to the sentence under it; the title of the consent page to the sentence under it | default, P2 |
| md | 16px | The title of `/sign-in` to the page notice; the word "or" to what is above it and to the Google button below it; the Google block to the links under it; a control to its message; the section heading to the first row and to the section's status block; the state value "Not set" to the first line of the add-password form; a message to "Try again" | default, P2 |
| lg | 24px | One row to the next; on the consent page the sentence to the address, the address to the consent box, and the consent box to the submit button; the last line of the add-password field to its submit button; the page notice to the first field | default, P2 |
| xl | 32px | The account's e-mail line to the heading "Ways to sign in" | default |
| 2xl | 48px | Not used in this phase | — |
| 3xl | 64px | Not used in this phase | — |

The names xs to 3xl are names of this contract only; a module writes `8px`, `16px` and so on, as in Phase 2.

Exceptions: none in new CSS. `Button` keeps its own inner metrics (40 px height, 20 px side padding, 20 px radius).

Sizes that are not spacing steps are those of Phase 2 and no new one: 1 px borders, the 8 px dot, the 16 px
checkbox, the 40 px control height, the 6 px radius of inputs, the 400 px form column, the 560 px text measure.

---

## Typography

Three sizes and two weights, the same as Phase 1 and Phase 2. No new size and no new weight.

| Role | Size | Weight | Line Height | Color | Used for in this phase | Source |
|------|------|--------|-------------|-------|------------------------|--------|
| Display | 32px | 700 | 1.25 | `--bright` | The title of the consent page (`h1`, through `PageTitle`) | P1 |
| Heading | 15px | 700 | 1.55 | `--bright` | The section heading "Ways to sign in" (`h2`), the same look as a section heading of a document page. (Button labels are also 15 px / 700, inside `Button`) | P2 |
| Body | 15px | 400 | 1.55 | `--text` | Sentences, messages, the state value of a row, the address on the consent page, the consent label, links | P2 |
| Label | 13px | 400 | 1.55 | `--muted` | The word "or"; the name of a row; the sentence under an unavailable button; field labels, hint lines and the trace id line as in Phase 2 (an error line: `--red`) | P2, default |

- Sizes: 13, 15, 32. Weights: 400, 700.
- Underline keeps its one meaning, a link. No italic, no upper-case transform, no letter-spacing.
- No text is cut with an ellipsis or clipped. Every text wraps; an e-mail address and a trace id may break anywhere
  (`overflow-wrap: anywhere`).
- A button label stays on one line, and CSS says so (`white-space: nowrap`): it does not rest on the present labels
  being short (review, fix 5). Whether the rule sits in `Button` itself or in each module is the plan's choice.
- The app ships no font file, so no test asserts a text width or a pixel position.

---

## Color

| Role | Value | Usage | Source |
|------|-------|-------|--------|
| Dominant (60%) | `--bg` `#f5f6f8` | The page background and the whole `main` area. The new block, the consent page and the section sit directly on it: no card, no panel, no divider line | P2 |
| Secondary (30%) | `--surface` `#ffffff` | The header bar, the inputs. The tonal buttons use `--chip` `#d3ddec` with `--on-chip` `#142a45` (hover `--chip-hover` `#c8d4e6`) | P2, code |
| Accent (10%) | `--blue` `#0b62c4` (hover `--blue-hover` `#0954a8`, text on it `--on-blue` `#ffffff`) | The five reserved uses of Phase 2, listed below. This phase adds none | P2 |
| Destructive | none used | This phase has no destructive action. Removing a way in can be undone by adding it again and asks no confirmation (CONTEXT), so "Remove password" and "Disconnect Google" are tonal buttons, not red ones | CONTEXT, default |

Accent reserved for exactly these five things, unchanged:

1. The background of the one filled button of a view: "Create account", "Add a password", or "Try again".
2. The focus ring: the global `:focus-visible` outline, 2 px solid, offset 2 px.
3. The border of an input while the pointer is over it. An input with an error keeps its `--red` border.
4. A text link inside the page content and in the footer, always underlined.
5. The fill of a ticked checkbox (`accent-color: var(--blue)`).

Nothing else is blue. In particular "Continue with Google" is not blue: it is a tonal button, so the password
form keeps the one filled button of the view. A view has at most one filled button; on `/account` that is the
submit button of the add-password form when the form is shown, or "Try again" when a request failed, and no button
is filled when neither is on the page.

Semantic status colors, as in Phase 2, with one added use of the muted dot:

| Token | Value | Where |
|-------|-------|-------|
| `--muted` | `#555d68` | The dot while a request runs or while the page checks something; new: the dot of a notice that is neither good nor bad, a cancelled Google sign-in (row 83) |
| `--green` | `#18763a` | The dot of a result that went well (rows 88, 107, 108, 109) |
| `--red` | `#c0303d` | The dot of a problem; the border of an input that has an error; the text of a field's error line |

The state is always said by a text; the dot repeats it and is hidden from assistive technology.

Contrast: this phase adds one pair of colors, `--muted` on `--surface-2` (`#eaedf1`) 5.67, the label of a button that
waits or is unavailable (changed after the screen review). The other pairs are in the table of the Phase 2 contract:
`--muted` on `--bg` 6.16 (the word "or", a row name, the sentence under an unavailable button); `--on-chip` on
`--chip` and on `--chip-hover` 10.59 and 9.69 (the tonal buttons); `--on-blue` on `--blue` 5.90. The known limit of
the input border (1.60:1) carries over.

---

## Layout and Visual Hierarchy

Every screen is one `section` inside the page box, left-aligned with the title, as in Phase 2. The two widths
stand, and every new block is inside one of them (review, fix 1: no message runs wider than its column):

- **Form column: 400 px.** The Google block with its message; the consent form with its message and its link; the
  add-password form.
- **Text measure: 560 px.** The page notice of `/sign-in`; the sentence and the address of the consent page; the
  status block of the consent page; the whole section "Ways to sign in", so every row message, every sentence
  under a button and the section's status block stay inside it.

One rule places every message of this phase: **a message sits 16 px under the control that started its request**,
so no field and no button above it moves when it appears. What is under a message moves down by its height plus
16 px, as the links already do in Phase 2. The result of a trip to Google has no control on the page that started
it, so it has a place of its own on each page, see "The result of a trip to Google".

Hierarchy, in the order the eye should take it: the title; the fields or the sentence; the one filled button; the
messages; then the tonal buttons and the links. On `/sign-in` and `/sign-up` the password form stays the first way
and the Google button is the second: it is tonal and sits under the form.

### The Google block on `/sign-in` and `/sign-up`

```
Sign in                                                   h1
● An account with the e-mail address of this Google ...   page notice, 16px under the title, max 560px
                                                          (only after a trip to Google; 24px to the first field)
E-mail address
[ name@example.com               ]
Password
[ ************                   ]
[ ] Show password

( Sign in )                                               PrimaryButton
● The e-mail address or the password is wrong. ...        message of the password form
( Send the e-mail again )                                 only after "address not verified"
                                                          (16px)
or                                                        13/400 --muted, left-aligned
                                                          (16px)
( Continue with Google )                                  tonal Button, 40px, width fits its label
● Opening Google…                                         message of the Google block, 16px under its button
                                                          (16px)
Forgot your password?                                     the links of Phase 2
No account yet? Sign up
```

| Part | Contract | Source |
|------|----------|--------|
| Place | Under the password form: after the submit button, after the form's message when one shows, and on `/sign-in` after the button "Send the e-mail again" when it shows. The links of Phase 2 come after the block. On `/sign-up` the block belongs to the form view; the inbox view does not have it | CONTEXT, default |
| Word "or" | One line of text, label style (13 px, `--muted`), left-aligned like the buttons, 16 px under what is above it. It is a paragraph that assistive technology reads; it has no line beside it | CONTEXT, default |
| Button | `Button` with `variant="tonal"`, default size, `type="button"`, 16 px under the word "or". Its label is text only, on one line, and its width fits the label. No logo, no icon, no image | CONTEXT |
| Message of the block | A form message 16 px under the Google button, inside the form column. It holds the progress and the failure of the start request only. It is a second message beside the form's own: each sits under its own button | default |
| Links | 16 px under the Google button at rest, and 16 px under the block's message (or its trace id line) when one shows | P2, default |
| Consent box on `/sign-up` | It belongs to the password form only. The Google button works whether the box is ticked or not, because a Google sign-up asks for the acceptance on its own page | CONTEXT |
| Narrow windows | Nothing new can force a sideways scroll at 320 px: the word wraps, and the button with its longest label ("Continuar con Google") fits the 272 px that such a window leaves inside the page gutters | default |

The look of the button is a placeholder, and one fact about it is recorded for the owner. Google's branding
guidelines for a sign-in button (`developers.google.com/identity/branding-guidelines`, read on 2026-12-31) name
"Continue with Google" as one of three recommended wordings and allow its translation, and they ask that a custom
button always shows the standard color "G" logo. The plain button has no logo, so it does not follow those
guidelines yet. The logo is a brand asset under Google's terms, which is a decision of the owner
(`.planning/QUESTIONS.md`, entry 71); it has to be settled before the real Google client is shown to the public.

### `/sign-up/google`, the consent page

```
Sign up with Google                                       h1, the same in every state
Google confirmed your e-mail address. Read and accept ... 15/400, max 560px, 8px under the title
                                                          (24px)
E-mail address                                            13/400 --muted
name@example.com                                          15/400, 4px under the label, may break anywhere
                                                          (24px)
[ ] I accept the Terms of Service and the Privacy Policy. Both open in a new tab.
                                                          (24px)
( Create account )                                        PrimaryButton
● Sending…                                                form message, 16px under the button
Back to sign up                                           text link, 16px under the button or the message
```

| State | What the page shows under the title | Source |
|-------|-------------------------------------|--------|
| Checking | A status block 24 px under the title, max 560 px: the muted dot and row 91, in a `status` element. Nothing else | default |
| Form | The sentence (row 90); the address as a description list with one term (row 8) and one value, the look of the account's e-mail line; the consent box with the label of the sign-up form (row 21), not ticked; "Create account" (row 22); the form message; the link "Back to sign up" (row 93) | CONTEXT, default |
| Ended (no pending sign-up) | The status block: the red dot and row 92 as an `alert`; 16 px under it the link "Back to sign up". No form | CONTEXT, default |
| Request failed | The status block: the red dot, the shared text of the kind as an `alert`, the trace id line, and "Try again" (`PrimaryButton`) 16 px under it: the same look as `/verify-email` | P2 |

The address is shown and cannot be edited: it came from Google. The page says nothing about a password; the
account page shows "Not set" right after the sign-up.

### `/account`, the section "Ways to sign in"

The section is shown in the loaded state of the page only, 32 px under the account's e-mail line. It is a
`section` named by its heading, and each row is a `group` named by its row name.

```
Your account                                              h1
                                                          (24px)
E-mail address                                            13/400 --muted
name@example.com                                          15/400
                                                          (32px)
Ways to sign in                                           h2, 15/700 --bright
                                                          (16px)
Password                                                  row name, 13/400 --muted
Set                                                       state value, 15/400, 4px under the name
( Remove password )                                       tonal, 8px under the state value
● Sending…                                                row message, 16px under the button
                                                          (24px)
Google                                                    row name
Not connected                                             state value
( Connect Google )                                        tonal
```

The same section for an account that came through Google and has no password:

```
Password
Not set
                                                          (16px)
New password                                              label
[ ************                   ]                        input, max 400px
At least 12 characters.                                   hint line
[ ] Show password
                                                          (24px)
( Add a password )                                        PrimaryButton
                                                          (24px)
Google
Connected
( Disconnect Google )                                     tonal, unavailable: the waiting look, aria-disabled
Google is your only way to sign in. Add a password ...    13/400 --muted, 8px under the button
```

| Part | Contract | Source |
|------|----------|--------|
| Heading | `h2`, heading style, row 94. It takes focus from code only (`tabIndex={-1}`), see "Focus" | default |
| Row | The name (label style), 4 px, the state value (body style), then the row's control, then the row's message. Rows are 24 px apart. The order is fixed: Password, then Google | CONTEXT, default |
| Password, set | State value row 96; the tonal button "Remove password" (row 100) 8 px under it | CONTEXT |
| Password, not set | State value row 97; 16 px under it the add-password form: one password field with the label "New password" (row 10), the hint (row 11) and "Show password" (row 19), then "Add a password" (row 101) as the `PrimaryButton`, 24 px under the field's last line. The form is at most 400 px wide | CONTEXT, default |
| Google, connected | State value row 98; the tonal button "Disconnect Google" (row 103) | CONTEXT |
| Google, not connected | State value row 99; the tonal button "Connect Google" (row 102) | CONTEXT |
| The last way in | When the account has one way in, its remove button is shown as unavailable: `aria-disabled="true"`, the disabled look of `Button` (`--surface-2` background, `--muted`, `not-allowed` cursor). 8 px under it one sentence in label style says why and what to do first (row 104 or 105), and the button is described by it (`aria-describedby`). A press sends nothing. The button stays in the tab order, so the sentence is read when focus reaches it | CONTEXT, default |
| Row message | One form message per row, 16 px under the row's control, or under the sentence of an unavailable button. It is a part of the row, not of the form: it stays on the page when the row's control changes, so the result of a change is written into the `status` element that was there before | P2, default |
| Section, checking | While the first answer about the ways in is not there: 16 px under the heading, one `status` line with the muted dot and row 106. No row, no skeleton | default |
| Section, request failed | 16 px under the heading: the red dot, the shared text of the kind as an `alert`, the trace id line, and "Try again" (`PrimaryButton`) 16 px under it. No row | P2, default |
| Narrow windows | No sideways scroll at 320 px in either language: every sentence wraps, each button is on its own line, and the longest label ("Añadir una contraseña") fits the 272 px that such a window leaves inside the page gutters | default |

No skeleton, no spinner, no transition and no animation in this phase.

---

## Interaction Contract

### Who sees which page

| Page | Visitor | Signed-in user | Source |
|------|---------|----------------|--------|
| `/sign-up/google` | Shown at once, without waiting for the session answer | Sent to `/account` as soon as the session answer says "signed in", with a move that replaces the history entry | CONTEXT, P2 |
| Every other page | As in Phase 2 | As in Phase 2 | P2 |

`/sign-up/google` is a page for visitors only, like `/sign-in` and `/sign-up`, so it is no return address. In the
header it shows the visitor's links, and neither is marked as the current page. The document title stays "Resume
Constructor" on every page.

### Leaving for Google

"Continue with Google" on `/sign-in` and `/sign-up`, and "Connect Google" on `/account`, start the same trip.

| Step | Contract | Source |
|------|----------|--------|
| Press | The app sends the start request: the purpose (sign in, or connect to the signed-in account) and, on `/sign-in`, the `returnTo` value the page holds, as it is. On `/sign-up` no return address is sent | CONTEXT |
| While it runs | The message under the button holds "Opening Google…" (row 82) with the muted dot, in its mounted `status` element. The block (on `/account` the section) has `aria-busy="true"`. The button has `aria-disabled="true"`, keeps keyboard focus and ignores a second press | P2 |
| Answer with an address | The app moves the browser to that address. The text and the waiting look stay until the page is gone: nothing flashes back to rest. When the page is still there after 15 seconds, because the move was stopped, the button is at rest again (added after the code review) | CONTEXT, default |
| Shown again from the history | When the browser shows the page again without loading it (Back from the provider's page), the block is at rest: no text and a button that works | default |
| Failed request | The four kinds show their Phase 1 texts in the message under the button, as an `alert`, with the trace id line when the server sent one. The button works again and keeps focus; it is the retry | P1, P2 |
| Problem codes | Too many attempts: row 6. On `/account`: a Google account is already connected to this account: row 112, and the app asks for the ways in again. A `401` without a known code follows the session rule of Phase 2. Any other code: the `failed` text with the trace id line | CONTEXT, P2 |
| One request at a time | On `/sign-in` and `/sign-up`, while the password form's request runs the Google button waits too, and while the start request runs the submit button (and "Send the e-mail again") waits too: each has `aria-disabled="true"` and the waiting look. Each message belongs to its own button and leaves only when that button starts a new request, or when the page is left | P2, default |
| Enter in a field | Submits the password form, as before. It never presses the Google button | default |

### The result of a trip to Google

The callback always sends the browser to a page of the app, and a refusal or a failure adds one value
`google=<code>` to the address (CONTEXT). The names of the codes are the plan's choice; the meanings are fixed:

| Meaning of the code | Lands on | Text | Shown as |
|---------------------|----------|------|----------|
| The visitor cancelled at the provider | `/sign-in` or `/account` | Row 83 | The muted dot, in the `status` element |
| The sign-in failed (the provider, the state check, an old flow) | `/sign-in` or `/account` | Row 84 on `/sign-in`, row 113 on `/account` | The red dot, an `alert` |
| Google does not say the address is verified | `/sign-in` | Row 85 | The red dot, an `alert` |
| An account with that address exists and is not linked to this Google account: it has no Google link, or it is linked to another Google account with the same address | `/sign-in` | Row 86 | The red dot, an `alert` |
| The Google account is linked to another account | `/account` | Row 87 | The red dot, an `alert` |
| Google is now connected | `/account` | Row 88 | The green dot, in the `status` element |

- **Where it is shown.** On `/sign-in`: a page notice, a form message 16 px under the title and 24 px above the
  first field, at most 560 px wide. The Google button is the last control of that page and the texts say what to
  do with the password form, so the notice stands above the form, where the visitor reads first. On `/account`:
  the message of the Google row, because the text is about that row and the row's next request replaces it in
  place.
- **Reading the value.** The app reads the value where the route checks its search values, shows the text and
  removes the value from the address with a move that replaces the history entry. `returnTo` stays in the address
  of `/sign-in`. A reload and "Back" do not show the text again. The move changes no path, so it moves no focus.
- **Not in the first paint** (review: an alert that is on the page when it loads is often not announced). The
  `status` element of the notice is in the first render and is empty. The text is written into it, or the `alert`
  is added as a new element, after the page is on screen. On `/account` the text waits for the Google row, which
  is on the page only after the answer about the ways in: the row renders with its empty `status` element first,
  and the text (or the new `alert`) is written in a later render. So the `status` element is there before its
  text, as the form message part needs for a result to be announced.
- **Unknown and misplaced values.** A value that is none of the codes, and a code that does not belong to the page
  (the table above), is removed from the address and shows nothing.
- **"Connected" tells the truth.** Row 88 is written only when the answer about the ways in says that Google is
  connected. When it says otherwise, nothing is written.
- **How long it stays.** The page notice of `/sign-in` stays until the page is left; nothing on the page removes
  it: the form moves down once, when the notice is written, and never after. The text in the Google row leaves
  when that row starts a new request, and when an answer about the ways in makes it untrue (see "A row's message").
- **No trace id line.** The callback answers with a redirect, so no trace id reaches the app. Rows 84 and 113
  are texts of their own, not the request text `failed` of Phase 1.
- **A visitor on `/account`.** When the guard moves a visitor from `/account` to `/sign-in`, the value is dropped
  and no text is shown.
- **A signed-in user on `/sign-in`.** The guard moves on, to the return address when it is a page of the app and
  else to `/account`; the value is dropped and no text is shown.
- **A limited callback** (a note for the plan). A limited callback redirects with the code for "failed" (row 84);
  the browser never shows a bare `429`. Today the one rejection of the rate limiter writes status `429` with a
  problem body for every limited route, which fits a request of the app and not a page the provider sends the
  browser to, so the callback's limit needs an answer of its own.
- **After a sign-in that went well** the callback sends the browser to `/sign-in` with the return address and no
  `google` value, and the guard moves it on when the session answer is there. For that moment the sign-in form is
  on the page. This is a known limit of the route the callback uses (CONTEXT); no splash screen is added.

### The consent page

| Behaviour | Contract | Source |
|-----------|----------|--------|
| On open | The page asks once for the pending Google sign-up, also when the development build mounts a component twice. It shows the checking state until the answer is there. Focus is not moved: the page is reached by a full load | CONTEXT, P2 |
| Pending sign-up | The form state, with the address of the answer | CONTEXT |
| No pending sign-up | The ended state. Row 92 is added after the answer, so it is not part of the first paint | CONTEXT, review |
| The request failed | The failed state with "Try again", which asks again. While it runs the block has `aria-busy="true"` and the button waits. When it succeeds, focus goes to the title | P2 |
| The consent box | Not ticked at first, on every open of the page: no path brings it back ticked (review, fix 3). The check runs on submit only. Not ticked: no request is sent, the error line (row 17) shows under the row, and focus is on the box afterwards. The line is an `alert` only when focus was already on the box (the Phase 2 rule), and then it is a new `alert` element on each failed submit; otherwise focus moves to the box and the line is read as its description | P2, review |
| Submit | The request carries the acceptance, the two version names of the app's constant and the interface language. While it runs: "Sending…" (row 5), `aria-busy` on the form, the button waits | CONTEXT, P2 |
| Success | The app asks for the session again; the guard then moves the user to `/account`, and focus is on the title of that page. No text is shown | CONTEXT, P2 |
| Accepted, but the session request after it fails | The form message shows the shared text of that failure with the trace id line. A press on "Create account" then asks only for the session again; the sign-up is never sent a second time | default |
| The pending sign-up is missing or too old | The ended state takes the place of the form, and focus goes to the title | CONTEXT, P2 |
| Other problems | The documents changed: row 23. Too many attempts: row 6. A field error of the server for the acceptance: row 17 on the box. Any other code: the `failed` text with the trace id line. The four request kinds: their Phase 1 texts with the trace id line | P2 |
| "Back to sign up" | A router link to `/sign-up`, in the same tab. It is on the page in the form state and in the ended state | default |

### The section "Ways to sign in"

| Behaviour | Contract | Source |
|-----------|----------|--------|
| The ways in | A request of its own, sent when the account page shows its loaded state, and again after every change. It is not asked on window focus | CONTEXT, P2 |
| Add a password | Enter in the field and a press on the button both submit. The check runs on submit only: not empty, at least 12 and at most 128 characters, with rows 14 to 16; a failed check sends nothing and moves focus to the field. `autoComplete="new-password"`, no `maxLength`, paste allowed. The form also holds the account's address in an input with `autoComplete="username"` that is hidden from sight and from assistive technology, so a password manager saves the password under the right address. That input is a plain native `input`, not the shared text field, which always shows a label: `readOnly`, `tabIndex={-1}`, `aria-hidden="true"`, hidden by CSS and not by `type="hidden"`; it is no tab stop and is never sent | CONTEXT, P2, default |
| Remove password, Disconnect Google | One press sends the request. There is no confirmation | CONTEXT |
| Connect Google | Starts the trip, see "Leaving for Google". Its result comes back as a `google` value | CONTEXT |
| While a request of the section runs | The message of the row that started it holds "Sending…" (row 5), or row 82 for "Connect Google". The section has `aria-busy="true"`. Every button of the section has `aria-disabled="true"` with the waiting look, and a press sends nothing: the section sends one request at a time. The password field stays editable | P2, default |
| A change went well | The app asks for the ways in again, and the row keeps its look and its waiting button until that answer is there. Then the rows show the new state, the row's message holds the result with the green dot (rows 107 to 109), and focus goes to the heading of the section, because the control that started the change has left. The typed password is gone with the form | P2, default |
| The ways in cannot be read after a change | The section shows its failed state in place of the rows: never rows that are known to be old. Focus goes to the heading of the section. When "Try again" then succeeds: no result text is shown afterwards; the rows show the state. A waiting result of a trip to Google is still written, by its own rule | default |
| A change was refused | The row's message shows the problem as an `alert`, with no trace id line: the last way in cannot be removed (row 110), the account already has a password (row 111). The app asks for the ways in again, so the rows show the present state. Any other code: the `failed` text with the trace id line. Too many attempts: row 6 | CONTEXT, P2 |
| A failed request | The four kinds show their Phase 1 texts in the row's message, with the trace id line when the server sent one. The button works again and is the retry; the password stays in the field | P1, P2 |
| Field errors of the server | Shown on the password field with the texts of the browser's checks; a number in a text is the server's value. An error for a field the form does not have shows the `failed` text with the trace id line | P2, review |
| This browser stays signed in | The server issues the session cookie again after a change (CONTEXT), so the header and the page do not change. A `401` without a known code follows the session rule of Phase 2: the session is asked again, and a signed-out answer sends the user to `/sign-in`, with no message | CONTEXT, P2 |
| A row's message | Leaves when that row starts a new request, and when the page is left. It also leaves, in either row, when an answer about the ways in makes it untrue: a row never says the opposite of a state value (added after the screen review). Untrue are: row 107 and row 111 when no password is set; row 108 when one is set; row 109 and row 113 when Google is connected; row 88 and row 112 when it is not; row 110 when the way in of the row is no longer the only one. This holds for the message of the request that just ended too: when the answer read after a refusal says the opposite of it, the rows alone are shown. A message that left does not come back. Every other message stays: a request of the other row by itself removes nothing, so nothing above a button moves when it is pressed | default, screen review |

### Focus

Every rule of Phase 2 stands. New in this phase:

- A page reached by a redirect from the provider (`/sign-in`, `/sign-up/google`, `/account`) is a first load: the
  app moves no focus there.
- After a change of the ways in went well, and when the section falls to its failed state after a change, focus
  goes to the heading of the section. The heading takes focus from code only; Tab never stops on it. Focus never
  goes to the button that took the place of the pressed one: a second Enter must not undo the change that was
  just made.
- After the ended state takes the place of the consent form, and after "Try again" succeeds on the consent page,
  focus goes to the title.
- After a problem in a message, focus stays where it was. A button that waits or is unavailable keeps focus.
- Tab order follows the reading order. On `/sign-in`: the header items, E-mail address, Password, "Show password",
  "Sign in", "Send the e-mail again" when shown, "Continue with Google", "Forgot your password?", the "Sign up"
  link, the footer links. On `/sign-up`: the fields, the consent box, the two document links, "Create account",
  "Continue with Google", the "Sign in" link. On `/sign-up/google`: the consent box, the two document links,
  "Create account", "Back to sign up". On `/account`: the control of the Password row (the field, "Show password"
  and "Add a password", or "Remove password"), then the button of the Google row.
- Keyboard use is proved by tests in a browser: Tab reaches "Continue with Google" after the submit button and
  Enter starts the trip; a Google sign-up with the keyboard alone (Space ticks the consent, Enter on the button
  submits; without the tick, Enter while focus is on the box sends nothing, keeps focus on the box and shows its
  error line as an `alert`, and a second Enter shows a new `alert`); Enter in
  the password field of the account page adds the password, and focus is on the heading of the section afterwards;
  the unavailable button takes focus by Tab, and Enter on it sends nothing.

Known limit: a row changes its control in place after a change, so a second fast press with the pointer can land
on the control that took the place of the first. Every button of the section waits until the new answer is there,
and every change of a way in can be undone; no delay is added.

### Changes to the Phase 2 contract

Stated openly, so nothing is changed by accident. Everything else of `02-UI-SPEC.md` stands.

| Phase 2 said | From this phase on | Why |
|--------------|--------------------|-----|
| Nine routes | Ten: `/sign-up/google` is new, a page for visitors only | The Google sign-up asks for the acceptance on its own page (CONTEXT) |
| `/sign-in` is the only route with a search value, `returnTo` | `/sign-in` also reads `google`, and `/account` reads `google`. The app removes the value after reading it | The result of the callback (CONTEXT) |
| On `/sign-in` and `/sign-up` the links are 16 px under the submit button, or under the form message | The Google block stands between: the links are 16 px under the Google button, or under its message | The new button |
| `/sign-in`, `/sign-up` and `/account` each hold one form message | `/sign-in` has three (the page notice, the form's, the Google block's), `/sign-up` two, `/account` one per row beside the status blocks. A test finds a message inside its block, or by its text | A message sits under the control that started it |
| `/account`, loaded: the e-mail line and "Nothing else" | The section "Ways to sign in" under it | ACCT-06 |
| Row 54, the "verified" text | A third sentence about the second e-mail | An account whose password was removed by a second sign-up gets a set-password link after verifying (CONTEXT) |
| Rows 71, 75 and 77 of the privacy policy | New texts, and a new version name of the privacy policy in the app's constant and the backend setting together. The name is the plan's choice. The terms and their version name do not change | The product stores a Google identifier, sets two more cookies and exchanges sign-in data with Google (CONTEXT) |
| The trace id line is shown under the four request texts when the server sent a trace id | The same rule, kept everywhere the `failed` text shows: also when a problem code has no text of its own on the page, and when a field error names a field the screen does not have. The shared mapper carries the trace id for these cases, so the screens of Phase 2 gain the line too | Review, fix 2: these are the cases where the line is needed most |
| The password field sets no guard for a shown password | A password shown as text carries `autoCapitalize="none"`, `autoCorrect="off"` and `spellCheck={false}`. The part is shared, so the fields of Phase 2 gain them too | Review, fix 4 |
| The muted dot means "a request runs" or "the page checks something" | Also a notice that is neither good nor bad: a cancelled Google sign-in. The notice uses the existing muted tone of `FormMessage`: the tone `progress` of its `status` element, the one of its two tones (`progress`, `success`) that draws the muted dot. If the plan renames or adds a tone, it is a change to the shared part, not a new part | The cancel is the visitor's own choice, not a problem |
| `Button` sets no rule for the wrapping of its label; the modules of the screens set `white-space: nowrap` on their own classes | Every button label of this phase stays on one line by CSS. The plan may put `white-space: nowrap` into `Button` itself and drop it from the modules; that is a change to the shared part, and the buttons of Phases 1 and 2 follow it | Review, fix 5 |
| While "Try again" runs, the old problem text and its trace id line are gone | The problem text is gone; the trace id line stays under the checking text until the answer. This holds for every block that shows "Try again" under a problem: the consent page, the account page and its section, and `/verify-email` | Screen review: the button moved up by the height of the line when it was pressed, and back when the request failed again |
| A button that waits or is disabled has a `--line-strong` background and `--text` | `--surface-2` and `--muted`, and the `outlined` variant a `--line` border. It is a change to the shared part, so the buttons of Phases 1 and 2 and the waiting look follow it | Screen review: beside a working tonal button the old look was the heavier of the two, and the two labels had almost the same color |
| Focus goes to the title when the control that had it leaves | On `/account` it goes to the heading of the section after a change of the ways in | The heading is the nearest name of what changed |
| "No screen says whether an address has an account" | Rows 86 and 87 say that an account exists, to a person for whom Google states that the address is verified, or who is signed in and has just signed in to that Google account. Every other text keeps the rule | The linking rule (CONTEXT) |

---

## Copywriting Contract

Every text below lives in the translation files, in English and in Spanish; none is a literal in a component.
Spanish is one neutral variant under `es`, with the informal "tú". The texts are drafts of this phase
(`.planning/QUESTIONS.md`, entries 71 and 72). The key names and the namespaces are the plan's choice. Two rows
that read the same may share one key. Row numbers continue those of the Phase 2 contract, which ended at 79.

| Element | Copy |
|---------|------|
| Primary CTA | "Continue with Google" / "Continuar con Google" is the action of the phase, on `/sign-in` and `/sign-up`. The filled buttons: "Create account" / "Crear cuenta" on the consent page, "Add a password" / "Añadir una contraseña" on the account page |
| Empty state heading | Not applicable: this phase shows no list. The nearest cases are a row with nothing in it, "Not set" / "No configurada" and "Not connected" / "No conectado", each with the action that fills it |
| Empty state body | The consent page with no pending sign-up: "There is no Google sign-up to finish here: it was already finished, or it waited too long. Start again from the sign-up page." / "Aquí no hay ningún registro con Google por terminar: ya se terminó o esperó demasiado tiempo. Empieza de nuevo desde la página de registro.", with the link "Back to sign up" / "Volver al registro" |
| Error state | Each a problem and a way out: six results of a trip to Google (rows 83 to 87 and 113), three problem texts of the account page (rows 110 to 112), the ended text of the consent page (row 92), the texts of Phase 2 that come back (rows 6, 14 to 18, 23) and the four request texts of Phase 1 |
| Destructive confirmation | None. "Remove password" and "Disconnect Google" ask no confirmation: a way in can be added again (CONTEXT). The last way in cannot be removed: its button is unavailable and a sentence says why (rows 104, 105), and the server refuses it anyway (row 110) |

### New texts

| # | Element | English | Spanish |
|---|---------|---------|---------|
| 80 | The word between the password form and the Google button | or | o |
| 81 | Button on `/sign-in` and `/sign-up` | Continue with Google | Continuar con Google |
| 82 | Message while the app asks for the provider's address | Opening Google… | Abriendo Google… |
| 83 | Result: cancelled at the provider | The Google sign-in was cancelled. Nothing was changed. | Se canceló el inicio de sesión con Google. No se cambió nada. |
| 84 | Result: the sign-in failed | The sign-in with Google did not work. Try again. | El inicio de sesión con Google no funcionó. Vuelve a intentarlo. |
| 85 | Result: Google does not say the address is verified | Google does not confirm the e-mail address of this Google account, so it cannot be used here. Verify the address at Google, or use an e-mail address and a password. | Google no confirma el correo electrónico de esta cuenta de Google, así que no se puede usar aquí. Verifica el correo en Google o usa un correo electrónico y una contraseña. |
| 86 | Result: an account with that address exists and is not linked to this Google account | An account with the e-mail address of this Google account already exists, and this Google account is not connected to it. Sign in with your password, or reset it, and then connect Google on the account page. | Ya existe una cuenta con el correo electrónico de esta cuenta de Google, y esta cuenta de Google no está conectada a ella. Inicia sesión con tu contraseña, o restablécela, y después conecta Google en la página de tu cuenta. |
| 87 | Result: the Google account is linked to another account | This Google account is already connected to another Resume Constructor account. Disconnect it there first, or choose another Google account. | Esta cuenta de Google ya está conectada a otra cuenta de Resume Constructor. Desconéctala allí primero o elige otra cuenta de Google. |
| 88 | Result: Google is connected | Google is connected. You can now sign in with Google. Your other devices are signed out. | Google está conectado. Ya puedes iniciar sesión con Google. Se cerró la sesión en tus otros dispositivos. |
| 89 | Consent page: title | Sign up with Google | Crear cuenta con Google |
| 90 | Consent page: sentence | Google confirmed your e-mail address. Read and accept the two documents to create your account. | Google confirmó tu correo electrónico. Lee y acepta los dos documentos para crear tu cuenta. |
| 91 | Consent page: checking | Checking your Google sign-up… | Comprobando tu registro con Google… |
| 92 | Consent page: no pending sign-up | There is no Google sign-up to finish here: it was already finished, or it waited too long. Start again from the sign-up page. | Aquí no hay ningún registro con Google por terminar: ya se terminó o esperó demasiado tiempo. Empieza de nuevo desde la página de registro. |
| 93 | Consent page: link | Back to sign up | Volver al registro |
| 94 | Account: section heading | Ways to sign in | Formas de iniciar sesión |
| 95 | Account: name of the Google row | Google | Google |
| 96 | Account: state of the Password row | Set | Configurada |
| 97 | Account: state of the Password row | Not set | No configurada |
| 98 | Account: state of the Google row | Connected | Conectado |
| 99 | Account: state of the Google row | Not connected | No conectado |
| 100 | Account: tonal button | Remove password | Quitar la contraseña |
| 101 | Account: submit button of the add-password form | Add a password | Añadir una contraseña |
| 102 | Account: tonal button | Connect Google | Conectar Google |
| 103 | Account: tonal button | Disconnect Google | Desconectar Google |
| 104 | Account: sentence under the unavailable "Remove password" | The password is your only way to sign in. Connect Google first, and then you can remove it. | La contraseña es tu única forma de iniciar sesión. Conecta Google primero y después podrás quitarla. |
| 105 | Account: sentence under the unavailable "Disconnect Google" | Google is your only way to sign in. Add a password first, and then you can disconnect it. | Google es tu única forma de iniciar sesión. Añade una contraseña primero y después podrás desconectarlo. |
| 106 | Account: the section while the ways in are not known | Checking your ways to sign in… | Comprobando tus formas de iniciar sesión… |
| 107 | Account result: a password was added | Your password is saved. You can now sign in with it. Your other devices are signed out. | Tu contraseña está guardada. Ya puedes iniciar sesión con ella. Se cerró la sesión en tus otros dispositivos. |
| 108 | Account result: the password was removed | Your password is removed. From now on, sign in with Google. Your other devices are signed out. | Tu contraseña se quitó. A partir de ahora, inicia sesión con Google. Se cerró la sesión en tus otros dispositivos. |
| 109 | Account result: Google was disconnected | Google is disconnected. From now on, sign in with your password. Your other devices are signed out. | Google está desconectado. A partir de ahora, inicia sesión con tu contraseña. Se cerró la sesión en tus otros dispositivos. |
| 110 | Account problem: the last way in cannot be removed | This is your only way to sign in, so it cannot be removed. Add another way first. | Esta es tu única forma de iniciar sesión, así que no se puede quitar. Añade otra forma primero. |
| 111 | Account problem: the account already has a password | This account already has a password, so no new one was saved. To change it, sign out and ask for a new one on the sign-in page. | Esta cuenta ya tiene una contraseña, así que no se guardó ninguna nueva. Para cambiarla, cierra sesión y pide una nueva en la página de inicio de sesión. |
| 112 | Account problem: a Google account is already connected to this account | A Google account is already connected to this account. Disconnect it first to connect another one. | Ya hay una cuenta de Google conectada a esta cuenta. Desconéctala primero para conectar otra. |
| 113 | Account result: connecting Google failed (added after the screen review) | Google could not be connected. Try again. | No se pudo conectar Google. Vuelve a intentarlo. |

### Changed texts

The row numbers are those of the Phase 2 contract. Each new text takes the place of the old one in both languages.

| # | Element | English | Spanish |
|---|---------|---------|---------|
| 54 | Verify: verified | Your e-mail address is verified. You can sign in now. If a second e-mail from us has arrived, open its link first to set your password. | Tu correo electrónico está verificado. Ya puedes iniciar sesión. Si te llegó un segundo correo nuestro, abre primero su enlace para crear tu contraseña. |
| 71 | Privacy, section 1: text | Your e-mail address, a protected form of your password when you have one (never the password itself), the identifier of your connected Google account when you have one (no name and no picture from Google), the interface language you chose, which version of each document you accepted and when, and a count of recent failed sign-ins. | Tu correo electrónico, una forma protegida de tu contraseña si tienes una (nunca la contraseña misma), el identificador de tu cuenta de Google conectada si tienes una (ningún nombre ni foto de Google), el idioma de la interfaz que elegiste, qué versión de cada documento aceptaste y cuándo, y un recuento de los inicios de sesión fallidos recientes. |
| 75 | Privacy, section 3: text | The app sets one cookie that keeps you signed in. During a sign-in with Google it sets two more cookies, which last a few minutes and hold the state of that sign-in. Your language choice is kept in the storage of your browser. There is no advertising cookie and no tracking cookie. | La aplicación usa una cookie que mantiene tu sesión iniciada. Durante un inicio de sesión con Google usa dos cookies más, que duran unos minutos y guardan el estado de ese inicio de sesión. Tu elección de idioma se guarda en el almacenamiento de tu navegador. No hay cookies de publicidad ni de seguimiento. |
| 77 | Privacy, section 4: text | When you sign in with Google, your browser goes to Google, and Google tells us the identifier of your Google account, its e-mail address and whether Google has verified that address. This draft names no other outside service. The final text will name each service that handles your data, such as the one that delivers e-mail. | Cuando inicias sesión con Google, tu navegador va a Google, y Google nos dice el identificador de tu cuenta de Google, su correo electrónico y si Google ha verificado ese correo. Este borrador no nombra ningún otro servicio externo. El texto definitivo nombrará cada servicio que trate tus datos, como el que entrega el correo. |

### Texts that come back unchanged

Not listed again: from Phase 1 the four request texts (`failed`, `offline`, `timed-out`, `invalid-response`), "Try
again" and the trace id line; from Phase 2 "Sending…" (row 5), "Too many attempts…" (row 6), the label "E-mail
address" (row 8, the term of the address on the consent page), "Password" (row 9, the name of the Password row),
"New password" (row 10), the password hint (row 11), the password errors (rows 14 to 16), the general field error
(row 18), the consent error (row 17), "Show password" (row 19), the consent label (row 21), "Create account"
(row 22) and "the documents changed" (row 23).

Rules for the texts:

- **Counts.** 34 new rows (80 to 113) and 4 changed rows (54, 71, 75, 77): 38 texts, each in two languages.
- **Placeholders.** No new text holds a placeholder or a link mark. Rows 11, 15 and 16 keep `{{min}}` and
  `{{max}}`, and row 21 keeps its two link marks.
- **Which answer shows which text.** The meanings are fixed, the names of the codes are the plan's choice. The
  six results of the callback: rows 83 to 88 and, for a failed connect, row 113, by the table in "The result of a trip to Google". The new problem
  codes: the last way in cannot be removed (row 110), a password is already set (row 111), a Google account is
  already connected (row 112), the pending Google sign-up is missing or too old (the ended state with row 92).
  Every other problem code, and a refused request with no code, is the Phase 1 text `failed`, with the trace id
  line when the server sent one.
- **Trace id line.** It is shown under the four request texts only, and always when the server sent a trace id
  (review, fix 2). One case is added after the screen review: while "Try again" runs, the line stays under the
  checking text, so the button does not move by the height of the line. Known limit: where the problem text takes
  more lines than the checking text, as the offline text does in a narrow window, the button still moves by the
  difference. It is never shown under a known problem text or under a result of the callback.
- **Who has an account.** Rows 86 and 87 are the two texts that say an account exists, and only to a person
  Google vouches for. Row 35 of Phase 2 stays one text for a wrong address, a wrong password and an account that
  has only a Google link.
- **"Your other devices are signed out"** (rows 88, 107 to 109) is true for every change of the ways in: the
  server renews the security stamp, and this browser gets its cookie again (CONTEXT).
- **"Google"** is a name and is not translated; row 95 is still a text of the translation files in both
  languages. No text says which Google account is connected: the product does not store its address (CONTEXT).
- **Rows 71, 75 and 77 are stand-ins**, like the rest of the draft documents: they say only what the product does
  in this phase and claim no legal review.
- Spanish says "registro" for the sign-up as a thing (rows 91 to 93): "Volver a crear cuenta" would read as
  "create an account again". "Correo electrónico" is an address and "correo" one e-mail, as in Phase 2.
- The ellipsis is the single character "…". Sentences end with a full stop; titles, labels, state values,
  buttons and links that stand alone do not.
- Spanish runs longer than English. Every text wraps, and a button grows with its label, on one line.

Roles and names a test can rely on: on `/sign-in` and `/sign-up` a button named by row 81; on `/sign-up/google` one
heading of level 1 named by row 89, a checkbox named by the text of row 21, a button named by row 22 and a link
named by row 93; on `/account` a heading of level 2 named by row 94, a `group` named by row 9 and a `group` named
by row 95, inside them buttons named by rows 100 to 103, a text box named by row 10 and a checkbox named by
row 19. A page of this phase holds more than one `status` element, and may hold more than one `alert`: a test
finds a message inside its block (a `group`, the form) or by its text, never as the one `status` of the page.
The Phase 2 tests that took the one `status` of `/sign-in`, `/sign-up` and `/account` are re-scoped in this phase:
a text is found by its text, an empty message by the absence of its text. No new role or label is added to a
message or around it for a test's sake; the `group` of a row is there for its name.

---

## Defaults chosen without the owner

The owner answered no question in this run. Each open point was settled with the safest value; any of them can be
changed without touching the HTTP contract.

| # | Open point | Default taken | Where |
|---|------------|---------------|-------|
| 1 | The look of the Google button | A plain tonal button with text and no logo. It does not follow Google's guidelines for a custom button yet (they ask for the color "G" logo); the owner decides before the real client is public (`QUESTIONS.md`, entry 71) | The Google block |
| 2 | The place of the Google button | Under the password form, after the word "or"; the password form keeps the one filled button | The Google block |
| 3 | The look of "or" | A plain word in label style, left-aligned, with no line beside it | The Google block |
| 4 | Where a message goes | 16 px under the control that started its request; one message per row on the account page | Layout |
| 5 | Where the result of a trip to Google goes | On `/sign-in` a page notice under the title; on `/account` the message of the Google row | The result of a trip to Google |
| 6 | Is a cancelled sign-in a problem? | No: a neutral notice with the muted dot, not an alert | The result of a trip to Google |
| 7 | An unknown `google` value | Removed from the address, nothing shown | The result of a trip to Google |
| 8 | A "connected" value on an account that is not connected | Nothing shown: the text is written only when the answer about the ways in agrees | The result of a trip to Google |
| 9 | The remove buttons | Tonal, not red, no confirmation (CONTEXT settles the confirmation) | Color |
| 10 | The last way in | The button stays, unavailable through `aria-disabled`, with a sentence under it | The section |
| 11 | Focus after a change of the ways in | The heading of the section, never the button that took the place | Focus |
| 12 | The result texts | They say what changed, what to do from now on, and that other devices are signed out | Rows 88, 107 to 109 |
| 13 | The consent page | One title in every state; the address shown and not editable; the box never ticked at first; nothing said about a password | The consent page |
| 14 | A sign-up that was accepted while the session request failed | The next press asks only for the session again | The consent page |
| 15 | The add-password form | The label "New password"; a hidden input with the account's address for password managers | The section |
| 16 | The progress text of the start request | A text of its own, "Opening Google…", not "Sending…" | Row 82 |
| 17 | Back from the provider's page | The Google block is at rest again | Leaving for Google |
| 18 | The wording of every new and changed text, in both languages | The drafts of this contract (`QUESTIONS.md`, entries 71 and 72) | Copywriting |

For the owner's eye, as limits that this contract accepts and does not hide: the sign-in form shows for a moment
after a Google sign-in that went well; the sign-in form moves down once when the page notice is written after
the first paint; a failure of the callback has no trace id on the page; on a window about
320 px wide and under 600 px high the message of the Google row can be below the first screen after a trip to
Google; a second fast press can land on the control that took the place of the first.

---

## UI Considerations

Applicable state considerations resolved: not run yet. The state probe runs after this contract is approved and
replaces the rows below with its results. Until then this table lists each element with the states this contract
fixes; the copy of each state is in the Copywriting Contract and is not repeated here.

| Element | Kind | States this contract fixes |
|---------|------|----------------------------|
| E1 Google block on the sign-in page and the sign-up page: the word "or", the button "Continue with Google" and its message | interactive-control | loading: "Opening Google…", `aria-busy` on the block, the button waits, and the submit button waits too. error: "too many attempts" and the four request kinds with the trace id line under the button; the button is the retry. long-text: the label stays on one line and the message wraps inside 400 px. Also fixed: at rest again when the page is shown from the history |
| E2 Page notice on the sign-in page: a status line under the title that reports the result of a trip to Google | static-content | empty: no text and no room taken when the address has no `google` value, an unknown one or one of another page. populated: one of four texts, a cancel with the muted dot and three problems as an alert, written after the first paint. long-text and overflow: the text wraps inside 560 px and nothing is cut |
| E3 Consent form on the Google sign-up page: the address from Google, the consent checkbox, the submit button "Create account", a link back | form | empty: the box not ticked, no message. partial: a submit without the tick sends nothing and marks the box with its error line, which is an alert when focus was already on the box. loading: "Sending…", `aria-busy`, the button waits. error: "documents changed", "too many attempts", the four request kinds with the trace id line, and a session request that fails after the sign-up was accepted. long-text: the label and the messages wrap inside 400 px; a long address breaks anywhere inside 560 px |
| E4 Status block of the Google sign-up page: a status line that reports the request for the pending sign-up, with "Try again" | interactive-control | loading: "Checking your Google sign-up…" with the muted dot. error: the ended text as an alert with the link back, or one of the four request kinds with the trace id line and "Try again". long-text: the block is at most 560 px wide and wraps |
| E5 Section "Ways to sign in" on the account page: a heading and two rows, Password and Google, each with a name, a state value and a control | interactive-control, static-content | loading: "Checking your ways to sign in…" under the heading and no row; after a change the rows stay and their buttons wait. error: the failed block with the trace id line and "Try again" in place of the rows, also when the ways in cannot be read after a change. long-text and overflow: every sentence wraps inside 560 px, each button is on its own line, no sideways scroll at 320 px in either language |
| E6 Add-password form in the Password row: one password field with "Show password" and the submit button "Add a password" | form | empty: one empty field, shown only while the account has no password. partial: a failed length check marks the field and sends nothing. loading: "Sending…" in the row's message, `aria-busy` on the section, every button of the section waits, the field stays editable. error: field errors of the server on the field, "the account already has a password", "too many attempts", the four request kinds with the trace id line. long-text: the hint and the error line wrap inside 400 px |
| E7 Buttons "Remove password" and "Disconnect Google": one press removes a way in, with no confirmation | interactive-control | loading: "Sending…" in the row's message and every button of the section waits. error: "the last way in cannot be removed" as an alert with the rows asked again, the four request kinds with the trace id line. long-text: the label stays on one line. Also fixed: unavailable with `aria-disabled` and a sentence under it when it is the last way in |
| E8 Button "Connect Google" and the message of the Google row: starts a trip to Google and shows its result | interactive-control | loading: "Opening Google…" and every button of the section waits. error: "a Google account is already connected", "too many attempts", the four request kinds with the trace id line, and after the trip "failed" and "already connected to another account" as alerts. Also fixed: "connected" with the green dot only when the answer agrees, "cancelled" with the muted dot, nothing for an unknown value. long-text: the message wraps inside 560 px |
| E9 Privacy page: three changed paragraphs and a new version name | static-content | overflow and long-text: every text wraps inside 560 px, nothing is cut, the page scrolls |
| E10 Verified text on the e-mail verification page: one changed sentence in the status block | static-content | long-text: the text is at most 560 px wide and wraps |

---

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|----------|-------------|-------------|
| none | none | not applicable — no component registry is initialized or used, and no third-party block enters this phase |

The design system is manual: CSS Modules, the tokens of `global.css` and the app's own `shared/ui`. This phase adds
no dependency to the web app (CONTEXT), loads no script of Google and uses no asset of Google.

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
