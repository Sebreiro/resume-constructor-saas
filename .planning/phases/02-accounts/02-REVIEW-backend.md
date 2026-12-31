---
phase: 02-accounts
scope: backend
reviewed: 2026-12-31T18:30:00Z
depth: deep
diff_base: fa36a8653bcb0a17c012da647154452432472292
files_in_scope: 190
findings:
  critical: 0
  high: 1
  medium: 6
  low: 8
  total: 15
status: issues_found
---

# Phase 2 (accounts): backend code review

## Summary

| Severity | Count | Findings |
|----------|-------|----------|
| Critical | 0 | none |
| High | 1 | H1 sign-in tells a locked account from an unknown address |
| Medium | 6 | M1 limiter runs before the header check; M2 answer time differs for a known address; M3 the first signer's password survives a later sign-up; M4 limits are keyed by the full IPv6 address; M5 link routes take no limit and no request size is capped; M6 key ring is stored unencrypted with no start refusal |
| Low | 8 | L1 unique-index races answer 500 on PostgreSQL; L2 the worker sends at most 20 rows per pass; L3 the "narrow" catch still wraps account-store reads; L4 language change answers 500 on a concurrent write; L5 no longer-window cap on e-mails to one account; L6 public address may be `http` outside Development; L7 region language codes fall back to English; L8 process-static dummy hash and mixed clocks in the lockout answer |

Scope: the 190 files under `src/backend` changed since `fa36a86`, without generated migrations, lock files and
Markdown. All product code of the changed projects was read in full, except the plain contract types (DTOs, enums,
route constants), which were skimmed. The integration tests were read to judge what they prove; four classes were
not read and are named in [Tests](#tests-what-is-and-is-not-proved).

How each finding was checked:

- **Run against the real host** (Release build of `ResumeConstructor.Core.CompositionRoot`, Development
  environment, a scratch database and mail folder outside the repository, two client addresses `127.0.0.1` and
  `::1`): H1, M1 and the figures of M2.
- **Read from the code only, not run**: everything else. Where a scenario depends on PostgreSQL or on a non-default
  setting it says so.
- The solution was not built as a whole and no test class was run. The host project built with 0 warnings and
  0 errors.

Paths below are relative to `src/backend/resume-constructor-core/`.

---

## High

### H1: Sign-in tells a locked account from an unknown address

**Files:** `ResumeConstructor.Core.DAL/Accounts/AccountSignInStore.cs:57-60`,
`ResumeConstructor.Core.API/Account/SignInEndpoint.cs:104,111-117`,
`ResumeConstructor.Core.API/Protection/RateLimitOptionsValidator.cs:32-35`

**What is wrong.** A locked account is answered 429 `RateLimited` with `Retry-After` set to the rest of the lockout,
and the password is not hashed on that path. An address without an account is answered 401 `InvalidCredentials`
after one hash. The design relies on the per-client sign-in limit to hide this ("a locked account is answered like
a request over the limit of the client"), and the validator enforces that the sign-in window, less one segment,
outlasts the lockout. That only hides the lockout from one client address in one burst. The lockout is a property
of the account; the limit is a property of the client address.

**Failing scenario, run with the default settings.** Client A (`127.0.0.1`) sent five wrong passwords for an
existing address; all five answered 401. Client B (`::1`) then sent one sign-in for each address:

| Request from client B | Answer |
|---|---|
| Existing, now locked address | `429`, `Retry-After: 278` |
| Address without an account | `401` |

Client B had used none of its permits, so the 429 can only mean the account exists. For comparison, the limiter's
own 429 (client A's sixth call) carried `Retry-After: 600`, so the two 429 answers are also distinguishable by the
header value.

Two more ways to the same result, from reading the code:

- One client address: four wrong tries, wait for the permits to return (the failed-attempt count of the account
  does not expire), one more wrong try locks the account, and the next try answers 429 with a `Retry-After` of at
  most 300 against 401 for an unknown address.
- Any host where `RateLimits:SignIn:PermitLimit` is greater than `Account:LockoutMaxFailedAttempts`. The validator
  compares the window with the lockout duration but never the permit limit with the attempt count, so such a host
  starts and leaks to a single client at once. The test hosts are configured exactly this way (permit limit
  100000), and `SignInTests.PostSignIn_LockedAccount_Returns429RateLimitedWithRetryAfter` asserts the leaking
  answer.

The same mechanism lets anybody keep a known account locked with five requests every five minutes.

**Fix.**

1. Answer a locked account exactly as a wrong password: 401 `InvalidCredentials`, after the same single hash, with
   no `Retry-After`. Keep refusing the sign-in while locked even when the password is right.
2. If a visible "try later" answer is wanted, key a second limiter on the normalised submitted address rather than
   on the stored account, so an unknown address gets the same answer after the same number of tries.
3. Add the validator rule `SignIn.PermitLimit <= LockoutMaxFailedAttempts` only if the present design is kept; with
   fix 1 it is not needed.
4. Add tests with two client addresses and with a split burst, and compare header values, not only header names.

---

## Medium

### M1: The rate limiter runs before the request header check, so another site can use up a visitor's permits

**File:** `ResumeConstructor.Core.API/ApiRegistration.cs:106-107`

**What is wrong.** `UseRateLimiter` stands before `RequestHeaderMiddleware`. A request without `X-RC-Request` takes
a permit of the route's policy and is then refused 400.

**Failing scenario, run.** From one client address: two `POST /api/account/sign-in` with no header, no body and no
`Content-Type` answered 400, the third answered 429, and a correct sign-in with the header then answered 429 with
`Retry-After: 600`. On `forgot-password`, five such requests answered 400 and the next real request answered 429.

A page on any other site can send exactly this request from a visitor's browser (a `POST` with no body in
`no-cors` mode needs no preflight). Five requests per route lock the visitor's address out of sign-in, sign-up,
forgot-password and resend for ten minutes, and a page that repeats it keeps them out.

One detail limits the shapes that work: a body with `Content-Type: text/plain` or a form type is routed to the
415 answer, which has no policy, and took no permit in the run. An empty body does.

**Fix.** Move `app.UseMiddleware<RequestHeaderMiddleware>()` above `app.UseRateLimiter()`, still after
`UseHttpLogging` so `RequestHeaderTests.PostSignUp_WithoutTheHeader_WritesTheRequestLogLine` keeps passing. Add a
test that headerless requests leave the permits untouched.

### M2: The answer takes measurably longer for a known address

**Files:** `ResumeConstructor.Core.Application/Account/PasswordResetService.cs:51-74`,
`ResumeConstructor.Core.Application/Account/EmailVerificationService.cs:65-88`,
`ResumeConstructor.Core.DAL/Accounts/AccountSignInStore.cs:62-81`

**What is wrong.** The hash work is equal for known and unknown addresses, and the tests prove that. The database
work is not: a known address costs one committed write (queue row and mail stamp, or the failed-attempt count), an
unknown address costs one read.

**Measured**, time to first byte on loopback, median of each run:

| Route | Unknown address | Known address |
|---|---|---|
| `forgot-password` (2 runs of 40) | 2.09 ms, 1.67 ms | 4.15 ms, 3.72 ms |
| `sign-in`, wrong password (2 runs of 25) | 114.3 ms, 114.8 ms | 116.7 ms, 116.9 ms |

The quartiles of the two columns do not overlap in any run. On `forgot-password` the known address takes about
twice as long.

Conditions, which bound what this shows: one machine, SQLite, limits raised by settings so the requests were not
refused, `Account:MailInterval` zero so every known request queued an e-mail, and the lockout threshold raised so
every known sign-in recorded a failed attempt. Not measured: the path inside the mail interval, `resend-verification`
for a known address, and any measurement over a network. Sign-up showed no difference in five pairs, which is too
few to conclude anything.

**Why it matters.** A difference of about 2 ms can be averaged out of network noise with repeated samples. The
per-client limit of five per ten minutes is what stands in the way, and M4 removes it for IPv6 clients.

**Fix.** Take the address-dependent work off the answer path for `forgot-password` and `resend-verification`:
answer 204 after validation and do the lookup and queueing afterwards (an in-process hand-over to the worker, or
`Response.OnCompleted`). For sign-in, record the failed attempt after the answer is written, or accept the residue
and record that acceptance in the phase's decisions. A timing test in CI would be flaky; a test that counts
database commands per path is the stable proof.

### M3: An account made by somebody else keeps that person's password after the owner signs up and verifies

**File:** `ResumeConstructor.Core.Application/Account/SignUpService.cs:153-166`

**What is wrong.** A sign-up for an address that already has an unverified account sends the verification e-mail
again and keeps the stored password hash.
`SignUpKnownAddressTests.PostSignUp_KnownAddressWithAnotherPassword_DoesNotChangeTheStoredHash` fixes this
behaviour.

**Failing scenario.** An attacker signs up `victim@example.test` with password Pa. Later the owner signs up with
password Pv, gets 204 and the verification e-mail, and follows the link. The account is now verified and its
password is Pa. The attacker signs in; the owner cannot, and has no reason to suspect why until a reset. The
verification e-mail does not say that the account was made earlier by somebody else.

This follows the phase's decision for a known address, so it is a design defect, not a coding slip. It gets worse
in any later version that links another sign-in method to an account by its verified address.

**Fix.** One of:

- Bind verification to the password: the verify request carries the password and the account is verified only when
  it matches; otherwise the page offers a reset.
- For an unverified account, let the later sign-up replace the hash and renew the security stamp, so the last
  signer who can read the mailbox owns the account. The first signer's link stops working with the stamp change.

Either way, cover it with a test that signs up twice with different passwords, verifies, and asserts which
password signs in.

### M4: Limits are keyed by the full client address, so one IPv6 network has unlimited permits

**File:** `ResumeConstructor.Core.API/Protection/ClientAddressLimitPolicy.cs:54-62`

**What is wrong.** The partition key is the whole remote address. Every IPv6 address is its own partition, and an
ordinary subscriber holds a /64.

**Failing scenario.** A client that rotates its source address inside its own /64 gets a fresh five permits each
time on sign-in, sign-up, forgot-password and resend. The lockout still limits guesses per account, but password
spraying across accounts, sign-up floods, and the sampling that M2 needs are unlimited.

**Fix.** For an IPv6 address that is not IPv4-mapped, use the first 64 bits as the key. Add a test with two
addresses of one /64 sharing a partition and two addresses of different /64 networks not sharing one.

Related, not a defect today: the key is `Connection.RemoteIpAddress` and no forwarded-header handling exists. Behind
a reverse proxy every client would share one partition. Whoever adds the proxy must add forwarded headers with a
known-proxy list, and that should be written where the deployment is planned.

### M5: The link routes take no limit policy and no request size is capped

**Files:** `ResumeConstructor.Core.API/Account/VerifyEmailEndpoint.cs:37-41`,
`ResumeConstructor.Core.API/Account/ResetPasswordEndpoint.cs:41-45`,
`ResumeConstructor.Core.Application/Account/SignInService.cs:28-40`,
`ResumeConstructor.Core.DAL/Accounts/LinkToken.cs`

**What is wrong.** Two things.

1. `src/backend/docs/code-architecture.md` says a route that "checks a secret, such as a password or the token of
   a link, takes a limit policy" and calls it a review item. `verify-email` and `reset-password` take none. The API
   project's README says they take none "because a token cannot be guessed". The two docs contradict each other,
   and the code follows the README.
2. No request body limit is set anywhere in the backend (no match for a body size setting in the sources or
   settings), so Kestrel's default of about 30 MB applies. The token is decoded from base64url without a length
   cap, and sign-in accepts an address and a password of any length; only sign-up bounds them.

**Failing scenario.** An unauthenticated client posts 30 MB bodies to `verify-email` in a loop. Each is read, parsed
into a string and decoded into a second buffer, with no limit on how often. The practical risk is memory pressure
on a small host, not a break-in: guessing a token is not feasible and that part of the README's reasoning holds.

**Fix.** Decide which doc is right and make the other agree. Independently: cap the request body for the account
routes at a few kilobytes, refuse a token longer than a fixed bound as `LinkInvalid` before decoding, and refuse an
over-long address or password at sign-in as `InvalidCredentials`.

### M6: The key ring is stored unencrypted in the product database and nothing stops a non-Development host

**File:** `ResumeConstructor.Core.DAL/DalRegistration.cs:99-104`

**What is wrong.** `PersistKeysToDbContext` is used with no key encryption. Record 0005 defers encryption to
Phase 33. Until then a host outside Development starts without complaint, unlike the session cookie
(`SessionOptionsValidator.cs:30`) and the mail adapter, which both refuse to start.

**Failing scenario.** Somebody obtains a copy of the database (a backup, a file left on a disk). It holds the
keys, every account id and every security stamp. With those, a session cookie for any account and a reset token
for any account can be made offline. Record 0006's statement that a copy of the database "gives nobody a link" is
therefore not true while the keys lie beside the data.

**Fix.** Add a start refusal outside Development until key encryption is configured, in the same style as the
cookie rule, and correct the sentence in record 0006 or qualify it with the key-ring condition.

---

## Low

### L1: Unique-index races answer 500 once the database stops serialising writers

**Files:** `ResumeConstructor.Core.DAL/Accounts/AccountStore.cs:59-75`,
`ResumeConstructor.Core.DAL/Accounts/AccountMailQueue.cs:111-121`

Two sign-ups of one new address, and two first e-mails of one kind for one account, are safe today only because
SQLite's write transaction lets one writer in at a time. Neither place handles `DbUpdateException` for a unique
violation. On PostgreSQL (Phase 33) the loser of the race gets a 500. For `forgot-password` that is also an
enumeration signal under concurrency: 500 for a known address, 204 for an unknown one.
`AccountStoreTests.CreateAsync_SameNewAddressTwiceAtOnce_MakesOneAccount` proves the SQLite case only.

**Fix.** Catch the unique violation in both places and treat it as "already there". Record the gap in the list
record 0003 keeps for the move to PostgreSQL.

### L2: The worker sends at most 20 rows per pass, then waits

**File:** `ResumeConstructor.Core.Application/Mail/OutboxSender.cs:60-76`

A pass takes up to `RowsInOnePass` rows and ends. The worker then waits for a signal or `Mail:PollInterval`. Several
signals during a pass collapse into one. A backlog of 200 rows with no new sign-ups drains at 20 rows per 5 s.

**Fix.** Repeat the pass while it found `RowsInOnePass` rows.

### L3: The "narrow" catch still counts account-store failures as failed sends

**File:** `ResumeConstructor.Core.Application/Mail/OutboxSender.cs:97-121`

`SendAsync` composes inside the `try`, and composing reads the account and creates the token through the account
store. A database failure there is logged as a failed try, uses up an attempt and can park the row, although no
send was tried. See [Deviations](#deviations-the-builders-took).

**Fix.** Compose before the `try`, so only `_mailSender.SendAsync` stands inside it. No test covers a store
failure during compose; add one.

### L4: A language change answers 500 when another write to the account lands first

**File:** `ResumeConstructor.Core.DAL/Accounts/AccountStore.cs:119-125`

Any refusal of the update, including the ordinary concurrency failure, is thrown as `InvalidOperationException`.
Scenario: the user changes the language while a wrong sign-in for the same account records a failed attempt.

**Fix.** On a concurrency failure, reload and retry a bounded number of times, as `AccountSignInStore` and
`AccountLinkStore` already do.

### L5: Nothing caps the e-mails to one account over a longer window

**Files:** `ResumeConstructor.Core.DAL/Accounts/AccountMailQueue.cs:52-84`, `appsettings.json` (`Account:MailInterval`)

The only per-account bound is one e-mail per kind per minute. With three kinds and the per-client limits, one
client address can cause about 15 e-mails to one mailbox in ten minutes, and M4 removes the per-client part. It
follows the phase's decision and harms nobody while the mail adapter writes files.

**Fix.** Before real sending (Phase 34), add a per-account cap over an hour or a day.

### L6: The public address may be `http` in any environment

**File:** `ResumeConstructor.Core.Application/Mail/PublicAddressOptionsValidator.cs:44-45`

Links in e-mails are built from `App:PublicAddress`. A host outside Development with an `http` address sends reset
links that open over plain HTTP. The token is in the fragment and is not sent to the server, but the page that
reads it can be replaced on the way.

**Fix.** Refuse a non-`https` address outside Development, like the cookie rule.

### L7: A region language code gets English text

**File:** `ResumeConstructor.Core.Application/Mail/MailTexts.cs:110-114`

The language rule accepts a code with a region part. An account with `es-419` has no text file of that name and
gets the English e-mail, although `es` exists.

**Fix.** Before falling back to `en`, try the part before the hyphen.

### L8: Process-static dummy hash, and two clocks in the lockout answer

**File:** `ResumeConstructor.Core.DAL/Accounts/AccountSignInStore.cs:119,159-168`

The hash used for an unknown address is static and made once per process, while the iteration count is a per-host
setting. Two hosts in one process with different counts (the test process) share one dummy hash, so the "equal
hash work" tests could pass or fail for the wrong reason if a test ever varies the count. Separately, the lockout
end is written from the system clock and the remaining time is computed with the injected clock; under a test
clock the `Retry-After` value is meaningless. Production is unaffected by either. The second point disappears with fix 1 of H1, which removes the
`Retry-After` value.

**Fix.** Hold the dummy hash in a singleton made from the options.

---

## Deviations the builders took

| Deviation | Verdict |
|---|---|
| Sign-in verifies with the password hasher directly | **Sound.** Identity's own check would renew the security stamp on a rehash and end other sessions. The rehash path here stores the new hash and keeps the stamp, and the failed-attempt count is reset on success. |
| The reset is one write, with the hash computed outside the transaction | **Sound.** The write uses optimistic concurrency; on a concurrency failure the account is reloaded and the token is judged again, so the second of two uses of one token is refused. The stamp change makes the token single use and ends other sessions. |
| A sign-in whose session re-read fails still reports success | **Not backend code.** The phase summaries place it in the web app's session query. Seen from the backend it is consistent: the 204 sets the cookie and `GET /api/account/session` remains the source of truth. |
| The catch in the outbox sender is narrowed so store failures end the pass with a warning | **Partly true.** It holds for the queue store (take, reschedule, park, delete). It does not hold for the account store, which is called inside the catch during compose. See L3. |
| The verification account id is accepted only as a hyphenated GUID | **Sound.** That is the only shape the link builder writes; every other shape answers `LinkInvalid` like a wrong token, and no parser quirk is exposed. |

---

## Areas that are sound

- **Tokens.** No token is stored or logged. A queue row holds the account id, the kind and the language; the link
  and the token are made at send time. Links carry the token in the fragment and are built only from the
  configured public address, so no request header can redirect them. Reset and verification use separate providers
  and purposes with their own lifetimes. A replayed verification link changes nothing.
- **Session.** Each sign-in issues a fresh ticket, so there is no fixation. The cookie is HttpOnly, SameSite=Lax,
  path `/`. A host outside Development refuses to start unless the cookie is always Secure. A stale stamp ends the
  session within the documented check interval and the stale cookie is deleted. 401 and 403 are answered as
  problem bodies with no redirect, and no return-address parameter is read, so there is no open redirect.
- **Request header check.** The path match is case-insensitive, the value must be exact, there is no exemption
  for any changing method under `/api`, and no CORS policy exists that would let another site send the header.
  The defect is only its position after the limiter (M1).
- **Queue mechanics.** Two workers cannot both take one row (conditional update on the pending state); a taken row
  returns after the take time-out; the retry delay and the parking count are right; delivery is at least once and
  the docs say so. The signal cannot lose a wake-up that matters.
- **Sign-up transaction.** Account, consents, first queue row and mail stamp commit together or not at all.
- **Error answers.** All go through `ProblemResults` with a `code`; validation answers carry field errors.
  Request strings cannot be null because the JSON contract respects nullable annotations.
- **Logs.** Account logs hold ids and kinds, and a failure is logged by its type, not its text. No address,
  password or token was found in any log call.
- **Repository rules.** No Identity or EF Core type is named above DAL. Time comes from the injected clock
  everywhere except Identity's lockout (L8). The only suppressions are the three recorded ones in
  `OutboxWorker.cs`.

---

## Tests: what is and is not proved

Read in full or in the relevant parts: `SignInTests`, `RateLimitTests`, `RequestHeaderTests`,
`ForgotPasswordTests` (first half), `SessionLifetimeTests` (parts), `SecretLogTests`, `SignUpKnownAddressTests`,
and the cited parts of `AccountStoreTests`, `AccountSignInStoreTests`, `AccountLinkStoreTests`, `OutboxStoreTests`
and `OutboxWorkerTests`. **Not read:** `SessionStampTests`, `ResetPasswordTests`, `OutboxRetryTests`,
`SessionStartupTests`; nothing is claimed about them.

No test was found that cannot fail. These prove less than their names or the docs say:

- `SignInTests.PostSignIn_FiveWrongPasswordsInARow_LimitsTheClientForEveryAddressUntilTheLockoutEnded` proves the
  lockout is hidden from one client in one burst. The docs read it as "the answer does not tell the two apart",
  which H1 disproves. It compares header names, not values.
- `SignInTests.PostSignIn_LockedAccount_Returns429RateLimitedWithRetryAfter` asserts the answer that leaks.
- The "answer alike" tests (`ForgotPasswordTests.PostForgot_KnownAndUnknownAddress_AnswerAlike` and its siblings)
  compare status, body and header names. They cannot see M2, and the hash-count tests prove hash parity only.
- `RequestHeaderTests` proves the refusal and never checks that a refused request leaves the permits alone (M1).
- `RateLimitTests` uses one client address per test; nothing covers IPv6 grouping (M4).
- `SecretLogTests` is thorough for the paths it walks, which are the successful ones. Refusal paths (a second
  sign-up of one address, an invalid link, a locked account) are not walked.
- `AccountStoreTests.CreateAsync_SameNewAddressTwiceAtOnce_MakesOneAccount` holds on SQLite only (L1).
- No test covers a failure of the account store during compose (L3).
- `SignUpKnownAddressTests.PostSignUp_KnownAddressWithAnotherPassword_DoesNotChangeTheStoredHash` fixes the
  behaviour M3 describes; it must change with the fix.

Test hosts raise every permit limit to 100000, set the mail interval to zero and lower the hash iterations. That
is reasonable for speed, and it means the default settings together are exercised only where a test sets them
back.
