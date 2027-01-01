---
phase: 03-google-sign-in
half: backend
reviewed: 2027-01-01
head: 2e45245
status: issues_found
counts: { critical: 1, warning: 4, info: 6 }
---

# Phase 3, backend half: code review

Scope: `git diff main...2e45245 -- src/backend`. The product files were read whole, the tests far enough to judge
what they prove. Nothing was built or run, so every finding comes from reading the code. What could not be proved
that way is marked.

Paths are relative to `src/backend/resume-constructor-core/`. The prefix `ResumeConstructor.Core.` of a project is
left out.

## Critical

### CR-01: A session that a password reset should have ended can keep the account for good

**Files:** `API/Session/SessionCookieEvents.cs:51`, `API/Account/GoogleStartEndpoint.cs:118-134`,
`API/Account/GoogleCallbackEndpoint.cs:228-245`, `API/Account/SetPasswordEndpoint.cs:79-94`,
`API/Account/RemovePasswordEndpoint.cs:68-82`, `API/Account/GoogleUnlinkEndpoint.cs:69-83`,
`DAL/Accounts/AccountLoginStore.cs:339-384`

**Confirmed.** `ValidatePrincipal` accepts a cookie younger than `Session:StampCheckInterval` (five minutes)
without reading the account. The routes that change a way in read only the account id from the principal. The stamp
of the session is never compared with the stored one: not in the endpoint, not in the use case and not in
`ChangeAsync`. A change that is made then answers with a new cookie that holds the new stamp, valid for 30 days and
renewed by use.

**What goes wrong:**

1. Somebody holds a copy of a session of a password account. Its cookie was checked less than five minutes ago.
2. The owner notices and resets the password. The stamp changes, and the product says every session ends.
3. Inside the window the other person calls `google/start` with the purpose `Connect`, signs in with a Google
   account of their own, and the callback links it.
4. `AddLoginAsync` renews the stamp, and the callback gives that browser a fresh session. The session the owner
   opened after the reset is now the outdated one.
5. The other person calls `remove-password`, which passes because the account has a Google link. The owner's new
   password is gone. The account now opens through the other person's Google account at any later time.

For an account that has only Google, the owner's reset sets a password. The outdated session can then remove that
password, set one of its own with `set-password`, and disconnect the owner's Google account.

**Every route the outdated session reaches:**

| Route | Effect inside the window | New session |
|-------|--------------------------|-------------|
| `POST google/start` with `Connect` | Starts the connect | No |
| `GET google/callback` of a connect | Stores the link | Yes |
| `POST set-password` | Stores a password | Yes |
| `POST remove-password` | Removes the password | Yes |
| `POST google/unlink` | Removes the link | Yes |
| `PUT language` (Phase 2) | Changes the language of the account | No |
| `GET session` (Phase 2), `GET sign-in-methods` | Reads the address and the ways in | No |

No route of Phase 2 turns an outdated session into a fresh one. `sign-in` issues a cookie only after a right
password, `reset-password` deletes it, the renewal in `ValidatePrincipal` follows a stamp comparison, and the
sliding renewal (after 15 days) is never reached before a stamp check with the shipped settings.

**Smallest fix:** compare the stamps where the change is stored, so that no reset can slip in between.

1. Add a method beside `SessionAuthentication.TryGetAccountId` that also reads the stamp claim. Pass the stamp
   through `ISignInMethodsService` (the three changes) and `IGoogleConnectService.ConnectAsync` to the four change
   methods of `IAccountLoginStore`.
2. In `AccountLoginStore` compare the given stamp with `account.SecurityStamp` in each try, after the try was judged
   and right before its write. When they differ, store nothing and answer a new outcome `SessionOutdated`. The write
   is bound to the version of the row that was read, so a reset that commits in between makes the try repeat and
   then fail the comparison. This also covers the seconds the callback waits for the provider.
3. Map `SessionOutdated` to the answer of a missing account: `401` and the end of the session for the three
   `POST` routes, and `failed` for the callback with no new cookie.
4. In `GoogleStartEndpoint`, for a connect, ask `ISessionService.IsStampCurrentAsync` before `CheckAsync` and end the
   session when it says no.

A comparison at the callback before the code is redeemed is not enough by itself, because the redemption can take up
to ten seconds. Judging first and comparing second keeps `409 LastSignInMethod` for two changes that one browser
sends at once.

`PUT language` can take the same comparison. It gives no lasting access, so it is not part of the smallest fix.

**Tests to add:** one per row of the table that changes a way in. Sign two browsers in, reset the password, and send
the change from the outdated browser inside the interval. Assert the refusal, unchanged rows, an unchanged stamp and
no new session cookie. Add one with the reset between the start and the callback of a connect. No present test
covers this: `WayInStampTests` and `Callback_Connect_IssuesTheCookieAgainAndEndsEveryOtherSession` only read
`GET session` inside the window.

**Tests that need a change:** some tests change the ways in through the port behind an open session, which makes that
session outdated. `RemovePasswordAndUnlink_AtTheSameTime_LeaveOneWayIn` and `PostUnlink_Done_QueuesNoMail` do so, and
both must sign in again after `GiveBothWaysAsync`.

## Warning

### WR-01: A level rule under a named log provider writes the code and the state value of every callback

**File:** `CompositionRoot/Hosting/HostLogging.cs:30-40`

**Confirmed by reading; not run.** `AddRequestLineFloor` adds one rule without a provider name. When the logging
framework chooses a rule, one that names the provider wins over every rule that names none, whatever their
categories are. So `Logging__Console__LogLevel__Default=Debug` (also `Information` or `Trace`) turns on "Request
starting" and "Request finished" for the console, with the query of each callback. The host document names this as
the limit of the floor, and the test on the settings files cannot see an environment variable. An operator who raises
the console level to look at a fault therefore breaks the decision that no code and no state value is logged.

The harm is bounded: a code works once, and only with the client secret and the PKCE verifier of the flow cookie.

**Smallest safe fix:** a floor for every provider that a rule names. It runs after the configuration, also when the
configuration is read again:

```csharp
internal static ILoggingBuilder AddRequestLineFloor(this ILoggingBuilder logging)
{
    logging.Services.PostConfigure<LoggerFilterOptions>(configureOptions: AddTheFloor);
    return logging;
}

private static void AddTheFloor(LoggerFilterOptions options)
{
    string?[] providers =
    [
        null,
        .. options.Rules
                .Select(selector: rule => rule.ProviderName)
                .Where(predicate: name => name is not null)
                .Distinct(comparer: StringComparer.Ordinal),
    ];
    foreach (string? provider in providers)
    {
        options.Rules.Add(item: new LoggerFilterRule(
                providerName: provider,
                categoryName: OnlyTheRequestLineCategory,
                logLevel: LogLevel.Warning,
                filter: null));
    }
}
```

Among the rules of one provider the longest category wins, and then the last one, so the floor wins there for the
same reason it wins today. A refusal to start is the worse choice: it forbids a useful level rule for every other
category, and it does not see a rule that is added while the host runs.

**Test:** extend `Host_RequestLineCategorySetToTheLowestLevel_WritesNoLineOfThatCategoryBelowWarning` with a rule
under the full type name of `EveryLogEntry`, for `Default` and for the category. Then take the limit out of the host
document and the comment.

### WR-02: While no provider configuration was ever loaded, starts of a sign-in queue up and each one loads again

**File:** `Integration.Google/ProviderConfigurationCache.cs:94-111, 122-131, 150-157`

**Confirmed.** `ReloadAsync` keeps the time of a failed try only when an older configuration is kept. With none kept,
`IsFresh` is always false, so the wait of thirty seconds never applies.

It is worse than one call per start, because loads run one at a time:

1. The host starts while the provider accepts connections and does not answer.
2. Ten visitors press "Continue with Google". The first load ends at the client's timeout of ten seconds.
3. Each waiting request then enters the gate, finds nothing kept and makes a load of its own. The tenth visitor waits
   about 100 seconds for the `503`.
4. New starts make the queue longer. The limit of 20 starts counts per client address, so it does not bound the queue
   over many visitors. Each load writes one warning 6000.

**Smallest fix:** keep the failed try too. Let `Kept.Configuration` be nullable, and in the `catch` always store a
`Kept` with `triedAt` now, with `loadedAt` as `DateTimeOffset.MinValue` when nothing was ever loaded. `IsLoaded`
becomes `_kept?.Configuration is not null`. Inside the thirty seconds `GetAsync` answers nothing at once, and the
route answers `503`. If thirty seconds feel long after a short fault at the start, use a shorter constant for this
case.

`StartAsync_DiscoveryUnavailableFromTheStart_ReturnsNullAndRecoversLater` moves the clock by 31 seconds, so it should
stay green. Add a test that several starts inside the wait make one load.

### WR-03: An unhandled error in the callback shows the visitor a JSON problem body

**File:** `API/Account/GoogleCallbackEndpoint.cs:85-134`

The decision, record 0007 and the API document all say that the callback never answers with a problem body and that
every answer is a redirect. The handler catches nothing. The adapter turns its own failures into an outcome, but what
runs after it can throw: a database that is locked or full, `AddLoginAsync` after five beaten tries
(`InvalidOperationException`), or a failed read of the key ring. The exception handler then answers `500` with
`application/problem+json`, and a browser that came from Google shows that text on a page with no way on. No test
covers it.

**Smallest fix:** wrap the work after `TakeFlow` in a `try`. In
`catch (Exception exception) when (!cancellationToken.IsCancellationRequested)` log one error with the type of the
exception and return `Ended(..., code: GoogleResultCodes.Failed)`. An error can come after the change was stored. The
page then says "failed" and the account page reads the ways in again, which is acceptable.

Add a test with a login store that throws, for a sign-in and for a connect.

### WR-04: The tests of the settings files read the environment variables of the machine

**Files:** `IntegrationTests/Hosting/HostSettingsTests.cs:39, 85, 343-351`,
`IntegrationTests/Persistence/DatabaseStartupTests.cs:199`

**Confirmed.** `SettingsOf` returns the configuration of `WebApplication.CreateBuilder`, which holds every environment
variable of the process above the two settings files. The root README tells a developer to set `Google__ClientId`,
`Google__ClientSecret` or `Google__Authority` as environment variables. On such a machine:

- `CreateBuilder_Production_HasNoDefaultForTheLocalOnlySettings` fails on `Google:ClientId`, and its failure text
  holds the value it found: the client id, or the client secret when only the secret is set. So a real secret can
  end in a test report.
- `CreateBuilder_Development_NamesTheLocalValues` fails for the same variables and for `Google__Authority`, and its
  failure text holds the first value that differs.
- `CreateBuilder_Production_NamesGoogleAsTheProvider`, the three `CreateBuilder_AnyEnvironment_` tests and
  `CreateBuilder_Development_NamesTheLocalDatabaseFile` have the same weakness for their own keys.

User secrets do not take part. The builder looks for them in the entry assembly, which is the test project, and that
project declares no id.

**Smallest fix:** remove the environment variables in `SettingsOf` before it returns. The test names stay true:

```csharp
foreach (EnvironmentVariablesConfigurationSource source in
        builder.Configuration.Sources.OfType<EnvironmentVariablesConfigurationSource>().ToArray())
{
    _ = builder.Configuration.Sources.Remove(item: source);
}
```

Do the same in `DatabaseStartupTests`. The class comment already says that the settings are read "from the files of
the host project", which is true only after this change.

## Info

### IN-01: The secrecy tests of three classes use a weaker log capture than the shared one

**Files:** `IntegrationTests/Google/GoogleConnectTests.cs:939`, `GoogleSignInFlowTests.cs:428`,
`GoogleStartTests.cs:787`

A comparison of the private members found 102 groups of equal members in the test project, about 1,680 repeated
lines. Most of it is from Phase 2. This phase adds these groups:

| Helper | Where |
|--------|-------|
| `EveryLogLine` (about 54 lines, three times) | `GoogleConnectTests`, `GoogleSignInFlowTests`, `GoogleStartTests` |
| `WholeLog`, `AdapterLog`, private `LoggedEntry` | `ClientRefusalTests:827`, `IdentityProviderTests:683`, `GoogleHealthTests:354` |
| `PairGate`, `WriteSeam`, `HeldTransactionInterceptor`, `CreateContextAsync`, `ReadAccountAsync`, `AddLinkAsync` | `AccountLoginStoreTests`, `AccountPasswordStoreTests`, `AccountRestartStoreTests` |
| `Answer`, `Body`, `TextOf`, `ShouldDeleteTheSessionCookie` | `PasswordWayInTests`, `SignInMethodsTests`, `WayInStampTests` and classes of Phase 2 |
| `HasherProbe`, `ProbedPasswordHasher` | `PasswordlessSignInTests` and two classes of Phase 2 |

Only the first row matters for a proof. `EveryLogLine` drops the scopes, while the host writes scopes to its console
(`IncludeScopes`). So a secret in a scope passes those three tests. `GoogleSecretLogTests` covers the same flows with
scopes, so nothing is unproved today.

**Fix:** replace `EveryLogLine` and the two `WholeLog` classes by `EveryLogEntry`. Move the gate and the interceptor of
the store tests into `Infrastructure/`. The rest can wait for a clean-up of its own.

### IN-02: A callback with a wrong state ends a sign-in that is running

**File:** `API/Account/GoogleCookies.cs:117-125`

`TakeFlow` deletes the flow cookie before the state is compared, as decided and documented. Two effects follow:

- A visitor starts in two tabs. The second start replaces the cookie. Finishing the first tab fails and deletes the
  cookie, so the second tab fails as well.
- A link on another site to the callback with any state ends a running sign-in.

Nothing is opened in either case. If it is worth changing, delete the cookie only after the state matched or when the
cookie could not be read. The single use stays, because the matching callback deletes it.

### IN-03: A return path with many characters outside ASCII makes the flow cookie too large

**File:** `API/Account/GoogleStartEndpoint.cs:37, 154-163`

The limit of 512 counts characters. The JSON of the payload writes a character outside ASCII, and also `&` and `+`, as
six bytes. From about 450 such characters on, the protected cookie is larger than 4096 bytes, a browser drops it, and
the sign-in ends as `failed`. The app sends short paths with escaped characters, so only a hand-made request gets
there, and it harms only its sender. The test of the limit uses 512 times the letter `a`.

**Fix:** keep no return path whose UTF-8 JSON form is longer than about 2,000 bytes, or lower the limit to 256.

### IN-04: A renewal that runs beside a change of a way in can bring the older cookie back

**Files:** `API/Session/SessionCookieEvents.cs:61`, `API/Account/WayInAnswers.cs`

A `GET` of the same browser finds its stamp current and will renew the cookie. Meanwhile a change stores a new stamp
and answers with the new cookie. When the answer of the `GET` arrives last, the browser keeps a cookie with the
earlier stamp and is signed out at the next check. CONTEXT says this browser is not signed out by its own change. The
window is one pair of parallel requests, once in five minutes, and nobody gains access. It was not reproduced. After
the fix of CR-01 such a browser is also refused at its next change, and the user signs in again.

No fix is proposed; the document should name the case.

### IN-05: A Google sign-in that runs beside a disconnect can open one last session

**File:** `Application/Account/GoogleSignInService.cs:88-96`, `DAL/Accounts/AccountLoginStore.cs:41`

Identity finds a login in two reads: first the link row, then the account row. A disconnect that commits between the
two leaves the sign-in with the new stamp, so its session outlives the removed link. The stamp is not read a third
time, because the context already holds the account, so the window is the time between two local reads. It could not be
proved without a seam.

**Fix, if wanted:** after the stamp was read, ask `FindByLoginAsync` again and end as `failed` when the link is gone.

### IN-06: A password reset leaves a linked Google account in place

**File:** `DAL/Accounts/AccountLinkStore.cs`, `SetPasswordAsync`

CR-01 closes the window after a reset. It does not help an owner whose account was linked to somebody else's Google
account before the reset. The reset sets a password and ends the sessions, and that link still opens the account.
Nothing tells the owner, because no notice e-mail is sent and the account page does not say which Google account is
connected. The code does what was decided (rows 69 and 70 of `.planning/QUESTIONS.md`), so this is a question for the
owner and not a defect: should the page that confirms a reset point to "Ways to sign in", or should a reset remove the
link?

## Checked and found right

- **Linking rule.** `GoogleSignInService.CompleteAsync` opens an account only by provider and subject. An equal
  address opens and links nothing, an unverified account is never opened, and each case has a test that reads the
  stored rows.
- **Unverified account made in advance.** A Google sign-up deletes it and makes a new id in one transaction. A second
  password sign-up removes the hash, renews the stamp and replaces consents and language. A verification that commits
  in between makes the try repeat, and the verified account is left alone. The dead link inside the mail interval is
  row 76 of the questions and is tested.
- **State, nonce, PKCE.** Each is 32 random bytes. The state is compared in fixed time before `error` and `code` are
  read. The nonce is required and checked by the library, and the challenge is S256. The signature is limited to
  `RS256` with the published keys; issuer, audience and lifetime are checked. `ClientRefusalTests` has a test per
  refusal.
- **Flow cookie and pending sign-up cookie.** They have separate Data Protection purposes, and the issue time is
  inside the payload and checked on the server. They are `HttpOnly` and `SameSite=Lax`, have a path of their own, and
  are `Secure` like the session cookie. The flow cookie holds its purpose and, for a connect, the account id, which
  the callback compares with the session before it calls the provider.
- **Single use.** The browser loses each cookie at its use. A copied flow cookie gives nothing, because the code is
  used once at the provider. A copied pending cookie is refused after the sign-up, because the subject or the verified
  address is taken by then. Phase 20 should know that within 15 minutes after an account is deleted such a copy could
  make the account again.
- **Races.** Two links for one account, one subject for two accounts, and the removal of both ways in at once all end
  with one winner. The version of the account row, the two unique keys and the repeated try do that, and the store
  tests hold both requests at the write. Two acceptances of one Google sign-up make one account.
- **Open redirects.** Every address starts with `App:PublicAddress`. The return path is one escaped value that the
  server never follows, and a `Host` header changes nothing. The stand-in redirects only to its one registered
  address.
- **What a stranger learns.** `account-exists` is told only to a person for whom Google verified the address, and
  `google-in-use` only to the holder of the Google account. An account without a password answers a password sign-in
  like an unknown address, after the work of one password check. Sign-up hashes before it looks for the address. Not
  proved: the restart makes more writes than the two other cases of a sign-up, and no test measures the time. The
  writes are expected to be small beside 220,000 hash iterations.
- **Stand-in outside Development.** The routes are mapped only when the environment is Development and the provider is
  `StandIn`, compared letter by letter. The host refuses to start with that provider elsewhere, and no request can set
  a switch of the stand-in. The authority may be any `https` address outside Development, as decided, so an operator
  could still point a host at another one. That takes a wrong setting on purpose.
- **Secrets in logs.** The callback and the stand-in write their redirects on the response and not through a result
  that logs the destination. The adapter logs only the type of an exception or a status code. WR-01 is the one gap
  found.
- **Migration.** `account_login` holds the provider, the subject and the account id. Its keys give one link per
  account and provider and one account per subject, and the rows go with the account.
