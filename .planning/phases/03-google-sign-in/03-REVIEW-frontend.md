---
phase: 03-google-sign-in
half: frontend
reviewed: 2027-01-01
head: 2e45245
status: issues_found
counts: { critical: 0, warning: 6, info: 6 }
---

# Phase 3: code review of the web app

Scope: `git diff main...2e45245 -- src/frontend`, without `src/api/generated/`. Paths below are relative to
`src/frontend/user-app/`. Nothing was built and no test was run: every finding comes from reading the code of the app,
of the backend routes it calls and of the installed query library. Where a finding rests on the behaviour of a browser,
it says so.

The structure is sound: one trip hook, one lock for the whole section, results compared with fixed names and never
rendered, and no way in assumed after a failed read. The findings sit at the edges between pages: what happens when the
page, the session or the move to the provider does not go the expected way.

## Critical

None.

## Warnings

### WR-01: A signed-in user who opens `/sign-in?google=<code>` sees and hears the result before the guard moves on

**File:** `src/app/router.tsx:101-114`, `src/features/account/google-notice.tsx:92-108`

`VisitorOnly` shows the sign-in page while the session is not known. The notice waits only for two animation frames,
about 30 ms, and never looks at the session. The session answer needs a network round trip.

1. A signed-in user opens `/sign-in?google=failed`. This address is real: the callback sends a connect there when its
   flow cookie is gone, for example after more than ten minutes at the provider.
2. After two frames the alert "The sign-in with Google did not work" is on the page, a screen reader announces it, and
   the value leaves the address.
3. The session answer arrives and the guard moves to `/account`, where nothing explains the text.

With a slow session request the text stays for seconds. The design contract says "the value is dropped and no text is
shown", and the app document says the user "sees no result text".

The test "a signed-in user with a result in the address is moved on" (`src/app/google-result-search.test.tsx:221`)
reads the page only after the move, so it cannot see the flash.

**Fix:** in `SignInPage`, read the session query and pass `google` to the screen only when the answer says signed out
or the session request failed. The notice mounts with the first value it gets, so its empty status element still comes
first. Add a test that holds the session request, expects no text and the value still in the address, then answers
signed in.

### WR-02: A trip to Google goes on after its page was left, and pulls the browser away later

**File:** `src/features/account/google-block.tsx:81-85`

`useGoogleTrip` awaits the start request and then calls `leaveForProvider(address)`. Nothing checks that the part is
still on the page. The promise of a mutation settles after its component has unmounted (`MutationObserver.mutate`
returns the promise of the mutation itself), and the links of the page work while the request runs.

1. A visitor presses "Continue with Google" on a slow connection.
2. They change their mind and press "Sign up", "Terms" or a header link. The app moves at once.
3. The start answer arrives, up to ten seconds later, and the browser leaves for Google from the page they are reading
   or the form they are filling in. What they typed is lost.

On `/account` the same happens after "Connect Google" and then "Sign out": the signed-out visitor is sent to Google for
a connect that the callback can only end as failed.

**Fix:** keep a mounted ref in the hook, set to true in the effect of `useShownAgain` and to false in its cleanup, and
return before `leaveForProvider` when it is false. Add a test that holds `googleStart`, unmounts the screen, releases
the answer and expects that the stand-in was not called.

### WR-03: A page that comes back from the back/forward cache keeps the session and the ways in of before the trip

**File:** `src/features/account/google-block.tsx:43-62`, `src/api/session-query.ts:22-29`,
`src/api/sign-in-methods-query.ts:172-181`

The `persisted` branch of `pageshow` ends the waiting look and does nothing else. The session and the ways in never go
stale by time and are not asked again on focus, and a page restored from the cache runs no first load. Before this phase
the app never left its own document in a normal flow; now every trip does, and the state it changes is the session.

- After a sign-in with Google, "Back" to the first `/sign-in` shows the form and the visitor's header links to a user
  who is signed in.
- After a connect, "Back" to the first `/account` shows "Not connected" and "Connect Google".
- On a shared computer: `/account`, "Connect Google", the trip, then "Sign out". "Back" past the provider's pages shows
  the first `/account` again, with the e-mail address and the ways in of the account that signed out.

The server still refuses every request without a session, so no account opens. This rests on the browser keeping the
page in that cache, which the app itself does nothing to prevent; it was not tried in a browser.

**Fix:** one listener in the app shell, beside the focus rule in `app.tsx`: on a `pageshow` with `persisted`, mark every
query stale with `queryClient.invalidateQueries()`. The guards, the header and the section then follow the new answers.
The test at `src/features/account/ways-in-section.test.tsx:595` renders the section alone, so its "no ways-in request"
stays true.

### WR-04: When the move to the provider does not happen, the page waits for ever

**File:** `src/features/account/google-block.tsx:58-61` and `:81-85`

After `location.assign` the only thing that ends the wait is a `pageshow` from the cache. A move that is given up fires
no such event.

1. A visitor presses "Continue with Google". The start answers and the browser begins to load the provider's page,
   which hangs.
2. They press Stop or Escape. The browser stays on the app's page.
3. "Opening Google…" stays. The Google button, "Sign in" and "Send the e-mail again" are all `aria-disabled`, and the
   password form ignores Enter. On `/account` both rows wait.

Only a reload helps, no text says so, and the reload drops what was typed. The contract's "stays until the page is gone"
does not cover a page that is never gone. Reasoned from the code and from how browsers handle a stopped move; not tried
in a browser.

**Fix:** let the wait also end after a bounded time, for example 15 seconds, when the page is still there. The page is
then at rest and the button is the retry. Clear the timer when the wait ends. Record the bound in the app document.

### WR-05: "Sign out" during a change of a way in can leave the browser signed in while the app says signed out

**File:** `src/api/account-calls.ts:135-142` and `:289-333`

The section blocks its own buttons while a change runs, but not "Sign out" in the header. Every accepted change issues
the session cookie again (`WayInAnswers.ToAnswerAsync` in the backend), and the sign-out only deletes the cookie.

1. A user presses "Add a password" and then "Sign out" at once. Both requests are under way with a valid session.
2. The sign-out is the cheaper request and answers first: the cookie is deleted, the app sets the session to signed out
   and shows the sign-in page.
3. The answer of the change arrives and sets a fresh, persistent session cookie.

The app shows a visitor, and nothing asks the session again. The next load of the site opens the account. On a shared
computer that is the next person. The window is the length of one request, so it is rare, but what it leaves behind is
an open account after a visible sign-out.

**Fix:** give `useSignOut`, `useSetPassword`, `useRemovePassword` and `useGoogleUnlink` one shared mutation scope
(`scope: { id: "session-cookie" }`). The installed query library runs the calls of one scope one after another, so the
sign-out is sent after the change has answered. Add a test that holds `setPassword`, presses "Sign out" and expects no
`signOut` request until the change ends.

### WR-06: The new-password field exists three times, and the third copy was reordered to pass the duplication check

**File:** `src/features/account/password-row.tsx:193-203`, `src/features/account/sign-up-form.tsx:188-200`,
`src/features/account/reset-password-screen.tsx:157-167`

The three fields carry the same six fixed props: the hint with the shortest length, the "Show password" text,
`autoComplete="new-password"`, `required`, the error line and the change handler. Only the label differs. The run notes
say that the props of the third were put in another order so that the duplication check passes. Rule F-34 asks for one
shared implementation and for a copied block to be moved into it, which the reorder avoids. A later change of the password
rule or of the hint now has to be made in three places, and no check notices a missed one.

**Fix:** a `NewPasswordField` in the account feature, in the form of `email-field.tsx`: it wraps `PasswordField`, fixes
`showLabel`, `hint`, `autoComplete` and `required`, and takes the label, the ref, the value, the change handler and the
error line.

## Info

### IN-01: The address the browser is sent to is not checked

**File:** `src/api/leave-for-provider.ts:19-21`

The address comes only from the answer of `googleStart`, through one path, and no value of the address bar reaches it.
But it is followed whatever it is: the generated schema says only "a text". A `javascript:` address would run in the
app's origin, and an empty one would reload the page. It cannot be reached today: the backend builds the address from
the provider's own document and, under an `https` authority, accepts only `https` addresses there.

**Fix, worth doing now because it is small:** before the move, parse the address and accept it only when its scheme is
`https:` or its origin is the app's own, which the local stand-in needs; otherwise throw, and the button shows the
failed text. The test "the helper assigns the window's location" passes a bare fragment and needs an absolute address
of the test page instead.

### IN-02: A late answer moves focus on a page the user has moved to

**File:** `src/features/account/google-sign-up-screen.tsx:99-108`, `src/features/account/account-screen.tsx:118-127`

`focusPageTitle` focuses the title of whatever page is shown now. A visitor presses "Create account", then "Back to sign
up", and starts to type. The answer "the sign-up is gone" arrives, `end` runs for the page that was left, and focus
jumps from the e-mail field to the title. "Try again" followed by a header link does the same. The account page has had
this since Phase 2.

**Fix:** skip the focus move when the screen is no longer mounted, with the same kind of ref as in WR-02.

### IN-03: The section is not tied to the account it shows

**File:** `src/features/account/account-screen.tsx:135-140`, `src/features/account/use-ways-in.ts:243-246`

Two tabs share one session cookie. Tab 1 shows the account page of A. In tab 2 the user signs out and signs in as B. In
tab 1 "Remove password" or "Add a password" now changes the account of B, while the page goes on showing the address of
A. For an added password the hidden account input also gives A's address to the password manager. After a change only
the ways in are asked again, never the session.

**Fix:** ask the session again beside the ways in after a change, and give `WaysInSection` the address as its `key`, so
another account starts a new section. This does not prevent the first wrong change; only an account check in the request
would, and that is a change of the contract.

### IN-04: The result of a change keeps the language it was written in

**File:** `src/features/account/use-ways-in.ts:303`, `:305` and `:406`

The three success texts are finished texts when they enter the request hook. After a switch to Spanish the section, the
problems and the result of a connect follow, but "Your password is saved…" stays English inside a page marked as
Spanish, until the row starts a new request. The hook documents this from Phase 2, where such a text was short-lived.
Here it stays as long as the page is open.

**Fix:** keep the key of the text in the hook, as it already does for the progress text.

### IN-05: The way back from the provider's page is proved only with a made-up event

**File:** `src/features/account/google-block.test.tsx:373`, `src/features/account/ways-in-section.test.tsx:595`

Both tests dispatch `pageshow` by hand. No browser spec presses "Back" on the page of the stand-in, and plan 24 does not
list one.

**Fix:** one browser test: `/sign-in`, the Google button, `page.goBack()` on the stand-in's page, then the button works,
no text is shown, and a second press reaches the stand-in. The test browsers may reload the page instead of restoring
it, so this proves the visible result and not the cache itself.

### IN-06: `use-ways-in.ts` holds three unrelated things

**File:** `src/features/account/use-ways-in.ts` (464 lines), `src/features/account/google-sign-up-screen.tsx:130-143`

The account screen imports the hooks of its session block from the state file of the section, and the section imports
the trip hook from a component file. The consent page builds the same "checking, or the failed text" message by itself,
in other words. See the follow-ups.

## The follow-ups

| Follow-up | Now? | Why |
|-----------|------|-----|
| One shared new-password field | Yes | WR-06: it is a rule that was got round, and the fix is about twenty lines |
| Split of `use-ways-in.ts` | Yes, as a pure move | `AskedRequest`, `CheckingKey`, `useKeptFailure` and `useAskedMessage` into `use-asked-request.ts`. Two screens use them and neither is about ways in. The consent page can use `useAskedMessage` later |
| A file for `afterNextPaint` and `useNoticeMessage` | Yes, in the same commit | Both are used by the notice and the section. Move `useGoogleTrip` and `useShownAgain` out of `google-block.tsx` too, because WR-02 and WR-04 change them anyway |
| `requestTests` takes the running text | No | It saves a few lines of tests and proves nothing new. Take it when a third part starts a request with a text of its own |

Suggested order: the moves first, then WR-02 and WR-04 in the moved trip hook, then WR-01, WR-03, WR-05 and WR-06, with
IN-01 and IN-05 beside them. IN-02, IN-03 and IN-04 can wait.

## Checked and found right

- **The `google` value.** The six names equal `GoogleResultCodes` of the backend. An unknown name, another letter case,
  an empty value, a number, a repeated value, markup and a code of the other page write nothing and leave the address.
  The move replaces the history entry, keeps `returnTo` and moves no focus. The value is never rendered.
- **"Connected" tells the truth.** It is written only when the ways in hold Google. While the section checks or shows
  its failed state the value waits in the address, and after "Try again" it is written by the same rule.
- **A cancelled or failed trip.** Both pages are at rest with a working button. The notice survives typing and a refused
  password sign-in.
- **A failed start.** The button is the retry and keeps focus, the trace id line shows, and the controls of the other
  form work again.
- **The consent page.** A reload asks again, and the box is never ticked. An expired sign-up gives the ended view with a
  link back and focus on the title. An accepted sign-up is not sent twice when the session request fails. If the answer
  to the sign-up itself is lost, the next press gives the ended view, and a new trip signs the person in.
- **A lost session during a change.** The 401 rule asks the session again and the guard moves to the sign-in page with
  the return address.
- **A failed read after a change.** The rows leave, the message of the changed row is removed, focus goes to the
  heading, and "Try again" writes no late result. A change whose answer was lost recovers on the next press.
- **The caches.** A ways-in request that still runs is ended before the new one, an old answer is never shown beside a
  failure, and both new queries are dropped with their last reader. No password stays in the mutation cache.
- **Double presses and overlap.** One lock covers both rows and the trip, and it is set before the first wait, so two
  presses in one tick send one request.
- **Accessibility.** Status elements are on the page before their text, and a repeated problem is a new alert. Rows are
  groups named by their row names. An unavailable button is described by its sentence and stays a tab stop. The hidden
  account input is no tab stop and hidden from assistive technology.
- **Texts.** All 37 new and changed rows of the design contract were compared with the translation files by a script: no
  difference in either language.
- **The return address.** It is passed on as it is and followed only through `safeReturnPath`.
