---
phase: 04-library-core
part: frontend-shared
reviewed: 2027-01-01
head: 4fd951e
status: issues_found
counts: { critical: 0, warning: 3, info: 10 }
---

# Code review: the web app but the library feature

Scope: `src/frontend/user-app` without `src/features/library` and without `src/api`, except `user-data.ts` and
`mock-worker.ts`. Files of the library feature were read only where a shared part meets them. All paths below are
relative to `src/frontend/user-app/` unless they say otherwise. Nothing was run: every finding comes from reading the
code and the sources of the installed packages.

## Critical

None.

## Warning

### WR-01: On Safari the Enter that confirms a composed character saves the bullet

**File:** `src/shared/formatted-text/bare-editor.tsx:65-71`; the same test in
`src/shared/formatted-text/link-part.tsx:233-238` and, for Escape,
`src/shared/formatted-text/formatted-text-editor.tsx:175-180`.

**What goes wrong.** The three handlers know a composition only by `event.isComposing`. Safari sends `compositionend`
*before* the `keydown` of the key that confirmed it. That `keydown` has `isComposing: false` and `keyCode: 229`. The
editor package does not shield it: in `prosemirror-view` 1.44.0 (`src/input.ts`) `editHandlers.keydown` calls
`dispatchKey`, which stops only while `view.composing` is true, and that is already false. The Safari guard of the
package, `inOrNearComposition`, is asked in its `keypress` handler only.

So a person who writes Japanese, Chinese or Korean on Safari confirms a word with Enter, and the form saves and closes
with a half-written bullet. In the field of the link address the same Enter sets the link too early or shows an error
line. The UI contract says that this Enter does not save. Both tests (`formatted-text-field.test.tsx:256`,
`features/library/bullet-form.test.tsx:100`) send an event with `isComposing: true`, so they prove Chromium and
Firefox only.

**Steps for a test.**
1. Render the field with one plain run, `onEnter` a spy; click into the area.
2. Dispatch `compositionstart` and then `compositionend` on the area.
3. Directly after it dispatch `keydown` with `key: "Enter"`, `keyCode: 229`, `isComposing: false`, `bubbles` and
   `cancelable`.
4. Expect that `onEnter` was not called. Today it is called once.
5. The same with the field "Link address": expect that the link part stays open. With Escape: expect the same.

The order of the events in Safari is known behaviour of that browser and was not seen in a run here. The browser tests
on WebKit do not show it, because they have no input method.

**Fix.** One helper in the module for all three places:
`const isComposingKey = ({ isComposing, keyCode }: KeyboardEvent) => isComposing || keyCode === 229;`
`keyCode` is marked as deprecated in the DOM types, so look whether the lint rule reports it. If it does, remember the
time of the last `compositionend` in place of it, as the package does.

### WR-02: A page draws the data of one account under the name of another when its tab kept an old session answer

**File:** `src/api/session-query.ts:29` (`staleTime: Infinity`),
`src/features/library/library-screen.tsx:170-185`, `src/features/account/account-screen.tsx:140`.

**What goes wrong.** The rule in `src/app/user-data-rule.ts` works from the moment a session answer names another
account. Nothing asks for that answer when a page opens: the session is asked once for each load of the app. The
library page finds another account only when it *already has* a `libraryId` to compare with. The first answer is always
taken. So there is a state, with no end of its own, in which the app believes A is signed in and shows the data of B.

**Steps for a test, library.**
1. Tab 1: sign in as A and stay on `/account`. The library was not opened in this tab.
2. Tab 2, same browser: sign out, sign in as B.
3. Tab 1: press "Library" in the header.
4. `GET /api/library` goes out with the cookie of B and answers the library of B. `libraryId` is still undefined, so
   line 183 accepts it and the page shows it. No session is asked.
5. Press "Account" in tab 1: the page still shows the address of A.
6. Add a contact in tab 1. It carries the `libraryId` of B and is stored in the library of B.

**Steps for a test, account page.**
1. Tab 1: sign in as A and go to `/`.
2. Tab 2: sign out, sign in as B.
3. Tab 1: press "Account". The page shows the address of A and under it the ways to sign in of B. "Remove password"
   and "Disconnect Google" there change the account of B, while the page names A.

The server gives nothing away: the cookie is the one of B, so whoever uses the browser may see B. It is therefore no
critical finding. The harm is that a person changes an account the page does not name. The account page has had this
since the phase before; the library page is new. Context says that the app drops the data of the last user when another
account signs in, "whatever way the session ended".

**Fix.** Ask the session again when a page behind the guard opens: in `RequireSession`, or in the two screens, use
`refetchOnMount: "always"` for the session query, and hold the request for user data until that answer is there. Cost:
one more short request for each opened page. Then the key of `usePageOfAccount` and the cache rule do the rest. A
stronger form is an account id in the session answer, equal to `libraryId`, which the library page compares also for its
first answer. That changes the contract, and it would also end the use of the e-mail address as the name of an account.

### WR-03: A pasted table loses the blank between its cells

**File:** `src/shared/formatted-text/join-blocks.ts:12-24`, `src/shared/formatted-text/editor-schema.ts` (`Paragraph`).

**What goes wrong.** `joinBlocks` puts a blank before each text block but the first. What a block is, the parser of
`prosemirror-model` decides, and its list `blockTags` (`src/from_dom.ts:317`) has `table`, `li` and `dd`, but not `tr`,
`td`, `th` or `dt`. The cells of a table with no white space between its tags become one paragraph, so their words are
written together. A work history is often copied out of a table, and the user has to find the lost blanks by eye.

**Steps for a test.**
1. In `join-blocks.test.tsx` paste as `text/html`:
   `<table><tbody><tr><td>Acme</td><td>2019</td></tr><tr><td>Team lead</td></tr></tbody></table>`.
2. Expect the text `Acme 2019 Team lead`. By the source of the parser it is `Acme2019Team lead`.

HTML with line breaks between the cells keeps its blanks, because the parser turns white space inside a paragraph into
one. The file has no case with a table. The result was derived from the source and not run.

**Fix.** Make the cells paragraphs for the parser:
`Paragraph.extend({ parseHTML: () => ["p", "td", "th", "dt"].map((tag) => ({ tag })) })`. `joinBlocks` then does its
work, and an empty cell adds nothing. Add the case above and one of `<dl><dt>…</dt><dd>…</dd></dl>`.

## Info

### IN-01: One status block could serve four places

**Files:** `src/features/account/account-screen.tsx:54-64`, `src/features/account/ways-in-section.tsx:49-60`,
`src/features/library/library-load.tsx:33-49`, and a fourth one the task did not name:
`src/features/account/google-sign-up-screen.tsx:154-166`.

All four render a `div`, the `FormMessage`, and "Try again" under a failure. Their two CSS rules are the same too, but
for the width and the top margin, which the ways in leave out. The duplicate check sees neither CSS nor blocks this
short.

**The one form.** `src/shared/forms/request-status.tsx`:

```tsx
interface RequestStatusProps {
  readonly message: FormMessageProps;
  readonly isAsking: boolean;
  readonly onTryAgain: (() => void) | undefined; // nothing: no button
  readonly className?: string | undefined;       // the place on the page
}
```

It takes the *finished* message, so every difference stays with its page: the text of the saved change of the library,
the ended sign-up of the consent page, and the translation files.

**What it costs.** One file, its CSS module and a small test. `shared/forms` gets its first CSS module. The ways in
pass no width; they get `aria-busy` on the block as well as on their section, which changes nothing a user can notice,
but one more attribute is in the page. Four local components and eight CSS rules leave. It is worth doing, and it can
wait for the next page that loads something.

### IN-02: The formatted text field writes the alert rule of an error line a second time

**File:** `src/shared/formatted-text/formatted-text-field.tsx:85-94`.
The comment of `FieldErrorLine` (`src/shared/ui/field-error-line.tsx`) says that the alert rule "is written once", and
the module exports the part. This field has its own copy of the key, the role and the look (F-34).
**Fix:** `<FieldErrorLine id={errorId} text={error} alertKey={errorAlertKey} />`, and remove the `.error` rule.

### IN-03: The bullet area does not say that it is required, and its label takes no press

**File:** `src/shared/formatted-text/bare-editor.tsx:72-80`, `formatted-text-field.tsx:75-77`.
The UI contract (line 278) says that every field without "(optional)" carries `required`. The area has no
`aria-required`. Its label is a `p`, so a press on it does not move the cursor into the area, as the label of every
other field does.
**Fix:** `"aria-required": "true"` in the attributes, and an `onClick` of the label that focuses the area.

### IN-04: "Bold", "Link" and the buttons of the link part do not wait while the bullet is saved

**File:** `src/shared/formatted-text/formatted-text-editor.tsx:87-125`.
The UI contract (line 410) says that while a request runs every button under the title has `aria-disabled="true"` and
ignores a press. The field has no property for a running request, so these buttons stay active.
**Fix:** an `isWaiting` property, or a sentence in the contract that these buttons belong to the field, which stays
editable.

### IN-05: One link with a bold word in it is two or three links

**File:** `src/shared/formatted-text/formatted-text.tsx:29-38`.
Each run renders its own `a`. The runs "see the ", "whole" (bold) and " work" with one address are three tab stops, and
a screen reader reads three links with three names.
**Fix:** group neighbours with the same address into one `TextLink` and put the `strong` inside it.

### IN-06: The first isolation test loads the app anew before the second user signs in

**File:** `e2e/library-isolation.spec.ts:91-95`.
The test says that the next user sees "no word of the one before". `signIn` starts with `page.goto("/sign-in")`, which
loads the app again and empties the cache of the browser page. The watcher also starts only with that load. So the test
proves the isolation on the server and would stay green with `userDataRule` removed. The rule itself is proven by
`src/app/user-data-rule.test.tsx`, with mocks.
**Fix:** after `signOut`, put the watcher into the open page with `page.evaluate`, and sign in with
`submitSignInForm(page, …)`, which opens nothing. The guard has already moved to the sign-in page.

### IN-07: The same test adds a job behind the page, for a reason that is gone

**File:** `e2e/library-isolation.spec.ts:22-45`.
"The page has no form for one yet" is no longer true. The test sends the request itself and repeats the request header
and the body of the contract.
**Fix:** use `addJob` of `e2e/library.ts` and delete the local one.

### IN-08: The time limit of the coverage proofs cannot end a run that hangs

**File:** `tooling/proofs/coverage-gate.test.ts:9-13`, `tooling/proof-runner.ts:60-66`.
The new comment says that "the limit only ends a run that hangs". The child runs in `spawnSync` with no `timeout`. It
blocks the thread, so the timer of the test cannot fire before the child has ended. A run that hangs is ended only by
the limit of the CI job, 20 minutes, and on a developer machine by nobody. What the limit does is to fail a run that was
slow and finished.
**Fix:** pass `timeout` to `spawnSync` from the proof, a little under the limit of the test; `runCommand` already throws
`result.error`.

### IN-09: The coverage gate counts test helpers as covered code

**File:** `vitest.config.ts:43`.
`src/shared/testing/` (about 380 lines), `src/features/library/item-form-cases.tsx` and `library-test-page.tsx` (about
540 lines) and `src/app/app-harness.tsx` are for tests only, as `tsconfig.app.json` knows, and the coverage set does not
leave them out. Nearly all their lines run in every test run, so they raise the number the gate of 90% compares. The
phase before had two such files; this one made it about 900 lines. Also, `docs/README.md:295` says that no production
file imports `src/shared/testing/`, and no tool holds that: the boundaries rule allows each feature the index of every
shared module.
**Fix:** exclude the files from the coverage set with their rows in the matrix (F-15), and see that the gate still
passes. For the import, one more entry in the bans of `eslint.config.ts` for files that are no tests.

### IN-10: A sentence of the matrix is no longer true

**File:** `docs/rule-matrix.md`, row F-37.
It says that the translations check does not know the plural forms of a language, "which no text uses yet".
`count.roles_one`, `count.roles_other`, `count.bullets_one` and `count.bullets_other` use them now. Both languages have
both forms, so no text is wrong.
**Fix:** say that the check compares them as plain keys. For the plan that reads the documents.

## Checked and found right

**Formatted text**
- No address but `http`, `https` and a one-person `mailto` reaches an `href` or a request. Paste and drop go through the
  parse rule of the link mark, a typed address through the check of the link part, a stored one through the document
  builder, and the display checks once more. The rule equals the one of the server (`LinkAddress.cs`), also for a user
  name in the address, a backslash, `%`, `,` and `;` in a mailbox, and line breaks in a subject. The app has no
  `window.open`; a link in a text opens with `noopener noreferrer`.
- The canonical form is the one of the server, rule by rule. Emoji, text from right to left, text that looks like
  markup, edge blanks, line breaks, an empty text and two bold runs side by side come out as on the server.
- Undo cannot take away the start text, and other runs make a new editor. After the field has left, the editor and its
  listeners are gone.
- The code of the editor is a file of its own: the index imports only its types, and a test walks the static imports.

**Data of the last user**
- The rule drops the data in the same step in which the session answer is stored, for a sign-out, a lost session, a
  session that ended elsewhere and another account. A running request is cancelled, and its late answer is stored
  nowhere. A failed session request and a change of language drop nothing. The key of `RequireSession` replaces the page
  before it is drawn. A page the browser kept asks everything again. The gap is WR-02 and nothing else.

**Shared forms**
- Compared line by line with the code removed from the account pages: no changed behaviour. The account pages bind the
  shared hooks to their own fields and texts.

**Shared controls**
- The label, the error line, the hint line and `aria-describedby` are wired once, for the text field and the select.
  `aria-invalid`, hover, the waiting look and the colours of the red button follow the UI contract. Nothing has a fixed
  width over 320 px.

**Texts**
- Both `library.json` files have the same 130 keys and the same placeholders, and every text equals the UI contract word
  for word in both languages. No key is without use. The privacy policy names what the library stores and that deleted
  items stay, in both languages, and has a new version name; it claims no encryption.

**Checks**
- No lint rule is weaker. The ban of the translation library still holds outside its module, now also inside
  `formatted-text`, and each of the three blocks repeats the bans of the others. Known-bad samples prove each block. No
  new inline suppression and no new exemption row.
- The first coverage proof is not weaker. It compares the same set as before, `src/shared/ui/` and a file nobody imports.
  A failed test in it gives no coverage message, so the proof would fail and not pass by mistake.
- `open-calls.ts` follows every request the app sends, its repeats too, and the setup makes the tests stricter: a request
  no longer leaks into the next test. `COMPONENT_BROWSER` and `COMPONENT_PORT` refuse a wrong value, and CI sets neither.
- The limit for library changes is raised only in the environment of the backend the browser tests start.

**Browser tests**
- The steps end with a look at stored data after a reload, and focus is checked by role and name. The two tests with two
  tabs compare the stored text of both tabs. No helper leaves the origin of the app.

## Fixes

Findings of this review:

- **WR-01:** fixed in `1eef01b`. One helper knows the key press that ends a composition, for all three places.
- **WR-02:** fixed in `50fdc42`, with a stronger test in `c3f8ebe`. A page that needs a session asks for it each time it
  opens and draws nothing of a user before the answer.
- **WR-03:** fixed in `418bedb`. The cells of a table and the terms of a list are blocks for the paste.
- **IN-01:** left. It waits for the next page that loads something.
- **IN-02, IN-03:** fixed in `77970a3`.
- **IN-04:** left. The contract decides it: these buttons belong to the field.
- **IN-05:** fixed in `483080b`.
- **IN-06, IN-07:** left. They are in `e2e/`, where another plan is at work.
- **IN-08:** fixed in `2845d8f`.
- **IN-09:** fixed in `c3cc993`. The lines counted went from 3545 to 3311 and the coverage from 99.68% to 99.66%.
- **IN-10:** left for the plan of the documents.

Findings of the library review, `04-REVIEW-FRONTEND-LIBRARY.md`:

- **WR-01:** in part, in `c1f2d1d`: without a connection a change fails at once and is not sent later. The rest, in
  `library-calls.ts` and `use-item-save.ts`, is open.
- **WR-02:** fixed in `c1f2d1d`.
- **WR-06:** fixed in `4cdac61`.

`1d9d8b7` takes copied lines out of the new tests and changes no behaviour.
