# Phase 3: Google sign-in - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-12-31
**Phase:** 03-google-sign-in
**Areas discussed:** The linking rule and the ways in, The flow with Google and the HTTP contract, The identity port, the real client and the local stand-in, Settings, secrets and start rules, Screens

No question was put to the owner: the run decides every grey area by its safest default. Each table shows the options that were weighed for one question.

---

## The linking rule and the ways in

**Q1: When does a Google sign-in open an existing account?**

| Option | Description | Selected |
|--------|-------------|----------|
| Only through a stored link, by the Google subject | A link is made at a Google sign-up or by a signed-in user; equal addresses open nothing | ✓ |
| Also when both addresses are verified and equal | The common shortcut; trusts a verified flag of Google that can be older than the present owner of a mailbox | |
| Also by equal addresses when Google is the mail host of the address | Safer than the shortcut; more rules and tests, and still a second root of trust | |

**Q2: What happens to an unverified account when Google states the same address is verified?**

| Option | Description | Selected |
|--------|-------------|----------|
| It is never opened; the Google sign-up replaces it whole after the consent | The earlier signer's password and links die; a new account with a new id | ✓ |
| Refuse the Google sign-in until the address is verified by e-mail | Nothing is replaced; the owner is sent to verify an account whose password somebody else may have set | |
| Join the Google link to it and mark it verified | The earlier signer's password would open the owner's account | |

**Q3: What does a second password sign-up for an unverified address do (open question 57)?**

| Option | Description | Selected |
|--------|-------------|----------|
| Remove the stored password; after verifying, the set-password link is sent | No password of a contested account survives, whoever signed up last; equal answer and time | ✓ |
| Replace the password with the later one | Closes an account made long in advance; a second sign-up made after the owner's still wins when the owner opens the newest e-mail | |
| Keep the first password (Phase 2) | The risk that the review and the security audit left open | |
| Ask for the password on the verification page | Binds the link to the password; a new step and new failure texts on a page that sends by itself today | |

**Q4: What may a signed-in user do to the ways in without proving more?**

| Option | Description | Selected |
|--------|-------------|----------|
| Every change with the session alone; the stamp is renewed and other sessions end | Smallest; a stolen session can add a way in | ✓ |
| Ask for the password or a fresh Google sign-in before each change | Safer against a stolen session; a new step for each of four actions | |
| The session alone, plus a notice e-mail for each change | Tells the owner; new e-mail kinds and texts | |

**User's choice:** decided by the run default
**Notes:** The mailbox stays the one root of trust for an account's address. A person who signs up twice before verifying sets the password by e-mail; that is the price of leaving no contested password. The reset link still sets a password on an account that has only a Google link.

---

## The flow with Google and the HTTP contract

**Q1: Which flow?**

| Option | Description | Selected |
|--------|-------------|----------|
| Authorization code flow on the server, with state, nonce and PKCE | No token in the browser, no script of Google in the app, works with any OpenID Connect provider | ✓ |
| Google's sign-in script in the page, ID token posted to the backend | A script from another site, against 'everything comes from the product's own address'; cannot run against a local stand-in | |

**Q2: How does the flow start?**

| Option | Description | Selected |
|--------|-------------|----------|
| `POST google/start` through the app's transport; the answer is the address to go to | Keeps 'every changing route is a POST with the request header' | ✓ |
| A link to a `GET` route that redirects | Simplest; another site could start a connect for a signed-in user | |

**Q3: Where is the state between the steps kept?**

| Option | Description | Selected |
|--------|-------------|----------|
| Two short-lived cookies protected by Data Protection | No table, no clean-up, bound to the browser | ✓ |
| A table of pending flows | Works across browsers, which the flow never needs; a table and a clean-up job | |

**Q4: When is the account of a Google sign-up made?**

| Option | Description | Selected |
|--------|-------------|----------|
| After the callback, on a consent page of the app | One path for 'sign up' and for a sign-in that finds no account; nothing is stored before the acceptance | ✓ |
| Consent box beside the Google button, account made in the callback | One step less from the sign-up page; no answer for a visitor who starts on the sign-in page | |

**Q5: How does the app learn the ways in?**

| Option | Description | Selected |
|--------|-------------|----------|
| A route of its own, `GET sign-in-methods` | The session answer stays as Phase 2 published it | ✓ |
| Two more values in the session answer | One request less; every page reads them and only one needs them | |

**Q6: What is stored about the Google account?**

| Option | Description | Selected |
|--------|-------------|----------|
| The subject only, in Identity's login table | Least data; the account page cannot say which Google account is connected | ✓ |
| The subject and the Google address | Shows which account is connected; a second address to keep true and to export | |

**User's choice:** decided by the run default
**Notes:** The callback is the one `GET` that changes something; the state value in the flow cookie protects it, and the docs say so openly. The callback address is the one that is registered at Google.

---

## The identity port, the real client and the local stand-in

**Q1: Where does the client of the identity provider sit?**

| Option | Description | Selected |
|--------|-------------|----------|
| A port in Integration.Abstractions and an adapter project Integration.Google | As the mail port; Application decides, the adapter talks | ✓ |
| The framework's `AddOpenIdConnect` or `AddGoogle` handler in API | Least code of our own; sign-in schemes, cookies and failure pages of the handler in the HTTP layer, outside the port | |

**Q2: Who checks the ID token?**

| Option | Description | Selected |
|--------|-------------|----------|
| Microsoft's OpenID Connect protocol package, pinned | Discovery, keys and validation from a maintained library; a new dependency | ✓ |
| No signature check, trusting the direct TLS call to the token endpoint | Allowed by the standard; no dependency; hand-written token parsing | |
| The user-info endpoint, no ID token | No token parsing; one more call per sign-in and no nonce | |

**Q3: What stands in for Google on the local run and in tests?**

| Option | Description | Selected |
|--------|-------------|----------|
| A small OpenID Connect provider inside the host; the real client talks to it | The real client code runs everywhere; Google becomes settings only | ✓ |
| A second adapter of the port that makes up identities | Less to build; the real client would be proved only by scripted handlers | |
| A provider in a container or an installed program | Against 'no Docker, nothing to install' | |

**Q4: Where are the stand-in's routes?**

| Option | Description | Selected |
|--------|-------------|----------|
| Under `/dev/google-stand-in/`, forwarded by the dev server | The rules of `/api` stay whole; one more forwarded path, stated in the record | ✓ |
| Under `/api/dev/` | No change to the dev server; the token endpoint's form body breaks the rules of `/api`, and the contract would have to hide the routes | |
| On a port of its own | Nearest to the real thing; the browser tests refuse a foreign origin (rule F-13) | |

**User's choice:** decided by the run default
**Notes:** The research named `Microsoft.AspNetCore.Authentication.Google`; it is not taken. The stand-in's authorize page is a developer page in English, the one recorded exception to the translation rule.

---

## Settings, secrets and start rules

**Q1: What does a host outside Development need?**

| Option | Description | Selected |
|--------|-------------|----------|
| The real settings; it refuses the stand-in and a missing client id or secret | As the run's instruction says; no host can run by mistake with a provider that signs anybody in | ✓ |
| The stand-in allowed by a named setting, as the mail catcher | Would let a host run where anybody signs in as anybody | |
| Google sign-in switched off when the values are missing | What the research proposed; the app would need to hide its buttons | |

**Q2: Where does the real secret come from?**

| Option | Description | Selected |
|--------|-------------|----------|
| Environment variables or the user secrets of the host | Nothing is committed | ✓ |
| A settings file kept out of the committed files | One more file to protect and to explain | |

**User's choice:** decided by the run default
**Notes:** The stand-in's client values in the Development settings file are fixed and named as not secret.

---

## Screens

**Q1: How does the Google way in show on the sign-in and sign-up pages?**

| Option | Description | Selected |
|--------|-------------|----------|
| One plain button 'Continue with Google' apart from the form | Needs no asset; Google's own look comes with the owner's client | ✓ |
| Google's branded button now | Needs the logo and its rules checked by the owner | |

**Q2: Where are the ways in managed?**

| Option | Description | Selected |
|--------|-------------|----------|
| A section of the account page | The page exists and shows only the address so far | ✓ |
| A new settings page | A second page for two rows | |

**Q3: Does removing a way in ask for a confirmation?**

| Option | Description | Selected |
|--------|-------------|----------|
| No | It can be added again; as sign-out | ✓ |
| Yes, a second step in the page | Safer against a slip; no dialog part exists yet | |

**Q4: Do the draft documents change?**

| Option | Description | Selected |
|--------|-------------|----------|
| Yes: the draft privacy policy states the new facts and gets a new version name | Open question 46 asks for it | ✓ |
| No, until the owner's texts arrive | The draft would state less than the product does | |

**User's choice:** decided by the run default
**Notes:** All texts are drafts in English and Spanish.

---

## Decided autonomously

[auto] [The linking rule and the ways in] — Q: "Is the unverified account changed in place or deleted and made again at a Google sign-up?" → Selected: "Deleted and made again with a new id, in one transaction" (reversible technical — decided autonomously: an unverified account holds no data, and the choice is inside one store method)
[auto] [The linking rule and the ways in] — Q: "Does a wrong password for an account without a password cost the same time as for any other?" → Selected: "Yes; the sign-in store does the work of one password check and answers the one code for a wrong address or password" (reversible technical — decided autonomously: it is local to the sign-in store)
[auto] [The linking rule and the ways in] — Q: "Where are the rules of the ways in checked?" → Selected: "In Application use cases behind new ports; DAL gets port methods over Identity's user manager; no Identity type leaves DAL" (reversible technical — decided autonomously: it follows record 0005 and is local code)
[auto] [The flow with Google and the HTTP contract] — Q: "Who makes the state value, the nonce and the PKCE verifier?" → Selected: "The identity adapter makes them and returns them with the address; API keeps them in the flow cookie" (reversible technical — decided autonomously: it is the shape of one port method)
[auto] [The flow with Google and the HTTP contract] — Q: "How does the result of the callback reach the app?" → Selected: "As one query value on the page the callback redirects to; the app reads it and removes it with a replacing move" (reversible technical — decided autonomously: the codes are not secret and the reader is one place in the router)
[auto] [The flow with Google and the HTTP contract] — Q: "How does the account page learn the ways in?" → Selected: "A query of its own for GET sign-in-methods, asked on the account page only and again after each change" (reversible technical — decided autonomously: it is local to the api module)
[auto] [The flow with Google and the HTTP contract] — Q: "How does the app leave for the provider?" → Selected: "After the start call answers, the app assigns the address to the window's location" (reversible technical — decided autonomously: it is one helper of the api module)
[auto] [The identity port, the real client and the local stand-in] — Q: "How is the stand-in registered and mapped?" → Selected: "Its registration class adds its services and maps its routes; each does nothing unless the provider setting names the stand-in and the environment is Development" (reversible technical — decided autonomously: it is registration code)
[auto] [The identity port, the real client and the local stand-in] — Q: "How do the tests drive the stand-in?" → Selected: "Integration tests call its authorize address and follow the redirects by hand; browser tests fill the form through one shared step" (reversible technical — decided autonomously: it is test setup)
[auto] [The identity port, the real client and the local stand-in] — Q: "How is a failure of the provider shown?" → Selected: "The adapter answers a failed outcome, logs one warning with no secret, and the callback redirects with the code for 'failed'" (reversible technical — decided autonomously: it is local to the adapter and one endpoint)
[auto] [Settings, secrets and start rules] — Q: "Where are the settings read and checked?" → Selected: "One options class with a validator in the identity adapter's project, checked at start" (reversible technical — decided autonomously: one class)
[auto] [Screens] — Q: "Where does the new app code live?" → Selected: "In the existing feature folder src/features/account, with the calls and the new query in the api module" (reversible technical — decided autonomously: folders can be moved)
[auto] [Screens] — Q: "Which proof belongs to which success criterion?" → Selected: "A browser test on the real backend and the stand-in for each criterion, with integration tests of every case of the linking rule; the test of Phase 2 that pinned 'the first password stays' is replaced" (reversible technical — decided autonomously: tests can be added or moved without touching the product)

## Claude's Discretion

- The names of ports, DTOs, routes' constants, operations, problem codes, callback result codes, cookies, settings keys and translation keys.
- The lifetimes of the two cookies and the numbers of the new rate limits.
- The mapping of Identity's login table and the columns left out.
- The exact version of the token validation package.
- Layout and CSS of the new screens; the wording of the stand-in's page and of the draft texts.
- How the in-process test host hands its handler to the adapter's `HttpClient`.

## Deferred Ideas

- The proof against the real Google on the real address: Phase 34.
- Google's own button look and final wording: with the owner's Google client and design.
- Linking by equal verified addresses, and a switch that turns Google sign-in off: when the owner asks.
- Changing a password while signed in, a fresh proof before a change of the ways in, notice e-mails: a later version or the backlog.
- Showing which Google account is connected; a second identity provider: not in the requirements of v1.
- The link rows in the export and the deletion, and the clean-up of unverified accounts: Phase 20.
