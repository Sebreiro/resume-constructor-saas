# 0007 Google sign-in through an identity port

Status: Accepted, 2026-12-31

## Context

The product lets a person sign up and sign in with Google, and an account has a password, a link to a Google
account, or both. That brings five questions that the earlier records do not answer:

- The application layer has to ask an identity provider who a person is. The
  [layer graph](0001-layer-graph.md) lets it reach a service outside the product only through a port, and a
  port names no vendor.
- Checking an answer of an identity provider means checking a signature, an issuer, an audience, a lifetime and
  a nonce. A check written by hand is easy to get wrong, and a wrong one opens accounts.
- The owner has no Google client yet. The local run, the tests and CI must work with no Google account, no
  secret and no network call to Google, and they must still run the code that later talks to Google.
- An e-mail address alone does not prove who a person is. The provider's statement that an address is verified
  can be older than the present owner of the mailbox, and an account whose address was never verified may have
  been made by somebody else in advance.
- The provider sends the browser back with a `GET` request, and that request has to change something. The
  [request protection](../code-architecture.md#request-protection) rules say that a reading request changes
  nothing and that every changing request carries the request header.

## Decision

The application layer reaches the identity provider through one port, with one adapter that speaks OpenID
Connect, and a stored link decides which account a sign-in opens. Every part below is in the code, with its
tests and its documents.

- **The port.** `IIdentityProvider` of
  [Integration.Abstractions](../../resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/docs/README.md)
  has two methods. `StartAsync` takes the absolute redirect address and answers the address the browser goes to,
  with the state value, the nonce and the PKCE verifier of this sign-in; it answers `null` when the provider
  could not be reached. `RedeemAsync` takes the code, the redirect address, the nonce and the verifier, and
  answers an outcome: the subject, the e-mail address and whether the provider states that the address is
  verified, or a failure with no detail. The port names no vendor type, no token and no type of a package, and
  it keeps nothing between the two calls. The caller builds the redirect address, because an adapter can read
  neither the routes nor the public address of the product.
- **One adapter.** The only adapter is the project `ResumeConstructor.Core.Integration.Google`. It is an OpenID
  Connect client: it reads the provider's discovery document, exchanges the code at the token endpoint and
  validates the ID token with the package `Microsoft.IdentityModel.Protocols.OpenIdConnect`, pinned exactly. No
  signature check and no token parsing is written by hand. The adapter keeps its own cache of the provider's
  configuration on the clock port: it loads the configuration again after twelve hours, and for a key id it
  does not know at most once in thirty seconds, so a stream of forged tokens cannot make the host call the
  provider for each one. A load that failed while no configuration is held is tried again after thirty seconds
  at the earliest, so many starts of a sign-in do not each wait for a provider that is away. The ready-made authentication handlers of ASP.NET Core (`AddGoogle`,
  `AddOpenIdConnect`) are not used: they sit in the HTTP layer with sign-in schemes and pages of their own,
  outside the port. The same adapter talks to Google and to the stand-in; only the settings differ.
- **The stand-in.** The project `ResumeConstructor.Core.Integration.GoogleStandIn` is a small OpenID Connect
  provider inside the host, in the manner of the local mail catcher of
  [0006 E-mail through a stored queue and a mail port](0006-email-through-a-stored-queue-and-a-mail-port.md).
  Its routes are under `/dev/google-stand-in/`, outside `/api` and outside the published contract. They are
  mapped only when the environment is Development and the setting `Google:Provider` is `StandIn`. It calls
  nothing over a network. Its sign-in page is a plain form in English for a developer, and not a screen of the
  product. That page is the one stated exception to two rules: every sentence a user reads lives in the
  translation files of the web app, and the server sends no sentence.
- **The linking rule.** A Google sign-in opens an account only when that account stores a link to this Google
  account, and a link is stored only at a Google sign-up or by a signed-in user on the account page. The Google
  account is known by its subject, never by its e-mail address. The five cases:
  - A link exists: the sign-in opens that account, whatever address Google reports now. An account whose own
    address is not verified is not opened through a link either; the product stores no such link, and the
    sign-in then ends as failed.
  - No link, and Google does not state that the address is verified: nothing is made and nothing is opened.
  - No link, and no account has that address: a Google sign-up starts. The account is made only after the
    visitor accepts the terms of service and the privacy policy.
  - No link, and an account with that address exists and is verified: the account is not opened and not linked.
    The visitor is told to sign in with the password and to connect Google on the account page.
  - No link, and an account with that address exists and is not verified: that account is never opened. The
    Google sign-up goes on as for a new address. When the visitor accepts the documents, the unverified account
    is deleted whole and a new account with a new id is made, in one transaction.
- **The password sign-up changes with it.** A sign-up with a password for an address whose account is not
  verified removes the stored password of that account, renews its security stamp, replaces its consent rows and
  its language, and sends the verification e-mail again. The new password is not stored either. So no password
  of an account that two sign-ups touched survives, and an account that somebody made in advance cannot be kept
  by that person.
- **The connect.** A signed-in user links a Google account on the account page. The start and the callback both
  ask for the session, and the callback continues only for the account that started. The change is made only
  while the security stamp of the session is the stored one, so a session that a password reset ended links
  nothing. No e-mail address is compared. A connect ends on the account page with its result.
- **The start rules.** Outside Development the host refuses to start, and names the setting, when
  `Google:Provider` is `StandIn`, when the client id is missing, when the client secret is missing, or when the
  authority is not an `https` address. In every environment it refuses a provider name that is neither `Google`
  nor `StandIn`, and a missing client id, client secret or authority; the Development settings file holds the
  four values of the stand-in, so a local run needs nothing. No setting allows the stand-in outside
  Development, and no setting switches Google sign-in off.
- **The warm-up and the health check.** The adapter loads the discovery document once after the host has
  started, and never stops the start when that fails. It registers a health check tagged `non-critical` that
  reports whether a document is loaded and makes no call for a request to `/health`. The
  [health checks](../code-architecture.md#health-checks) section says what the tag means.
- **The callback.** The route the provider sends the browser to is the one `GET` of the product that changes
  something. It is kept out of the published document, because the web app never calls it. It is protected by
  the state value, which must equal the one in the flow cookie of this browser; the cookie is used once. It
  always answers with a redirect to a page of the web app under `App:PublicAddress`, with one result code from a
  fixed list of the HTTP contract when something was refused or failed, also by an unexpected error in its work,
  and when a Google account was connected.
  It answers so also when it is rate limited, then with the code for "failed".
- **The test server exemption.** Tests host the product only through the one test host, and using the test
  server directly is banned, as the [build policy files](../../resume-constructor-core/build/README.md) list. One
  method of the test host hands the handler of the in-process server to the adapter's HTTP client, so that no
  test opens a port or leaves the process. That method is the one exemption of the ban. It is recorded as a
  `[SuppressMessage]` with a justification at that method, the way the
  [exemptions](../code-style.md#exemptions) section of the code style describes.

## Consequences

- The backend has a new external dependency, `Microsoft.IdentityModel.Protocols.OpenIdConnect`, and the
  packages it brings are pinned with it. A new version of it is taken on purpose, with its lock files.
- The stored link is a new table, `account_login`: the provider name, the subject and the account id. Nothing
  else from Google is stored. It makes the sentences of
  [0005 Accounts on Identity inside DAL](0005-accounts-on-identity-inside-dal.md) about the login table untrue,
  and that record is amended. Phase 20 adds the table to the export and the deletion of an account.
- Every line of the real client runs on every local run and in every test, against the stand-in. The proof
  against the real Google, on the real address over HTTPS, waits for Phase 34. Until then the real client is a
  matter of settings that nobody has tried.
- An account can have no password. A sign-in with a password for such an account answers as a wrong password
  does, and the reset link sets a password for it.
- A person who signs up twice with a password before verifying sets the password through the reset e-mail,
  because neither password is stored.
- A looser linking rule later, such as linking by equal verified addresses, would open accounts that this rule
  keeps closed. It needs a new record.
- The rule that an unverified account is replaced holds only while an unverified account holds no user data.
  Sign-in waits for the verification today; a later phase that changes that has to look at this rule again.
- A second identity provider is a second adapter project and a choice by settings. The port does not change.
- The callback is an open exception to "a reading request changes nothing". A reviewer of a new `GET` route
  checks that it is not a second one.
- A host outside Development cannot start without the real client id and secret. Whoever sets up such a host
  gives them through environment variables. A local run that asks Google itself can also take them from the user
  secrets of the host project, which only a Development host reads. No real secret is committed.
