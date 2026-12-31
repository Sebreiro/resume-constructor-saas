---
phase: 02-accounts
reviewed: 2026-12-31T18:33:25Z
depth: deep
files_reviewed: 138
files_reviewed_list:
  - src/frontend/user-app/contract/api.json
  - src/frontend/user-app/e2e/account.ts
  - src/frontend/user-app/e2e/caught-mail.ts
  - src/frontend/user-app/e2e/fixtures.ts
  - src/frontend/user-app/e2e/foreign-origin-guard.spec.ts
  - src/frontend/user-app/e2e/keyboard.spec.ts
  - src/frontend/user-app/e2e/language.spec.ts
  - src/frontend/user-app/e2e/mail-folder.ts
  - src/frontend/user-app/e2e/password-reset.spec.ts
  - src/frontend/user-app/e2e/session.spec.ts
  - src/frontend/user-app/e2e/sign-up.spec.ts
  - src/frontend/user-app/playwright.config.ts
  - src/frontend/user-app/src/api/account-calls.test.ts
  - src/frontend/user-app/src/api/account-calls.ts
  - src/frontend/user-app/src/api/account-mock-scenarios.test.ts
  - src/frontend/user-app/src/api/account-mock-scenarios.ts
  - src/frontend/user-app/src/api/errors.test.ts
  - src/frontend/user-app/src/api/errors.ts
  - src/frontend/user-app/src/api/generated-mocks.test.ts
  - src/frontend/user-app/src/api/http-client.test.ts
  - src/frontend/user-app/src/api/http-client.ts
  - src/frontend/user-app/src/api/index.ts
  - src/frontend/user-app/src/api/mock-worker.ts
  - src/frontend/user-app/src/api/request-display-state.test.ts
  - src/frontend/user-app/src/api/request-display-state.ts
  - src/frontend/user-app/src/api/session-query.test.ts
  - src/frontend/user-app/src/api/session-query.ts
  - src/frontend/user-app/src/api/transport.test.ts
  - src/frontend/user-app/src/api/transport.ts
  - src/frontend/user-app/src/app/account-language.test.tsx
  - src/frontend/user-app/src/app/account-language.ts
  - src/frontend/user-app/src/app/account-nav.module.css
  - src/frontend/user-app/src/app/account-nav.test.tsx
  - src/frontend/user-app/src/app/account-nav.tsx
  - src/frontend/user-app/src/app/app.test.tsx
  - src/frontend/user-app/src/app/app.tsx
  - src/frontend/user-app/src/app/fallback-screens.test.tsx
  - src/frontend/user-app/src/app/focus-after-move.test.tsx
  - src/frontend/user-app/src/app/focus-after-move.ts
  - src/frontend/user-app/src/app/page-footer.module.css
  - src/frontend/user-app/src/app/page-footer.test.tsx
  - src/frontend/user-app/src/app/page-footer.tsx
  - src/frontend/user-app/src/app/page-header.module.css
  - src/frontend/user-app/src/app/page-header.tsx
  - src/frontend/user-app/src/app/query-client.test.tsx
  - src/frontend/user-app/src/app/query-client.ts
  - src/frontend/user-app/src/app/return-path.test.ts
  - src/frontend/user-app/src/app/return-path.ts
  - src/frontend/user-app/src/app/root-layout.module.css
  - src/frontend/user-app/src/app/root-layout.tsx
  - src/frontend/user-app/src/app/router.tsx
  - src/frontend/user-app/src/app/session-guards.test.tsx
  - src/frontend/user-app/src/app/session-guards.tsx
  - src/frontend/user-app/src/app/sign-out-button.tsx
  - src/frontend/user-app/src/app/sign-out.test.tsx
  - src/frontend/user-app/src/features/account/account-pages.module.css
  - src/frontend/user-app/src/features/account/account-pages.test.tsx
  - src/frontend/user-app/src/features/account/account-screen.module.css
  - src/frontend/user-app/src/features/account/account-screen.test.tsx
  - src/frontend/user-app/src/features/account/account-screen.tsx
  - src/frontend/user-app/src/features/account/email-field.tsx
  - src/frontend/user-app/src/features/account/email-request-form.test.tsx
  - src/frontend/user-app/src/features/account/email-request-form.tsx
  - src/frontend/user-app/src/features/account/field-checks.test.ts
  - src/frontend/user-app/src/features/account/field-checks.ts
  - src/frontend/user-app/src/features/account/forgot-password-screen.test.tsx
  - src/frontend/user-app/src/features/account/forgot-password-screen.tsx
  - src/frontend/user-app/src/features/account/form-texts.test.ts
  - src/frontend/user-app/src/features/account/form-texts.ts
  - src/frontend/user-app/src/features/account/inbox-view.test.tsx
  - src/frontend/user-app/src/features/account/inbox-view.tsx
  - src/frontend/user-app/src/features/account/index.ts
  - src/frontend/user-app/src/features/account/link-fragment.test.tsx
  - src/frontend/user-app/src/features/account/link-fragment.ts
  - src/frontend/user-app/src/features/account/reset-password-screen.test.tsx
  - src/frontend/user-app/src/features/account/reset-password-screen.tsx
  - src/frontend/user-app/src/features/account/screen-cases.tsx
  - src/frontend/user-app/src/features/account/screen-harness.tsx
  - src/frontend/user-app/src/features/account/sign-in-resend.tsx
  - src/frontend/user-app/src/features/account/sign-in-screen.test.tsx
  - src/frontend/user-app/src/features/account/sign-in-screen.tsx
  - src/frontend/user-app/src/features/account/sign-up-form.tsx
  - src/frontend/user-app/src/features/account/sign-up-screen.module.css
  - src/frontend/user-app/src/features/account/sign-up-screen.test.tsx
  - src/frontend/user-app/src/features/account/sign-up-screen.tsx
  - src/frontend/user-app/src/features/account/use-form-request.test.tsx
  - src/frontend/user-app/src/features/account/use-form-request.ts
  - src/frontend/user-app/src/features/account/verify-email-resend.tsx
  - src/frontend/user-app/src/features/account/verify-email-screen.test.tsx
  - src/frontend/user-app/src/features/account/verify-email-screen.tsx
  - src/frontend/user-app/src/features/legal/document-screen.module.css
  - src/frontend/user-app/src/features/legal/document-screen.tsx
  - src/frontend/user-app/src/features/legal/index.ts
  - src/frontend/user-app/src/features/legal/legal-screens.test.tsx
  - src/frontend/user-app/src/features/legal/privacy-screen.tsx
  - src/frontend/user-app/src/features/legal/terms-screen.tsx
  - src/frontend/user-app/src/features/start/start-screen.tsx
  - src/frontend/user-app/src/shared/i18n/index.ts
  - src/frontend/user-app/src/shared/i18n/instance.test.tsx
  - src/frontend/user-app/src/shared/i18n/instance.ts
  - src/frontend/user-app/src/shared/i18n/language-switcher.test.tsx
  - src/frontend/user-app/src/shared/i18n/language-switcher.tsx
  - src/frontend/user-app/src/shared/i18n/locales.test.ts
  - src/frontend/user-app/src/shared/i18n/locales/en/account.json
  - src/frontend/user-app/src/shared/i18n/locales/en/common.json
  - src/frontend/user-app/src/shared/i18n/locales/en/legal.json
  - src/frontend/user-app/src/shared/i18n/locales/es/account.json
  - src/frontend/user-app/src/shared/i18n/locales/es/common.json
  - src/frontend/user-app/src/shared/i18n/locales/es/legal.json
  - src/frontend/user-app/src/shared/i18n/resources.ts
  - src/frontend/user-app/src/shared/i18n/rich-text.test.tsx
  - src/frontend/user-app/src/shared/i18n/rich-text.tsx
  - src/frontend/user-app/src/shared/legal/document-versions.ts
  - src/frontend/user-app/src/shared/legal/index.ts
  - src/frontend/user-app/src/shared/ui/button.module.css
  - src/frontend/user-app/src/shared/ui/button.test.tsx
  - src/frontend/user-app/src/shared/ui/checkbox-field.module.css
  - src/frontend/user-app/src/shared/ui/checkbox-field.test.tsx
  - src/frontend/user-app/src/shared/ui/checkbox-field.tsx
  - src/frontend/user-app/src/shared/ui/form-message.module.css
  - src/frontend/user-app/src/shared/ui/form-message.test.tsx
  - src/frontend/user-app/src/shared/ui/form-message.tsx
  - src/frontend/user-app/src/shared/ui/index.ts
  - src/frontend/user-app/src/shared/ui/page-title.test.tsx
  - src/frontend/user-app/src/shared/ui/page-title.tsx
  - src/frontend/user-app/src/shared/ui/password-field.module.css
  - src/frontend/user-app/src/shared/ui/password-field.test.tsx
  - src/frontend/user-app/src/shared/ui/password-field.tsx
  - src/frontend/user-app/src/shared/ui/text-field.module.css
  - src/frontend/user-app/src/shared/ui/text-field.test.tsx
  - src/frontend/user-app/src/shared/ui/text-field.tsx
  - src/frontend/user-app/src/shared/ui/text-link.module.css
  - src/frontend/user-app/src/shared/ui/text-link.test.tsx
  - src/frontend/user-app/src/shared/ui/text-link.tsx
  - src/frontend/user-app/tooling/document-versions.test.ts
  - src/frontend/user-app/tooling/e2e-caught-mail.test.ts
  - src/frontend/user-app/tsconfig.app.json
  - src/frontend/user-app/tsconfig.test.json
findings:
  critical: 0
  warning: 6
  info: 11
  total: 17
  necessity: 1
status: issues_found
---

# Phase 2: Code Review Report — frontend

**Reviewed:** 2026-12-31T18:33:25Z
**Depth:** deep
**Files Reviewed:** 138 (every file under `src/frontend/user-app` changed since `fa36a86`, without generated code, lock files and Markdown)
**Status:** issues_found

## Summary table

| Severity | Count | IDs |
|----------|-------|-----|
| critical | 0 | none |
| high | 1 | WR-01 |
| medium | 5 | WR-02, WR-03, WR-04, WR-05, WR-06 |
| low | 11 | IN-01 to IN-11 |

The frontmatter maps high and medium to `warning` and low to `info`.

| ID | Severity | Area | Finding | Place |
|----|----------|------|---------|-------|
| WR-01 | high | test reliability | The flaky sign-in focus test swaps the session mock while the app's first session request may still be unanswered | `src/app/focus-after-move.test.tsx:64-74` |
| WR-02 | medium | correctness | A sign-in the server accepted shows nothing and changes nothing when the session request after it fails | `src/api/account-calls.ts:103-110` |
| WR-03 | medium | accessibility | The consent error line is never an alert, so it is not announced when focus is already on the box | `src/features/account/sign-up-form.tsx:285-295` |
| WR-04 | medium | correctness | A link of an e-mail opened in a tab that already shows that page is removed and not used | `src/features/account/link-fragment.ts:61-73` |
| WR-05 | medium | rule F-34 | Four copies of the "error line, alert when focus is already there, focus the first failed field" logic | four files, see the finding |
| WR-06 | medium | rule F-34 | The outcome `fieldErrors` carries no errors, which forces two workarounds and two state reads | `src/features/account/use-form-request.ts:83-92` |
| IN-01 | low | rule F-34 | `useSessionMessage` repeats `useMessage` | `src/features/account/account-screen.tsx:83-96` |
| IN-02 | low | duplication | Two copies of the waiting "Try again" button in the account feature | `account-screen.tsx:105-113`, `verify-email-screen.tsx:152-162` |
| IN-03 | low | structure | The `.help` class of the inbox view lives in the sign-up page's style file | `src/features/account/inbox-view.tsx:134` |
| IN-04 | low | correctness | A server field error of a request whose field is not on the screen shows an empty message, or moves focus off the resend button | `inbox-view.tsx:124-128`, `sign-in-screen.tsx:143-149` |
| IN-05 | low | contract | "Use another address" brings the form back with the consent box ticked | `src/features/account/sign-up-screen.tsx:37` |
| IN-06 | low | robustness | "Try again" of the account page guards a second press by a render value, not by a ref | `src/features/account/account-screen.tsx:183-192` |
| IN-07 | low | security | A reset link that was opened and not used stays in the browser's history list with its token | `src/features/account/link-fragment.ts:66-70` |
| IN-08 | low | test isolation | A saved language leaks between component tests | `tooling/vitest-browser-setup.ts:11-14` |
| IN-09 | low | test strength | A "second press sends nothing" check reads the request list with no wait | `src/app/sign-out.test.tsx:133-137` |
| IN-10 | low | tooling | Test-only helper files count as product code in the coverage thresholds | `vitest.config.ts:8-9` |
| IN-11 | low | necessity | `RichText` has a `values` prop no product code passes | `src/shared/i18n/rich-text.tsx:71-72` |

## Summary

The product code of `src/api`, `src/app`, `src/features/account`, `src/shared/i18n`, `src/shared/ui`,
`src/shared/legal`, `src/features/legal` and the changed start screen was read in full, with the installed versions
of TanStack Router, TanStack Query, ky, MSW and react-i18next read in `node_modules` where behaviour depended on
them. The tests of `src/app`, the API tests on transport and account calls, the account screen, link fragment and
shared screen cases, and the browser tests `session`, `password-reset`, `sign-up`, `keyboard`, `language` and
`foreign-origin-guard` with `e2e/account.ts` were read in full; the other test files were read by their test
titles and the sections that touch a finding. `.claude/gsd-core/references/necessity-review.md` was read.

No critical finding and no security defect that needs a change before merge. The security-sensitive parts are
sound (see "Sound areas"). The findings are one unreliable test (the known flaky one), three behaviour gaps a user
can meet (WR-02, WR-03, WR-04), and copied logic that the F-34 rule asks a review to catch (WR-05, WR-06, IN-01,
IN-02).

Not run, as instructed: `pnpm check`, the whole component project, the browser tests. Run: the single file
`src/app/focus-after-move.test.tsx`, nine times (details under WR-01).

The working tree holds changes that are not from this review: modified and new files under `src/backend`,
`.planning/state.json` and `02-REVIEW-backend.md`. This review changed no file but this one, and nothing under
`src/frontend` differs from the last commit.

## Conclusion on the flaky test

**The product has no race here; the test is weak.** The full mechanism and the fix are in WR-01. In short: the
test puts the "signed in" session mock in place right after mounting the app, without waiting for the app's first
session request to be answered. MSW picks the handler when the service worker's message reaches the page, not when
the app sends the request. When that message arrives after the mock swap, the first answer already says "signed
in", the visitor guard moves to `/account` before the test presses a key, and the focus rule correctly moves no
focus, because no key or pointer was pressed yet. Every other test that signs in through the form waits for the
first session answer before it swaps the mock; this one is the only one that does not.

This is a conclusion from reading the code. It was not reproduced: the file passed 8 of 8 tests in nine runs
alone, five of them under a CPU load of 24 busy threads on 16 cores. That matches the report that it never fails
alone, and it means CPU load on the page alone does not trigger it.

## Sound areas

- **Return address, open redirect.** `safeReturnPath` (`src/app/return-path.ts:36`) compares the value by equality
  with a fixed list and never parses it. `//host`, `/\host`, a full address, a path with a search value and a
  value that is no text all give `/account`. `/sign-in` and `/sign-up` are not in the list, so a guard cannot
  send a user round in a loop, and a test compares the list with the router's routes. Both guards move with
  `replace`, so "Back" does not return to a page that moves again; the browser tests prove it.
- **Token handling.** `readLinkFragment` takes the values as given; the token lives in component state and in the
  body of one `POST`. It reaches no storage, no query key, no message and no log. The backend's token is
  Base64Url, so the lack of decoding loses nothing. One limit is IN-07.
- **Caches after a page leaves.** Every account call has `gcTime: 0` and no retry
  (`src/api/account-calls.ts`), so a settled call with its password or token leaves the mutation cache when its
  screen unmounts; a test proves it for sign-in. The session query holds the address and the language only, and
  sign-out replaces that answer.
- **Server text and address text as markup.** No `dangerouslySetInnerHTML` and no `innerHTML` in product code.
  Screens show codes mapped to texts of the translation files and never a `title` or `detail` of the server. The
  address of the inbox view and of the account page is rendered as text; tests with markup in the address prove
  both. `escapeValue: false` is safe for `RichText`: the installed react-i18next escapes the values of `Trans`
  when that option is off, and `rich-text.test.tsx` proves a value never becomes a mark.
- **`X-RC-Request`.** The header is set on the one ky instance (`src/api/transport.ts:38`), product code has no
  other `fetch`, and `transport.test.ts` proves the header on a `GET` and a `POST` through the real instance.
- **Session state.** After sign-in the session is asked again before the call reports success; after sign-out it
  is set to signed out with any running session request ended first; after a reset it is asked again and set to
  signed out when that fails. A 401 with no known code marks the session stale once, and the session request's
  own error is left out, so the rule cannot loop.
- **Double submits.** `useFormRequest` guards by a ref, so a second submit in the same tick starts nothing.
- **Session loading or failed.** The visitor pages show at once; the account page shows a status line, then the
  failure with "Try again"; the header shows nothing while the session is unknown and the visitor's links after a
  failure. A new guard that mounts on a failed session asks again by itself.
- **Focus rule.** In the installed router `onResolved` is emitted after the new matches are committed and their
  layout effects ran, so the new `PageTitle` is registered when the rule focuses it. Nothing in the product takes
  focus after the title gets it.
- **Account language rule.** `adoptLanguage` switches only when the browser has no saved choice and the app has
  the language; a failed save to the account is swallowed as the decision says.
- **Form message, `aria-busy`, `aria-disabled`.** One persistent `status` element and a keyed `alert`; waiting
  buttons keep focus. The start screen's `disabled` is the Phase 1 behaviour the contract keeps.

## Narrative Findings (AI reviewer)

## Warnings

### WR-01: The flaky sign-in focus test swaps the session mock before the first session answer

**Severity:** high (test reliability; no product defect)
**File:** `src/frontend/user-app/src/app/focus-after-move.test.tsx:64-74` (and `openApp`, lines 25-32)
**Issue:** `openApp("/sign-in")` mounts the app and awaits `router.load()`. It does not wait for the session
request that the header and `VisitorOnly` start at mount. The next line, `applyAccountMock({ session: "signed-in" })`,
prepends a "signed in" session handler with `worker.use(...)`. MSW resolves the handler for a request when the
service worker's message for that request reaches the page, so the handler list of that later moment decides the
answer. The sequence that fails:

1. The app mounts and sends `GET /api/account/session`.
2. `router.load()` resolves and `worker.use(signed-in)` runs before the service worker's message arrives. This
   needs the service worker's message to be slower than the mount and the load, which fits a busy browser in a
   large parallel run and fits "never when the file runs alone".
3. The first session answer is "signed in". `VisitorOnly` (`src/app/session-guards.tsx:64-68`) renders
   `Navigate` to `/account`.
4. `fill()` sends no `keydown` and no `pointerdown`, so `hasPressed` in `src/app/focus-after-move.ts:24-28` is
   still `false` and `onResolved` moves no focus. That is the rule working as designed: a redirect before any
   press is a first load.
5. The test then fails in one of two ways, by timing: a `fill` finds no textbox because the sign-in form is gone,
   or Enter lands on the body and `toHaveFocus` at line 72 fails with the account title visible and not focused.

Evidence that this is the cause and not the product:

- The four comparable tests wait for the first answer before the swap and are not reported flaky:
  `session-guards.test.tsx` waits for the sign-in title after a redirect that needs the signed-out answer,
  `sign-in-screen.test.tsx` awaits `queryClient.query(sessionQueryOptions())`, `account-nav.test.tsx:214-215`
  waits for the "Sign up" link, `account-language.test.tsx` waits for the visitor link.
- The normal path is deterministic: `runClientTransaction` awaits `router.startTransition(commit, matches)`, which
  resolves from the layout effect of `MatchesInner` after the commit, and only then emits `onResolved` with a
  `pathChanged` computed against the last resolved location.
- A second contributor: `expect.element(...)` at line 72 uses the default poll time of one second for a chain of
  a `POST`, a `GET`, a route change and a focus move. No timeout is set in `vitest.config.ts`.

Not reproduced (nine passing runs of the file, five under CPU load), so treat step 2 as the explanation that fits
the code and the reports, not as a measured fact.

**Fix:** wait for the first session answer before the swap, and give the last assertion room:

```ts
test("after sign-in the title of the account page has focus", async () => {
  const main = await openApp("/sign-in");
  await queryClient.query(sessionQueryOptions());
  await applyAccountMock({ session: "signed-in" });

  await main.getByRole("textbox", { name: "E-mail address" }).fill("ada@example.test");
  await main.getByLabelText("Password", { exact: true }).fill("the password of Ada");
  await userEvent.keyboard("{Enter}");

  await expect.element(titleOf("Your account"), { timeout: 5000 }).toHaveFocus();
  expect(router.state.location.pathname).toBe("/account");
});
```

The lasting fix is in the mock: let the `signIn` handler of `account-mock-scenarios.ts` turn the session answer
to "signed in" (and `signOut` and `resetPassword` to "signed out"), as a server does. Then no test swaps a mock
between a mount and a press, and the five tests above lose their manual wait.

### WR-02: A sign-in the server accepted shows nothing when the session request after it fails

**Severity:** medium
**File:** `src/frontend/user-app/src/api/account-calls.ts:103-110` with `askSessionAgain` at `:41-49`; the screen
at `src/frontend/user-app/src/features/account/sign-in-screen.tsx:151-156`
**Issue:** `useSignIn` reports success when the server accepted the sign-in, whatever the session request after
it did. `askSessionAgain` turns a failed session request into `false`, and `onSuccess` drops that value. The
session query then holds the old answer `SignedOut` with an error, so `VisitorOnly` keeps the form, the header
keeps "Sign in" and "Sign up", and the form message is empty because the screen has no success text.
**Failing scenario:** a user submits a right address and password; the `POST` answers 204; the connection drops,
or the server answers 500, for the `GET /api/account/session` that follows (after ky's two retries). The form
shows "Sending…" and then nothing. The user is signed in on the server, sees the page of a visitor, and gets no
text that says what happened or what to do. The account page has a text and "Try again" for the same failure; the
sign-in page has none. No test covers what the screen shows in this case; `account-calls.test.ts` pins only the
call's return value.
**Fix:** let the failure reach the form, where "Sign in" is the retry (a second sign-in is harmless):

```ts
const askSessionAgain = async (queryClient: QueryClient): Promise<void> => {
  const options = sessionQueryOptions();
  await queryClient.cancelQueries({ queryKey: options.queryKey, exact: true });
  await queryClient.invalidateQueries({ queryKey: options.queryKey, exact: true, refetchType: "none" });
  await queryClient.query(options);
};

export const useSignIn = () => {
  const queryClient = useQueryClient();
  return useMutation({
    ...getSignInMutationOptions<Error>(),
    ...sentOnce,
    onSuccess: () => askSessionAgain(queryClient),
  });
};
```

The call then rejects with the session request's error, and `useFormRequest` shows the text of its kind with the
trace id line. `useResetPassword` catches the rejection and sets the session to signed out, as it does now. The
doc comment at lines 94-99 and the test that pins "still reports success" change with it, and a screen test for
`{ session: "failed" }` after an accepted sign-in is added.

### WR-03: The consent error line is never an alert

**Severity:** medium (accessibility, against the design contract)
**File:** `src/frontend/user-app/src/features/account/sign-up-form.tsx:285-295`;
`src/frontend/user-app/src/shared/ui/checkbox-field.tsx:9-15` and `:48-52`
**Issue:** `useShownErrors.show` (`sign-up-form.tsx:119-126`) works out `alertField` for all three fields, and
`lineOf` returns `errorAlertKey` for it. The consent box gets only `error={lineOf("acceptsDocuments").error}`:
`CheckboxField` has no alert key, and its error line is a plain `<p>`. The contract says: "When focus is already
on that field, its error line is a new `alert` element on each failed submit", and it names Enter as the way the
keyboard submits.
**Failing scenario:** a keyboard user fills the address and the password, tabs to the consent box, leaves it
unticked and presses Enter (Enter in a checkbox submits the form in Chromium and Firefox). The consent box is the first failed field and
already has focus, so `input.focus()` moves nothing and the line "Accept the terms and the privacy policy…" is
shown as plain text. A screen reader announces nothing, and a second Enter announces nothing again. The same
holds in a browser where a pressed button takes no focus (Safari) for a user whose focus was on the box. No test
covers it: `sign-up-screen.test.tsx:262-276` proves the alert for the e-mail field only.
**Fix:** give `CheckboxField` the prop `TextField` has and pass the whole line:

```tsx
export type CheckboxFieldProps = Omit<ComponentProps<"input">, "type" | "children"> & {
  readonly children: ReactNode;
  readonly error?: string | undefined;
  readonly errorAlertKey?: number | undefined;
};

<p
  key={errorAlertKey}
  id={errorId}
  className={styles["error"]}
  role={errorAlertKey === undefined ? undefined : "alert"}
>
  {error}
</p>
```

```tsx
<CheckboxField ref={consentRef} required checked={values.acceptsDocuments} {...lineOf("acceptsDocuments")} ...>
```

Add a test: focus on the unticked box, Enter, the line is an alert; a second Enter gives a new alert element.

### WR-04: A link opened in a tab that already shows the page is removed and not used

**Severity:** medium
**File:** `src/frontend/user-app/src/features/account/link-fragment.ts:61-73`; the users at
`verify-email-screen.tsx:55-58` and `reset-password-screen.tsx:296-297`
**Issue:** the hook reads the fragment once, in the initial state, and its effect removes every later fragment
without reading it ("A fragment that arrives later is removed and not read"). An address that differs from the
open one only by its fragment does not load the page again; the browser changes the fragment in place. Neither
the design contract nor the context asks for a later link to be dropped. The browser tests know the trap and step
round it: `e2e/account.ts:149-151` and `:169-172` refuse to open a link in a page that already shows its path.
**Failing scenario:** a user opens an old verification link. The page shows "the link does not work" and the
small form. The user asks for a new e-mail there, copies the link from the e-mail and pastes it into the same
tab. The address bar shows `/verify-email` again at once, the page still says the link does not work, and no
request is sent. The same happens on `/reset-password` in its link view. The token is not used up, so opening the
link in a new tab works, but nothing tells the user that.
**Fix:** take a later fragment that holds a link, and start the page anew for it:

```ts
export const useLinkFragment = (): LinkFragment | undefined => {
  const hash = useLocation({ select: (location) => location.hash });
  const navigate = useNavigate();
  const [link, setLink] = useState(() => readLinkFragment(hash));

  useEffect(() => {
    if (hash === "") {
      return;
    }
    const later = readLinkFragment(hash);
    if (later !== undefined) {
      setLink(later);
    }
    void navigate({ to: ".", hash: "", replace: true });
  }, [hash, navigate]);

  return link;
};
```

The two screens then key their flow on the link (for example `key={link?.token}` on an inner component), so the
verification request is sent for the new link and the reset page shows its form. Add a component test that sets a
second fragment on a mounted page, and drop the guard in `openMailLink`.

### WR-05: Four copies of the error-line logic (rule F-34)

**Severity:** medium (a rule `pnpm check` cannot see: "Copies the check cannot see, such as the same logic
written in other words, are caught in PR review")
**File:**
- `src/frontend/user-app/src/features/account/email-request-form.tsx:72-86` (`useFieldLine`)
- `src/frontend/user-app/src/features/account/reset-password-screen.tsx:104-119` (`useErrorLine`)
- `src/frontend/user-app/src/features/account/sign-in-screen.tsx:102-119` (`useFieldLines`)
- `src/frontend/user-app/src/features/account/sign-up-form.tsx:113-133` (`useShownErrors`)

**Issue:** all four hold the same rule in other words: find the first field with an error, note whether focus is
already on its input, count the showing so the alert is a new element, focus the input, and hide one line on a
change. The copies have already drifted: the one-field forms keep a source name (`check` or `server`) and read
the error at render, the two-field and three-field forms keep the errors themselves, and WR-03 is a gap that only
one copy has.
**Failing scenario:** a change of the rule (for example, the fix of WR-03, or "the alert also when focus is on
the submit button") has to be made in four places, and a place that is missed passes every check.
**Fix:** merge now. One hook in the feature, generic over the field names:

```ts
export const useErrorLines = <Field extends string>(
  order: readonly Field[],
  inputs: Readonly<Record<Field, RefObject<HTMLInputElement | null>>>,
) => {
  const [lines, setLines] = useState<ErrorLines<Field>>({ errors: {}, alertField: undefined, count: 0 });

  const show = (errors: Partial<Record<Field, FieldError>>): boolean => {
    const first = order.find((field) => errors[field] !== undefined);
    const input = first === undefined ? null : inputs[first].current;
    const alertField = input !== null && document.activeElement === input ? first : undefined;
    setLines(({ count }) => ({ errors, alertField, count: count + 1 }));
    input?.focus();
    return first !== undefined;
  };

  const hide = (field: Field): void => {
    setLines((last) => ({ ...last, errors: { ...last.errors, [field]: undefined } }));
  };

  const propsOf = (field: Field) => ({ error: lines.errors[field], errorAlertKey: ... });

  return { lines, show, hide };
};
```

The one-field forms call it with one field. It needs WR-06 first, so every form gets the server's errors as a
value.

### WR-06: The outcome `fieldErrors` carries no errors

**Severity:** medium (root of two private workarounds)
**File:** `src/frontend/user-app/src/features/account/use-form-request.ts:83-92` (`outcomeOf`); the workarounds
at `sign-in-screen.tsx:63-91` (`refusedErrors`, `sendKeepingRefusal`) and `sign-up-form.tsx:99-102`, `:167-177`
(`serverErrorsOf`, the `refused` list); the state reads at `email-request-form.tsx:118` and
`reset-password-screen.tsx:140`
**Issue:** `send` answers `{ kind: "fieldErrors" }` with no errors. A caller that needs them in the same tick
cannot read the hook's `fieldErrors`, which is state of the next render. So the sign-in screen wraps the call to
keep its rejection and maps it a second time with `toRequestDisplayState` and `fieldErrorsOfPage`, the sign-up
form catches and rethrows to do the same, and the two one-field forms store a source name and read the state at
render. That is one need solved three ways, and the error is mapped twice per failure.
**Failing scenario:** none today: both mappings give the same errors for a refused request, and the kept
rejection is set before `send` returns. The risk is the next change: the hook maps with the fallback `"failed"`
(`use-form-request.ts:78-81`) and the sign-in screen with none (`sign-in-screen.tsx:64`), so a change of one
mapping that the other misses gives the outcome `fieldErrors` with an empty error list; `show({})` then clears
every line and the form message stays empty.
**Fix:** merge now. Carry the errors in the outcome and delete the workarounds:

```ts
export type FormRequestOutcome<Data> =
  | { readonly kind: "ok"; readonly data: Data }
  | { readonly kind: "fieldErrors"; readonly errors: PageFieldErrors["errors"] }
  | { readonly kind: "problem"; readonly code: ProblemCode }
  | { readonly kind: "failed" };

const outcomeOf = (display: RequestDisplayState, page: AccountPage): FormRequestOutcome<never> => {
  ...
  const { errors } = fieldErrorsOfPage(display, page);
  return Object.keys(errors).length > 0 ? { kind: "fieldErrors", errors } : { kind: "failed" };
};
```

`sendKeepingRefusal`, `refusedErrors`, `serverErrorsOf`, the `refused` list and the `fieldErrors` member of the
hook's result then go.

## Info

### IN-01: `useSessionMessage` repeats `useMessage`

**Severity:** low
**File:** `src/frontend/user-app/src/features/account/account-screen.tsx:83-96` against
`src/frontend/user-app/src/features/account/use-form-request.ts:102-121`; a third partial copy at
`verify-email-screen.tsx:104-119`
**Issue:** both turn a `FormProblem` into the `problem` prop of the form message with the same three lines: the
text by namespace, the alert key, the trace id line through `request.traceId`.
**Fix:** merge now. Export one function from the feature, for example
`useProblemProps(): (problem: FormProblem, alertKey: number) => FormMessageProps["problem"]`, and use it in the
three places. Each caller keeps its own progress text.

### IN-02: Two copies of the waiting "Try again" button in the account feature

**Severity:** low
**File:** `src/frontend/user-app/src/features/account/account-screen.tsx:105-113`;
`src/frontend/user-app/src/features/account/verify-email-screen.tsx:152-162`;
`src/frontend/user-app/src/features/start/start-screen.tsx:138-142`
**Issue:** the account page and the verification page render the same primary button with `aria-disabled` and
the text `request.tryAgain`.
**Fix:** merge the two of the account feature now: move `TryAgainButton` to its own file in the feature and use
it in both. Do not merge the start screen's button yet: it uses `disabled`, which the contract keeps as the Phase
1 behaviour, and a feature may not import another feature. When that behaviour is aligned, the one button belongs
in `shared/ui`.

### IN-03: The `.help` class of the inbox view lives in the sign-up page's style file

**Severity:** low
**File:** `src/frontend/user-app/src/features/account/inbox-view.tsx:134`;
`src/frontend/user-app/src/features/account/sign-up-screen.module.css:1`
**Issue:** the inbox view is shared by the sign-up page and the forgot-password page and takes one class from the
style file of one of them. A change of the sign-up page's styles can change the forgot-password page.
**Fix:** move now, to `account-pages.module.css`, which the view already imports, or to an
`inbox-view.module.css`.

### IN-04: A server field error for a field that is not on the screen is shown wrongly

**Severity:** low (needs a server that refuses an address it accepted a moment before)
**File:** `src/frontend/user-app/src/features/account/inbox-view.tsx:124-128`;
`src/frontend/user-app/src/features/account/sign-in-screen.tsx:143-149`;
`src/frontend/user-app/src/features/account/verify-email-screen.tsx:107` and `:118`;
`src/frontend/user-app/src/features/account/form-texts.ts:150-157`
**Issue:** `pageFields` names the fields of a page, not of the screen part that sends the request. The inbox
view sends with the pages `verify` and `forgot`, which list `email`, and shows no field. A field error on `email`
for "Send the e-mail again" gives the outcome `fieldErrors`, `toFormProblem` returns nothing, and the message goes
from "Sending…" to empty. The contract says such an error shows the `failed` text. On the sign-in page the same
error of the resend request goes through `form.send`, which shows it on the e-mail field and moves focus there,
against "The button stays on the page, with keyboard focus on it". On the verification page the fallback text at
line 118 uses `problem?.alertKey ?? 0`, so the same failure twice is one alert element and is announced once.
**Fix:** let the caller name the fields it shows: `useFormRequest(page, fields = pageFields[page])`, with `[]`
from the inbox view, from `SignInResend` and from the verification request.

### IN-05: "Use another address" brings the form back with the consent box ticked

**Severity:** low
**File:** `src/frontend/user-app/src/features/account/sign-up-screen.tsx:37`
**Issue:** `initialConsent={lastAddress !== undefined}`. The contract says the consent box is "Not ticked at
first" and that the button "brings the form back with the address kept and the password empty". The doc comment
gives a reason ("the documents were accepted and not an address"), and `sign-up-screen.test.tsx:488-500` pins the
tick, so this is a decision of the code that the contract does not hold.
**Failing scenario:** a visitor signs up, presses "Use another address", types another address and a password,
and presses "Create account": the request says the documents were accepted without a tick for this account.
**Fix:** pass `initialConsent={false}`, or record the decision in the design contract and the context.

### IN-06: "Try again" of the account page guards by a render value

**Severity:** low
**File:** `src/frontend/user-app/src/features/account/account-screen.tsx:183-192`
**Issue:** the guard is `isFetching` of the last render. `refetch()` cancels a running request by default, so two
presses in one tick cancel the first request and send a second one. Every other waiting button of the phase
guards by a ref. The test passes because a render happens between its presses.
**Fix:** `void refetch({ cancelRefetch: false })`, which joins the running request and needs no guard.

### IN-07: An opened and unused reset link stays in the browser's history list

**Severity:** low (security; limited by the token's lifetime and single use)
**File:** `src/frontend/user-app/src/features/account/link-fragment.ts:66-70`; the claim at `:52-55`
**Issue:** the replacing move changes the entry of the tab's own history, so the address bar and "Back" are
clean, as the tests prove. The browser's history list has already recorded the address the tab first loaded, with
`#id=…&token=…`. A reset link that was opened and not submitted is a working link in that list until it expires.
A verification link is used on open, so it is not affected.
**Failing scenario:** on a shared computer a user opens the reset link, is called away and closes the tab. The
next user finds the address in the history list and sets a password.
**Fix:** no change of code can remove the first entry. Keep the token's lifetime short on the server, and word
the claim as "no address the address bar or 'Back' shows" in the doc comment and the app docs.

### IN-08: A saved language leaks between component tests

**Severity:** low (test isolation)
**File:** `src/frontend/user-app/tooling/vitest-browser-setup.ts:11-14`;
`src/frontend/user-app/src/shared/i18n/instance.ts:127-134`
**Issue:** every test that reaches a signed-in session makes `adoptLanguage` save `en` to `localStorage`. The
shared `afterEach` resets the mocks and the language and leaves the storage. Seventeen test files clear the
storage themselves; `sign-out.test.tsx`, `session-guards.test.tsx`, `focus-after-move.test.tsx` and
`query-client.test.tsx` do not. `account-language.test.tsx:33-38` has a `beforeEach` whose comment names the
leak.
**Failing scenario:** a new test of "a browser with no saved choice" passes alone and fails after a file that
signed in.
**Fix:** add `window.localStorage.clear()` to the shared `afterEach` and drop the seventeen private clean-ups.

### IN-09: A "second press sends nothing" check reads the request list with no wait

**Severity:** low (a check that can pass when the code is wrong)
**File:** `src/frontend/user-app/src/app/sign-out.test.tsx:133-137`
**Issue:** after the second press and Enter the test reads `sentAccountRequests()` at once. A request is in that
list only after it went through the service worker, so a second sign-out request sent by Enter would not be in
the list yet. The shared screen cases wait `arrivalMs` before the same check
(`src/features/account/screen-cases.tsx:220-226`).
**Fix:** wait as the screen cases do, or count the calls of a `fetch` spy, as `account-screen.test.tsx:122-132`
does, which needs no wait.

### IN-10: Test-only helper files count as product code in the coverage thresholds

**Severity:** low
**File:** `src/frontend/user-app/vitest.config.ts:8-9`; `src/frontend/user-app/tsconfig.app.json` (the two
excludes by file name)
**Issue:** `screen-harness.tsx` and `screen-cases.tsx` are "For component tests only" and are named in two
tsconfig lists by hand, because their names do not match `*.test.*`. The coverage excludes only `*.test.*`, so
their lines, which every test run covers, raise the numbers the 90 and 80 percent thresholds are checked
against. The same holds for the mock files of `src/api`.
**Fix:** give test-only files one name pattern, for example `*.test-kit.tsx`, and use it in both tsconfig files
and in the coverage excludes; record the exclude as an exemption row.

### IN-11: Generality without instantiation — the `values` prop of `RichText`

**Severity:** low
**File:** `src/frontend/user-app/src/shared/i18n/rich-text.tsx:71-72` and `:101`
**Category:** necessity
**Issue:** no product code passes `values`: the three uses (`sign-in-screen.tsx:220`, `sign-up-form.tsx:190` and
`:205`) pass marks only, and the one text with a placeholder, the inbox text, is read with `t`. Only
`rich-text.test.tsx` passes it. This rests on the call sites of today, so it is a judgment.
**Fix:** remove the prop and its two tests, or keep it and say in the doc comment that no screen uses it yet.

## The known private copies: merge now or not

| Copy | Verdict | Finding |
|------|---------|---------|
| `useFieldLine` in `email-request-form.tsx` against the reset form's own line | Merge now, together with the two multi-field copies | WR-05 |
| `sendKeepingRefusal` and `refusedErrors` in `sign-in-screen.tsx` | Merge now, by carrying the errors in the outcome; the sign-up form's copy goes with it | WR-06 |
| `useSessionMessage` in `account-screen.tsx` | Merge now into one helper with `useMessage` | IN-01 |
| "Try again" on the account page and the verification page | Merge now inside the account feature | IN-02 |
| "Try again" on the start screen | Not now: it keeps `disabled` by the contract and sits in another feature | IN-02 |
| `.help` of the inbox view in `sign-up-screen.module.css` | Move now | IN-03 |

## What the tests prove and what they do not

Proved well: the return address list against the router; the `X-RC-Request` header on both kinds of call; one
request per call and no retry; the mutation cache after a page leaves; the fragment's removal with a replacing
move; the 401 rule and its "asks nothing" cases with a fixed wait; sign-out in all its endings; the session
cookie's attributes and lifetime, the storage with no token, and the guards with "Back", in a real browser.

Not proved:

- The consent alert when focus is already on the box (WR-03).
- What the sign-in page shows when the session request after an accepted sign-in fails (WR-02).
- A link that arrives on a page that is already open; the browser tests avoid the case by design (WR-04).
- A server field error on a resend request (IN-04).

Weak: `focus-after-move.test.tsx:64-74` (WR-01) and `sign-out.test.tsx:133-137` (IN-09). No test was found that
can never fail.

## Checks run

- `git diff --name-only fa36a86… HEAD -- src/frontend`: 138 files in scope after the exclusions.
- `pnpm exec vitest run --project component src/app/focus-after-move.test.tsx`: once alone, 8 of 8 passed; eight
  more runs in sequence, the first five under a CPU load of 24 busy threads on a 16-core machine, 8 of 8 passed
  each time.
- Read in `node_modules`: the router's `Transitioner`, `Matches`, `Navigate` and `load-client`, the query
  client's `query`, and the escaping of values in `Trans`.

---

_Reviewed: 2026-12-31T18:33:25Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_
