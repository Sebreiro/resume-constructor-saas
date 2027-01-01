# Phase 3 — UI Review

**Audited:** 2027-01-01, commit `ddb73cc`
**Baseline:** `03-UI-SPEC.md` (approved design contract), on top of `02-UI-SPEC.md`
**Screenshots:** captured in Chromium: 49 states, each in English and Spanish at 320, 768 and 1280 px; a subset in
WebKit. Firefox did not start on this machine
**Interaction captures:** captured (focus, hover, running requests, failures and refusals, driven by a script)

Method: a throwaway Playwright script started the real backend with the stand-in provider and the app, as the
browser tests do. Real trips gave the results of Google; failed, refused and never-ending requests were made by
answering the request in the browser. Every state was also measured: gaps, sizes, colors and the width of the page.
About 70 of the pictures were looked at; the rest were only measured. Code paths below are relative to
`src/frontend/user-app/src`. The findings of `03-REVIEW-frontend.md` are not repeated.

Severity: **blocker** stops a user from finishing a task; **major** is a plain defect or a visible difference from
the contract; **minor** is small, hard to reach or set by the contract itself.

---

## Pillar Scores

| Pillar | Score | Key Finding |
|--------|-------|-------------|
| 1. Copywriting | 4/4 | All 37 new and changed texts match the contract in both languages; one text fits the connect trip loosely |
| 2. Visuals | 4/4 | Every layout of the contract is built as drawn; two matters of taste |
| 3. Color | 3/4 | An unavailable tonal button differs from a working one by 1.17:1 and looks the heavier of the two |
| 4. Typography | 4/4 | Exactly 13 / 15 / 32 px and 400 / 700; nothing cut and no sideways scroll in any state |
| 5. Spacing | 4/4 | Every measured gap is a declared step |
| 6. Experience Design | 3/4 | A row can keep a result that the rows contradict: "Not set" above "Your password is saved" |

**Overall: 22/24**

No blocker. One major finding, three minor findings, three matters of taste.

---

## Top 3 Priority Fixes

1. **Remove a row's message when it is no longer true** (major, `features/account/use-ways-in.ts:180-189`, `:320`)
   — the account page can state two opposite things at once — when the new answer about the ways in makes a row's
   message untrue, clear that message, also in the other row; add the exception to the contract.
2. **Make an unavailable button look unavailable** (minor, `shared/ui/button.module.css:54-62`) — "Remove
   password" that cannot be used looks as ready as "Connect Google" under it — use `background: var(--surface-2)`
   and `color: var(--muted)` for the unavailable look.
3. **Keep "Try again" in place while it runs** (minor, `features/account/use-asked-request.ts`, `useAskedMessage`)
   — the pressed button jumps up by 24 to 44 px — keep the trace id line on the page while the next request runs.

---

## Detailed Findings

### Pillar 1: Copywriting (4/4)

A script compared rows 80 to 112 and 54, 71, 75 and 77 with the translation files: 37 rows, 0 differences in either
language. Texts on the page follow a change of language in every state, also a problem or a result already shown.

- Minor — `shared/i18n/locales/en/account.json:87` (and the same key in `es`), row 84. After "Connect Google" fails,
  the Google row says "The sign-in with Google did not work", though the user was already signed in and asked to
  connect. The contract sets one text for both pages. Smallest fix: a text of its own for `/account`, such as
  "Connecting Google did not work. Try again." / "No se pudo conectar Google. Vuelve a intentarlo.", and a contract
  row for it.

### Pillar 2: Visuals (4/4)

One `h1` per page; at most one filled button per view, and none when the account has both ways in; the Google button
is tonal and second. The page notice, the messages and the section stay inside 560 px, and the forms and the Google
block inside 400 px. This closes the Phase 2 finding about an uncapped message for the new screens.

No defect against the contract. Taste:

- `features/account/ways-in-section.module.css:36-41`. Row names, field labels and the address label share one
  style, so "Password / Not set / New password" reads as three equal lines and the two rows do not stand out as
  groups. Row names at 15 px / 700 would fix it, but then equal the section heading; leave it for the owner's design.
- `features/account/ways-in-section.module.css:6-11`. The focus ring on the section heading is 560 px wide around a
  short text. `width: fit-content` on `.heading` makes it fit the words. The page title does the same since Phase 2.

### Pillar 3: Color (3/4)

Only tokens are used and blue stays on its five reserved uses. The muted, green and red dots match the contract. The
app has a light theme only (`app/global.css`), so there is no dark look to check.

- Minor — `shared/ui/button.module.css:54-62`. This phase is the first to show an unavailable button at rest beside
  a working one. Background `#c8cdd5` against `#d3ddec` is 1.17:1, and the label colors are almost the same
  (1.01:1). The unavailable button is the darker one. The sentence under it helps, but a user who sees poorly has
  only that. The contract asks for this look, so the contract changes too. Proposed: `--surface-2` with `--muted`
  text, which has a text contrast of 5.67:1. The buttons of Phases 1 and 2 follow, as does the waiting look.
- Carried over and accepted: the input border at 1.60:1.

### Pillar 4: Typography (4/4)

Measured text sizes are 13, 15 and 32 px, weights 400 and 700. The longest labels ("Añadir una contraseña", "Volver a
enviar el correo") stay on one line at 320 px. An address of more than 100 characters wraps inside its column. In every
measured picture the page was exactly as wide as the window. No defect. The machine has no "Noto Sans", so these are
the line breaks of the fallback font.

### Pillar 5: Spacing (4/4)

| Where | Measured |
|-------|----------|
| Title to page notice; notice to first field | 16 px, 24 px |
| Above and under "or"; Google button to its message; message to links | 16 px each |
| Consent page: title to sentence; sentence to address; address to box; box to button | 8, 24, 24, 24 px |
| Consent page: button to link or message | 16 px |
| Account line to heading; heading to first row; row to row | 32, 16, 24 px |
| Name to state; state to button; button to reason; control to message | 4, 8, 8, 16 px |
| "Not set" to the form; field to "Add a password" | 16 px, 24 px |

No defect.

### Pillar 6: Experience Design (3/4)

Seen working: the running, failed and refused state of each request; both buttons of a page waiting together;
"Opening Google…" ending by itself after about 15 seconds; the ended consent page with focus on the title; focus on
the section heading after a change; the unavailable button taking focus with its ring.

- **Major** — `features/account/use-ways-in.ts:180-189` and `:320`. A row's message leaves only when that row
  starts a request, so it can outlive the state it describes. Seen with the real backend in two tabs of one browser:
  1. Tab A, an account with Google only: add a password. The row says "Your password is saved."
  2. Tab B: remove the password.
  3. Tab A: press "Disconnect Google". It is refused and the rows are read again. The Password row now says "Not
     set" and still "Your password is saved. You can now sign in with it."
  4. Tab A: add a password again. The Google row has a working "Disconnect Google" and still, in red, "This is your
     only way to sign in, so it cannot be removed."

  The contract asks for this ("a request of the other row does not remove it"), so it is a gap of the contract. It
  needs two tabs or devices, but it is about whether the user can sign in. Fix: priority fix 1. Focus goes to the
  section heading after a change, so the small move of the page does no harm.
- Minor — `features/account/use-asked-request.ts` (`useAskedMessage`), with `ways-in-section.tsx:48-58` and
  `google-sign-up-screen.tsx:155-166`. While "Try again" runs, the trace id line leaves and the button moves up:
  24 px in English at 1280 px, 44 px in Spanish at 320 px. It moves back when the request fails again. Fix: keep
  the trace id line while asking, or put the button above the message.
- Taste — `features/account/sign-in-screen.tsx:214-251`. The page notice stays until the page is left, so
  `/sign-in` can show three red messages at once. The contract chose this so that the form does not move.
- Limits the contract accepts, confirmed: the notice moves the sign-in form down by 86 px (row 86, English, 1280 px)
  and 179 px (Spanish, 320 px); in a window of 320 by 568 px the text "Google is connected" starts below the first
  screen.
- Observation, cause not proved — in two of the script's tests the page was reloaded while a change of a way in was held back.
  The user was then signed out and saw the plain sign-in form. The likely cause: the change reached the server, which
  renewed the session, and the new cookie was lost with the page. A lost connection at that moment may do the same.
  The contract's rule "with no message" covers it; the owner may want a sentence there.

Registry audit: skipped, the app has no `components.json`.

---

## Only a person can judge

1. Screen reader: whether the page notice, the row results and the reason of an unavailable button are announced.
2. Firefox: none of these screens was seen in it.
3. The pages with "Noto Sans" installed, and on a real phone with its keyboard open.
4. The Spanish texts, read by a reader of Spanish.
5. The Google button without the "G" logo (`.planning/QUESTIONS.md`, entry 71).

---

## Files Audited

Under `src/frontend/user-app/src/`:

- `features/account/`: `google-block`, `google-notice`, `google-row`, `google-sign-up-screen`, `password-row`,
  `ways-in-section`, `account-screen`, `sign-in-screen`, `sign-in-resend`, `sign-up-screen`, `sign-up-form` (`.tsx`),
  `use-ways-in.ts`, `use-google-trip.ts`, `use-asked-request.ts`, `use-notice-message.ts`, `form-texts.ts`, and the
  CSS modules
- `shared/ui/`: `form-message`, `button`, `checkbox-field`, `password-field`, `text-field`, `field-error-line`,
  `page-title`
- `app/`: `global.css`, `root-layout.module.css`, `page-header.module.css`, `account-language.ts`
- `shared/i18n/`: `language-switcher.tsx`, the English and Spanish translation files
- `api/request-display-state.ts`

Context read: `03-UI-SPEC.md`, `02-UI-REVIEW.md`, and the headings and summaries of `03-REVIEW-frontend.md` and the
notes of the run.
