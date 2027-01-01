---
phase: "03"
slug: "google-sign-in"
status: verified
verdict: SECURED
threats_total: 90
threats_closed: 90
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
block_on: high
created: "2027-01-01"
---

# Phase 03 — Security

> Per-phase security contract: threat register, accepted risks, and audit trail.

The register holds 89 numbered threats (T-03-01 to T-03-89) and T-03-SC, the supply chain threat that each of the 25
plans states for itself. T-03-SC counts as one threat; its rows are listed in their own table. 80 threats have the
disposition mitigate (T-03-SC among them), 9 accept, 1 transfer. Every threat of critical or high severity is closed.
T-03-74 and T-03-75 belong to plan 20; they were closed after its documents were merged. Evidence was read in the
code at ASVS level 1: the control and its proof exist at the cited place. No test suite was run by the audit. The
tree read is the branch `feature/03-google-sign-in` at commit `ddb73cc`, with the fixes of the backend review and of
the frontend review in it.

Path prefixes: `BE/` is `src/backend/resume-constructor-core/`, `API/` is `BE/ResumeConstructor.Core.API/`, `APIA/`
is `BE/ResumeConstructor.Core.API.Abstractions/`, `APP/` is `BE/ResumeConstructor.Core.Application/`, `DAL/` is
`BE/ResumeConstructor.Core.DAL/`, `HOST/` is `BE/ResumeConstructor.Core.CompositionRoot/`, `IA/` is
`BE/ResumeConstructor.Core.Integration.Abstractions/`, `GI/` is `BE/ResumeConstructor.Core.Integration.Google/`, `SI/`
is `BE/ResumeConstructor.Core.Integration.GoogleStandIn/`, `IT/` is `BE/ResumeConstructor.Core.IntegrationTests/`,
`AT/` is `BE/ResumeConstructor.Core.ArchitectureTests/`, `FE/` is `src/frontend/user-app/`, `ACC/` is
`FE/src/features/account/`, `PH/` is `.planning/phases/03-google-sign-in/`. A file name with no folder is in the folder
of the file named before it in the same cell.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| Browser → start route | Anybody may start a sign-in; only a session may start a connect | Purpose, return path |
| Backend → browser cookies | Two short-lived cookies carry the flow and the pending sign-up through the browser | State, nonce, code verifier, subject, address; all encrypted |
| Provider → browser → callback | The one `GET` that changes something; its query comes from outside | Code, state value, error name |
| Adapter → identity provider | The host asks the provider for its documents and redeems codes | Code, verifier, client id, client secret, ID token |
| Application → identity port | The port tells who a person is and nothing else | Subject, address, verified flag |
| Google identity → account | Only a stored link leads from a Google account to an account | Subject |
| Application → login port → database | A way in is stored or removed on one account row | Provider name, subject, password hash, security stamp |
| Two requests → one account row | Two changes of the ways in may run at the same moment | The row version of the account |
| Browser → Google sign-up route | The acceptance comes in the body, the identity only from the cookie | Acceptance, document versions, language |
| Address bar → sign-in and account pages | Anybody can write a `google` or `returnTo` value into a link | Result code, return path |
| App → provider | The app leaves for an address the server answered | The authorization address |
| Signed-in browser → ways-in routes | A session alone changes the ways to sign in | Session cookie, a new password |
| Client address → limited route | One client can send many requests | Request count per address |
| Request → log | Log lines are read by other people than the user | Path, status, duration, trace id |
| Anybody → `/health` | The route is open and has no limit | Names and states of the checks |
| Browser → stand-in page | A developer page that signs in as any address, in Development only | Address, verified flag |
| Dev server → backend | The dev server forwards two paths | Requests under `/api/` and the stand-in's path |
| Repository → host settings | A committed file must hold no real value | Setting keys, the fixed values of the stand-in |
| Developer machine → host and test hosts | Real client values may be in the user secrets or the environment | Client id, client secret |
| Operator → host | The operator gives the client values and registers the redirect address | Client id, client secret, redirect address |
| NuGet → build | Two new packages come from outside | Package content |
| Documents → readers | A contributor or the owner acts on what a document says | Rules, setting names, examples |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation (evidence) | Status |
|-----------|----------|-----------|----------|-------------|-----------------------|--------|
| T-03-01 | Elevation of privilege | the stand-in reachable on a real host | high | mitigate | `SI/GoogleStandInRegistration.cs:60-64` maps nothing unless `GoogleStandInOptions.cs:95-102` says Development and the provider `StandIn`; a host elsewhere that names it does not start (`GI/GoogleOptionsValidator.cs:85-98`); tests `IT/Google/StandInProviderTests.cs:308`, `:327`, `GoogleStartRuleTests.cs:37` | closed |
| T-03-02 | Tampering | the stand-in page used as an open redirect | medium | mitigate | `SI/StandInAuthorizeEndpoint.cs:204-224` refuses every redirect address but the configured one, `:256-271` redirects only to the configured one; test `IT/Google/StandInProviderTests.cs:251` | closed |
| T-03-03 | Spoofing | a code replayed or redeemed without the verifier | medium | mitigate | `SI/StandInState.cs:169-182` removes the code before it checks age, redirect address and challenge, `:190` 60 seconds; tests `IT/Google/StandInTokenTests.cs:84`, `:110`, `:134` | closed |
| T-03-04 | Tampering | markup through a value shown on the stand-in page | low | mitigate | `SI/StandInAuthorizeEndpoint.cs:279`, `:288` write every value through `:300-303` (`HtmlEncoder`); the page has no script; test `IT/Google/StandInProviderTests.cs:138` | closed |
| T-03-05 | Information disclosure | a token or a provider message carried through the port | medium | mitigate | `IA/Identity/IdentityOutcomeDto.cs:12-22` holds success and the identity, `ExternalIdentityDto.cs:13-27` subject, address and verified flag; no member for a token or an error; tests `IT/Google/IdentityProviderTests.cs:334`, `ClientRefusalTests.cs:222` | closed |
| T-03-06 | Tampering | a result code renamed on one side only | low | mitigate | `APIA/Account/GoogleResultCodes.cs:12-32`, `ACC/google-result.ts:7-14`; tests `IT/Account/GoogleResultCodeTests.cs:24`, `ACC/google-result.test.ts:20` | closed |
| T-03-07 | Tampering | a hand-edited generated client | medium | mitigate | The committed contract equals the served one: `IT/OpenApi/ApiContractTests.cs:228`; the client equals the contract: `generate:check` in `FE/package.json:19`, a part of `check:static` (`:33`) | closed |
| T-03-08 | Spoofing | an account found by address instead of the subject | high | mitigate | `DAL/Accounts/AccountLoginStore.cs:38-55` looks up by provider and subject only; tests `IT/Account/AccountLoginStoreTests.cs:33`, `:62`, `:79` | closed |
| T-03-09 | Elevation of privilege | a session alive after a way in changed | high | mitigate | `DAL/Accounts/AccountLoginStore.cs:285-299` stores the link and a new security stamp in one transaction; the other three changes renew the stamp through the user manager (`:325`, `:349`, `:375`); tests `IT/Account/AccountLoginStoreTests.cs:157`, `:345`, `AccountPasswordStoreTests.cs:35`, `:146` | closed |
| T-03-10 | Denial of service | no way in left by two removals at once | medium | mitigate | `DAL/Accounts/AccountLoginStore.cs:315-318`, `:365-368` judge the account as read; the write is bound to the row version and `:387-432` reads and judges again; test `IT/Account/AccountPasswordStoreTests.cs:278` | closed |
| T-03-11 | Tampering | one Google account for two accounts, or two for one | medium | mitigate | `DAL/Accounts/AccountLoginMapping.cs:22-23` (key on provider and subject), `:29-31` (unique index on account and provider); tests `IT/Persistence/AccountLoginTableTests.cs:65`, `:92`, `IT/Account/AccountLoginStoreTests.cs:187`, `:209`, `:255`, `:290` | closed |
| T-03-12 | Information disclosure | a real client secret committed | high | mitigate | `HOST/appsettings.json:35-40` holds neither client value; `HOST/appsettings.Development.json:11-16` holds the fixed values of the stand-in, which are no secrets; tests `IT/Hosting/HostSettingsTests.cs:38`, `:265` | closed |
| T-03-13 | Denial of service | start or callback without a bound | medium | mitigate | Limits at `API/Account/GoogleStartEndpoint.cs:61`, `GoogleCallbackEndpoint.cs:45`, `GoogleSignUpEndpoint.cs:50`, registered in `API/ApiRegistration.cs:245-247`; no setting switches one off (`API/Protection/RateLimitOptionsValidator.cs:33-44`); tests `IT/Protection/GoogleLimitSettingsTests.cs:29`, `:51`, `GoogleLimitTests.cs:35`, `IT/Hosting/HostSettingsTests.cs:147`, `IT/Google/GoogleStartTests.cs:512` | closed |
| T-03-14 | Tampering | a weak test value on a real host | medium | mitigate | The high limits are only in `IT/Infrastructure/ResumeApiFactory.cs:155-157`, `:197` and `FE/playwright.config.ts:53-55`; the base file holds 20, 20 and 5 (`HOST/appsettings.json:58-69`); tests `IT/Hosting/HostSettingsTests.cs:147`, `:220` | closed |
| T-03-15 | Tampering | the window's location assigned from many places | medium | mitigate | `FE/src/api/leave-for-provider.ts:37` is the only assignment in the product code (searched); `:16-19` allows `https`, or `http` of the app's own origin; test `leave-for-provider.test.tsx:50` (script, data, plain, blob, path, empty) | closed |
| T-03-16 | Elevation of privilege | the stand-in's path forwarded by a production build | low | mitigate | `FE/vite.config.ts:21-24` is a setting of the dev server only; tests `FE/tooling/dev-server-forward.test.ts:16`, `:28`; the stand-in is not mapped there (T-03-01) | closed |
| T-03-17 | Information disclosure | a shown password learned by a phone's keyboard | low | mitigate | `FE/src/shared/ui/password-field.tsx:22`, `:44` switch off capitals, correction and spelling while it is shown; test `password-field.test.tsx:63` | closed |
| T-03-18 | Spoofing | a forged or replayed ID token | critical | mitigate | `GI/GoogleTokenCheck.cs:148-164` checks issuer, audience, signature key, lifetime and RS256 only, `:107-112` the nonce and the subject; tests `IT/Google/IdentityProviderTests.cs:287`, `ClientRefusalTests.cs:55`, `:70`, `:85`, `:102`, `:120`, `:139` | closed |
| T-03-19 | Spoofing | a code injected into another browser's flow | high | mitigate | `GI/GoogleIdentityProvider.cs:60-74`, `:146-149` send the S256 challenge; the verifier goes to the token endpoint only (`:181`) and waits in the encrypted flow cookie (`API/Account/GoogleCookies.cs:105`); tests `IT/Google/IdentityProviderTests.cs:100`, `:244`, `:265` | closed |
| T-03-20 | Information disclosure | a code, token or subject in a log line | high | mitigate | `GI/GoogleLog.cs:67-96` writes a status code or the type name of an exception only; `GoogleIdentityProvider.cs:113-117`; tests `IT/Google/IdentityProviderTests.cs:334`, `ClientRefusalTests.cs:222` | closed |
| T-03-21 | Denial of service | unknown key ids that make the host ask each time | medium | mitigate | `GI/ProviderConfigurationCache.cs:124-133` loads once in thirty seconds (`:87`), one load at a time (`:99-117`); `GoogleTokenCheck.cs:66-76`; tests `IT/Google/KeyRolloverTests.cs:70`, `:94` | closed |
| T-03-22 | Tampering | a discovery document that points at a plain address | medium | mitigate | `GI/FactoryDocumentRetriever.cs:38-41` refuses a plain address under an `https` authority, `ProviderConfigurationCache.cs:163-172` a plain authorization or token endpoint, by the rule of `GoogleOptions.cs:75-87`. Test `IT/Google/ProviderAddressTests.cs` (added after the audit, U-03-08) | closed |
| T-03-23 | Spoofing | an account made in advance and kept by its maker (U-02-01) | high | mitigate | `DAL/Accounts/AccountRestartStore.cs:190-221` removes the stored password with a new stamp and replaces the consents, called from `APP/Account/SignUpService.cs:179-183`; `EmailVerificationService.cs:117-130` then sends the link that sets a password; tests `IT/Account/SignUpTwiceTests.cs:45`, `:76`, `:142`, `SignUpKnownAddressTests.cs:181`, `AccountRestartStoreTests.cs:40` | closed |
| T-03-24 | Information disclosure | a sign-up answer or its time that tells of an account | medium | mitigate | `DAL/Accounts/AccountStore.cs:58-59` checks and hashes the password before the duplicate is seen; `APP/Account/SignUpService.cs:101` gives one answer; tests `IT/Account/SignUpKnownAddressTests.cs:95`, `:213` | closed |
| T-03-25 | Denial of service | a victim's links kept dying by repeated sign-ups | low | accept | Accepted in `PH/03-07-PLAN.md:259` and logged below as R-03-01; the bound is proved by `IT/Account/SignUpTwiceTests.cs:106` | closed |
| T-03-26 | Information disclosure | a sign-in answer that tells an account has no password | medium | mitigate | `DAL/Accounts/AccountSignInStore.cs:142-158` does the work of one check on a hash of nobody, and `:64-76` rejects as for a wrong password; tests `IT/Account/PasswordlessSignInTests.cs:42`, `:69` | closed |
| T-03-27 | Spoofing | a deployed host that accepts identities of the stand-in | critical | mitigate | `GI/GoogleOptionsValidator.cs:85-98` with `ValidateOnStart` (`GoogleRegistration.cs:30-35`): outside Development only the provider `Google` starts; tests `IT/Google/GoogleStartRuleTests.cs:37`, `:205`, `StandInProviderTests.cs:327` | closed |
| T-03-28 | Tampering | a plain authority outside Development | high | mitigate | `GI/GoogleOptionsValidator.cs:100-119` asks for an absolute `https` address; test `IT/Google/GoogleStartRuleTests.cs:81` | closed |
| T-03-29 | Information disclosure | the client secret in a start failure or a warning | medium | mitigate | `GI/GoogleOptionsValidator.cs:54-73`: fixed texts that name the setting; `GoogleLog.cs:67-96`: a type name only; tests `IT/Google/GoogleStartRuleTests.cs:220`, `GoogleHealthTests.cs:78` | closed |
| T-03-30 | Denial of service | `/health` makes the host call the provider | medium | mitigate | `GI/GoogleHealthCheck.cs:25-31` reads only whether a configuration is held; test `IT/Google/GoogleHealthTests.cs:136` | closed |
| T-03-31 | Denial of service | a provider outage takes the product out of service | medium | mitigate | `GI/GoogleHealthCheck.cs:29` answers at worst `Degraded`, `:40` and `GoogleRegistration.cs:42-44` the tag `non-critical`; the host starts without the provider (`GoogleWarmUp.cs:50-67`); tests `IT/Google/GoogleHealthTests.cs:58`, `:104`, `:175` | closed |
| T-03-32 | Spoofing | a redirect address that follows a forged `Host` | high | mitigate | `API/Account/GoogleStartEndpoint.cs:78-81`, `:157` build it from `App:PublicAddress` only; tests `IT/Google/GoogleStartTests.cs:120`, `:144` | closed |
| T-03-33 | Tampering | a flow cookie changed or made by the client | high | mitigate | `API/Account/GoogleCookies.cs:38`, `:63` protect it under a purpose of its own; `:202-220` reads a broken value as none; `:117-125` checks its age; tests `IT/Google/GoogleStartTests.cs:362`, `:385`, `GoogleCallbackRefusalTests.cs:112`, `:137` | closed |
| T-03-34 | Information disclosure | state, nonce or verifier readable in the cookie | medium | mitigate | `API/Account/GoogleCookies.cs:105` encrypts, `:239-250` sets HttpOnly, SameSite Lax, the path and Secure; tests `IT/Google/GoogleStartTests.cs:75`, `:99`, `:166` | closed |
| T-03-35 | Denial of service | starts without a bound | medium | mitigate | `API/Account/GoogleStartEndpoint.cs:61`; `GI/ProviderConfigurationCache.cs:99-117` keeps the configuration, and `:152-160` remembers a failed first load for thirty seconds (fix WR-02); tests `IT/Google/GoogleStartTests.cs:512`, `IdentityProviderTests.cs:160`, `KeyRolloverTests.cs:210` | closed |
| T-03-36 | Tampering | a return path that leaves the site | medium | mitigate | The server only keeps it (`API/Account/GoogleStartEndpoint.cs:178`, `:186-190`) and appends it as an escaped value (`GoogleRedirects.cs:39-55`); `FE/src/app/return-path.ts:36` takes a page of the fixed list only; tests `IT/Google/GoogleStartTests.cs:249`, `:276`, `GoogleSignInFlowTests.cs:92`, `FE/src/app/return-path.test.ts:16`, `:41` | closed |
| T-03-37 | Repudiation | a consent row that names a changed text | medium | mitigate | `HOST/appsettings.json:31-34` names the new version of the changed privacy policy; test `IT/Account/SignUpRulesTests.cs:281` refuses the earlier name | closed |
| T-03-38 | Tampering | app and backend name different versions | low | mitigate | `FE/src/shared/legal/document-versions.ts:7-10`; test `FE/tooling/document-versions.test.ts:23` reads the backend's settings file | closed |
| T-03-39 | Spoofing | a forged callback (login CSRF) | high | mitigate | `API/Account/GoogleCallbackEndpoint.cs:104-109` needs the flow cookie and its state before anything else, `:187-193` compares in fixed time; tests `IT/Google/GoogleCallbackRefusalTests.cs:87`, `:167` | closed |
| T-03-40 | Elevation of privilege | takeover by an equal address | critical | mitigate | `APP/Account/GoogleSignInService.cs:90-96` opens an account through a stored link only; an equal address of a verified account ends as `AccountExists` (`:103-107`); tests `IT/Google/LinkingRuleTests.cs:68`, `:91` | closed |
| T-03-41 | Elevation of privilege | an unverified account opened or kept through Google | high | mitigate | `APP/Account/GoogleSignInService.cs:93-95`, `:98-113`; the acceptance deletes it (T-03-50); tests `IT/Google/LinkingRuleTests.cs:44`, `:119`, `:173`, `UnverifiedReplacementTests.cs:41` | closed |
| T-03-42 | Tampering | an open redirect through `returnTo` or `Host` | high | mitigate | `API/Account/GoogleRedirects.cs:39-55`, `:77-81`, `:101-104`: two fixed pages under the public address; tests `IT/Google/GoogleSignInFlowTests.cs:92`, `:260`, `GoogleConnectTests.cs:509` | closed |
| T-03-43 | Information disclosure | a redirect that tells which addresses have accounts | medium | accept | Accepted in `PH/03-11-PLAN.md:290` and logged below as R-03-02; `APP/Account/GoogleSignInService.cs:98-107` tells it only after Google called the address verified | closed |
| T-03-44 | Denial of service | callbacks without a bound | medium | mitigate | `API/Account/GoogleCallbackEndpoint.cs:45`; a callback without its state makes no call (`:104-109`); over the limit `API/Protection/GoogleCallbackLimitPolicy.cs:47-58` redirects; tests `IT/Protection/GoogleLimitTests.cs:35`, `:64`, `IT/Google/GoogleCallbackRefusalTests.cs:167` | closed |
| T-03-45 | Repudiation | a replayed callback address | medium | mitigate | `API/Account/GoogleCookies.cs:117-125` deletes the flow cookie with the first read, and the provider takes a code once; tests `IT/Google/GoogleCallbackRefusalTests.cs:222`, `GoogleSignInFlowTests.cs:217`, `IdentityProviderTests.cs:222` | closed |
| T-03-46 | Tampering | the browser moved to an address the page made up | medium | mitigate | `ACC/use-google-trip.ts:66-73` and `google-block.tsx:62-71` use the answered address only; tests `google-block.test.tsx:364`, `:417` | closed |
| T-03-47 | Tampering | a foreign `returnTo` followed after the trip | medium | mitigate | `FE/src/app/router.tsx:106-121` only passes it on, `session-guards.tsx:67` decides through `safeReturnPath`; tests `return-path.test.ts:16`, `session-guards.test.tsx:160`, `ACC/google-block.test.tsx:282` | closed |
| T-03-48 | Information disclosure | a script or image of the provider loaded by the app | low | mitigate | `ACC/google-block.tsx:73-88` is a plain button; no Google script or address in `FE/src` or `FE/index.html` (searched); the browser tests fail on a foreign request (`FE/e2e/fixtures.ts:43-51`, `:74-77`), proved by `foreign-origin-guard.spec.ts:68` | closed |
| T-03-49 | Spoofing | a sign-up for a subject or address of the body | critical | mitigate | `API/Account/GoogleSignUpEndpoint.cs:87-99` takes both from the encrypted cookie; `APIA/Account/GoogleSignUpRequestDto.cs:18-42` has no member for them; test `IT/Google/GoogleSignUpTests.cs:241` | closed |
| T-03-50 | Elevation of privilege | an unverified account that survives a Google sign-up | high | mitigate | `DAL/Accounts/AccountRestartStore.cs:277-314` deletes it and makes a new id in one transaction (`:140-183`); tests `IT/Google/UnverifiedReplacementTests.cs:41`, `:83`, `IT/Account/AccountRestartStoreTests.cs:302`, `:434` | closed |
| T-03-51 | Repudiation | an account without the acceptance | medium | mitigate | `APP/Account/GoogleSignUpService.cs:54-63`, `:91-119` refuse it, `:131-135` stores both consents with their version; tests `IT/Google/GoogleSignUpTests.cs:173`, `:294`, `:329` | closed |
| T-03-52 | Tampering | a replayed or old pending cookie | medium | mitigate | `API/Account/GoogleCookies.cs:167-176` checks the age on the server; `GoogleSignUpEndpoint.cs:125`, `:134-140` delete it; the stored link stops a second use; tests `IT/Google/GoogleSignUpTests.cs:419`, `:443`, `:465`, `:488` | closed |
| T-03-53 | Denial of service | Google sign-ups without a bound | medium | mitigate | `API/Account/GoogleSignUpEndpoint.cs:50`; test `IT/Google/GoogleSignUpTests.cs:641` | closed |
| T-03-54 | Tampering | attacker's text on the page through the `google` value | medium | mitigate | `ACC/google-result.ts:84-87` compares with fixed codes, `google-notice.tsx:47-53` shows translated texts only; no raw HTML in `FE/src` (searched); tests `google-result.test.ts:43`, `google-notice.test.tsx:221`, `FE/src/app/google-result-search.test.tsx:214` | closed |
| T-03-55 | Spoofing | a crafted link that shows a real refusal text | low | accept | Accepted in `PH/03-14-PLAN.md:246` and logged below as R-03-03; the value leaves the address at once (`FE/src/app/router.tsx:112-114`; test `google-result-search.test.tsx:189`) and a signed-in user never sees it (`:233`) | closed |
| T-03-56 | Denial of service | the owner locked out of the account | high | mitigate | `APP/Account/SignInMethodsService.cs:115-118`, `:144-147` and again on the row, `DAL/Accounts/AccountLoginStore.cs:315-318`, `:365-368`; tests `IT/Account/PasswordWayInTests.cs:285`, `IT/Google/GoogleUnlinkTests.cs:76`, `:290` | closed |
| T-03-57 | Elevation of privilege | a stolen session changes the password | high | mitigate | `APP/Account/SignInMethodsService.cs:85-88`, `DAL/Accounts/AccountLoginStore.cs:339-342` refuse while a password is stored; tests `IT/Account/PasswordWayInTests.cs:66`, `AccountPasswordStoreTests.cs:65` | closed |
| T-03-58 | Elevation of privilege | a stolen session adds a password to a Google account | medium | accept | Accepted in `PH/03-15-PLAN.md:260` and logged below as R-03-04. Smaller since fix CR-01: a session that a reset ended is refused (`DAL/Accounts/AccountLoginStore.cs:344-347`; test `IT/Session/OutdatedSessionTests.cs:73`) | closed |
| T-03-59 | Spoofing | sessions valid after the ways in changed | medium | mitigate | New stamp with every change (T-03-09); `API/Account/WayInAnswers.cs:46-54` renews this browser's cookie only; tests `IT/Session/WayInStampTests.cs:94`, `:116`, `:148`, `IT/Google/LinkingRuleTests.cs:249` | closed |
| T-03-60 | Denial of service | hashes without a bound through `set-password` | medium | mitigate | `API/Account/SetPasswordEndpoint.cs:48`; test `IT/Account/PasswordWayInTests.cs:204` | closed |
| T-03-61 | Repudiation | an acceptance box ticked by the app | medium | mitigate | `ACC/google-sign-up-screen.tsx:189` starts unticked, `:203-206` checks on submit; tests `google-sign-up-screen.test.tsx:252`, `:430`; the server checks again, `IT/Google/GoogleSignUpTests.cs:294` | closed |
| T-03-62 | Tampering | a second request after an accepted sign-up | low | mitigate | `FE/src/api/account-calls.ts:242-252`, `:270-285`; tests `account-calls.test.ts:411`, `:446`, `ACC/google-sign-up-screen.test.tsx:504`, `:526`, `IT/Google/GoogleSignUpTests.cs:465` | closed |
| T-03-63 | Information disclosure | a pending address shown to another person | low | accept | Accepted in `PH/03-16-PLAN.md:266` and logged below as R-03-05; fifteen minutes (`HOST/appsettings.json:39`, `API/Account/GoogleCookies.cs:167-176`; test `IT/Google/GoogleSignUpTests.cs:91`), never cached (`API/Account/GooglePendingSignUpEndpoint.cs:53`) | closed |
| T-03-64 | Elevation of privilege | an attacker's Google account linked by a forged callback | critical | mitigate | `API/Account/GoogleCallbackEndpoint.cs:104-109` (state of this browser) and `:276-283` (the session is the account that started); the start needs a session (`GoogleStartEndpoint.cs:128-154`); tests `IT/Google/GoogleConnectTests.cs:307`, `:333`, `:358` | closed |
| T-03-65 | Elevation of privilege | one Google account opens two accounts, or a link moves | high | mitigate | `DAL/Accounts/AccountLoginMapping.cs:22-23`, `AccountLoginStore.cs:240-243`, `APP/Account/GoogleConnectService.cs:93`; tests `IT/Google/GoogleConnectTests.cs:229`, `IT/Persistence/AccountLoginTableTests.cs:65`, `IT/Account/AccountRestartStoreTests.cs:358` | closed |
| T-03-66 | Denial of service | no way in left by two removals at the same time | high | mitigate | `DAL/Accounts/AccountLoginStore.cs:315-325`, `:365-375`, `:387-432`; tests `IT/Google/GoogleUnlinkTests.cs:290`, `IT/Account/AccountPasswordStoreTests.cs:278` | closed |
| T-03-67 | Information disclosure | `google-in-use` tells of a link | low | accept | Accepted in `PH/03-17-PLAN.md:261` and logged below as R-03-06; `APP/Account/GoogleConnectService.cs:68-93` tells it only after the caller's own Google sign-in was redeemed | closed |
| T-03-68 | Elevation of privilege | a stolen session connects the thief's Google account | medium | accept | Accepted in `PH/03-17-PLAN.md:262` and logged below as R-03-07, for a current session only. Changed by fix CR-01: a session that a reset ended changes no way in. The store compares the stamp right before each of the four writes (`DAL/Accounts/AccountLoginStore.cs:199-202`, `:280-283`, `:320-323`, `:344-347`, `:370-373`), the start of a connect compares it too (`API/Account/GoogleStartEndpoint.cs:206-214`), and no fresh cookie is issued (`GoogleCallbackEndpoint.cs:285-304`, `WayInAnswers.cs:67`, `:79-90`); tests `IT/Session/OutdatedSessionTests.cs:43`, `:73`, `:102`, `:124`, `:156`, `IT/Account/AccountLoginStoreTests.cs:321`, `AccountPasswordStoreTests.cs:231` | closed |
| T-03-69 | Information disclosure | a typed password kept in the page or under a wrong name | medium | mitigate | `ACC/password-row.tsx:161`, `:232-234` hold it in the form only, `:184-193` names the account for a password manager; `FE/src/api/account-calls.ts:46` keeps no settled call; tests `password-row.test.tsx:143`, `:261`, `FE/src/api/account-calls.test.ts:582` | closed |
| T-03-70 | Denial of service | the page offers to remove the only way in (password) | medium | mitigate | `ACC/password-row.tsx:108-117`, `:228`; tests `password-row.test.tsx:109`, `FE/e2e/google-ways-in.spec.ts:173`; the server refuses too (T-03-56) | closed |
| T-03-71 | Tampering | rows that show an old state | low | mitigate | `ACC/use-ways-in.ts:117`, `:164-178`, `:371`; `FE/src/app/fresh-after-return.ts:17-28` drops old answers on a page the browser kept; tests `ways-in-section.test.tsx:458`, `:492`, `FE/src/api/sign-in-methods-query.test.ts:202`, `FE/src/app/fresh-after-return.test.tsx:75`, `:85` | closed |
| T-03-72 | Spoofing | a crafted `/account?google=connected` | medium | mitigate | `ACC/use-ways-in.ts:269-275` shows "connected" only when the server's answer holds Google; test `FE/src/app/google-result-search.test.tsx:307` | closed |
| T-03-73 | Denial of service | the page offers to disconnect the only way in (Google) | medium | mitigate | `ACC/google-row.tsx:53` with `password-row.tsx:108-117`; test `google-row.test.tsx:113`; the server refuses too, `IT/Google/GoogleUnlinkTests.cs:76` | closed |
| T-03-74 | Tampering | a document that describes a weaker rule than the code | low | mitigate | Plan 20 corrected the documents against the code (commit `a4604f3`). Standing checks: `AT/Documentation/`, and row F-13 of `FE/docs/rule-matrix.md:57` has its proof. See the notes | closed |
| T-03-75 | Information disclosure | a real client value copied into a document | medium | mitigate | A search of the merged tree (`a4604f3`) and of the phase's history finds no client id or secret of Google; `README.md:144-173` shows placeholders. Checked by search; the automated check covers the settings files only. See the notes | closed |
| T-03-76 | Spoofing | a token of another client, issuer or nonce | critical | mitigate | `GI/GoogleTokenCheck.cs:107-112`, `:148-164`; tests `IT/Google/ClientRefusalTests.cs:55`, `:70`, `:85`, `:102` | closed |
| T-03-77 | Spoofing | a token signed by an unpublished key | critical | mitigate | `GI/GoogleTokenCheck.cs:156-158` takes only the published keys and signed tokens; test `IT/Google/ClientRefusalTests.cs:120` | closed |
| T-03-78 | Denial of service | forged tokens with unknown key ids | medium | mitigate | `GI/ProviderConfigurationCache.cs:124-133`; test `IT/Google/KeyRolloverTests.cs:94` | closed |
| T-03-79 | Elevation of privilege | a request turns on a misbehaviour of the stand-in | low | mitigate | The switches are members of a service (`SI/StandInState.cs:44`) that only a test reaches; tests `IT/Google/ClientRefusalTests.cs:252`, `StandInProviderTests.cs:308` | closed |
| T-03-80 | Information disclosure | a trace id shown to the person who made the request | low | accept | Accepted in `PH/03-22-PLAN.md:170` and logged below as R-03-08 | closed |
| T-03-81 | Repudiation | a failure with no trace id on the page | low | mitigate | `FE/src/api/request-display-state.ts:43-46` carries it, `ACC/form-texts.ts:188-190` shows it with the failed text; tests `FE/src/api/request-display-state.test.ts:96`, `ACC/form-texts.test.ts:244`, `:304`, `:317`, `verify-email-screen.test.tsx:428` | closed |
| T-03-82 | Information disclosure | code and state in the request line of the web host | high | mitigate | `HOST/Hosting/HostLogging.cs:34-38`, `:45`, `:51-69`, called in `HOST/Program.cs:11`; the product's own request log has no query (`API/ApiRegistration.cs:150-157`); the redirect is not written by a logging result (`API/Account/GoogleRedirects.cs:92-97`); tests `IT/Google/GoogleSecretLogTests.cs:50`, `:153`, `:194` | closed |
| T-03-83 | Information disclosure | a subject, nonce, cookie or the client secret in a log | high | mitigate | `GI/GoogleLog.cs:67-96`; `API/Account/GoogleCallbackLog.cs:21-31` writes the type of an exception only; tests `IT/Google/GoogleSecretLogTests.cs:50` (whole flows at every level), `:77`, `:102`, `GoogleCallbackErrorTests.cs:29`, `:57` | closed |
| T-03-84 | Information disclosure | a password route that differs for a Google-only account | medium | mitigate | `DAL/Accounts/AccountSignInStore.cs:64-76`, `APP/Account/SignUpService.cs:179-189`, `EmailVerificationService.cs:89-97`; tests `IT/Google/GoogleOnlyAccountTests.cs:48`, `:124`, `:187`, `:226` | closed |
| T-03-85 | Information disclosure | a log provider rule turns the request line on again | low | accept | Accepted in `PH/03-23-PLAN.md:206` and logged below as R-03-09. The acceptance has ended with fix WR-01: `HOST/Hosting/HostLogging.cs:53-68` adds the floor under every provider name a rule holds, also after a reload; tests `IT/Google/GoogleSecretLogTests.cs:153` (rows `:150-152`), `:240`; described in `HOST/docs/README.md:45-56` | closed |
| T-03-86 | Information disclosure | a real client secret in a settings file | high | mitigate | The values come from the environment or the user secrets (`HOST/ResumeConstructor.Core.CompositionRoot.csproj:5`, `README.md:144-157`); tests `IT/Hosting/HostSettingsTests.cs:60`, `:248`, `:265` | closed |
| T-03-87 | Information disclosure | a test run sends a developer's real secret | medium | mitigate | All four values are set by `IT/Infrastructure/ResumeApiFactory.cs:200-219` and `FE/playwright.config.ts:48-52`; tests `IT/Hosting/HostSettingsTests.cs:296`, `:308` | closed |
| T-03-88 | Spoofing | a wrong redirect address registered at Google | medium | transfer | Transferred to the owner, who registers the address: `README.md:138-142` gives the exact form and says that Google compares it letter by letter; the code sends that address and no other (`API/Account/GoogleStartEndpoint.cs:78-81`); row 63 of `.planning/QUESTIONS.md` asks for it | closed |
| T-03-89 | Tampering | a second Enter that undoes a change of a way in | low | mitigate | `ACC/use-ways-in.ts:180-189` moves focus to the heading (`ways-in-section.tsx:87`); tests `FE/e2e/google-keyboard.spec.ts:406`, `ways-in-section.test.tsx:411` | closed |
| T-03-SC | Tampering | package installs (25 plan rows, see below) | high | mitigate | Every row verified in the table below; the row of plan 20 was read on its own branch, which is merged | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

### T-03-SC by plan

| Plan | Declared mitigation | Evidence | Status |
|------|---------------------|----------|--------|
| 06 | Two packages approved in the package audit, exact pins, locked restore, vulnerability check | `BE/Directory.Packages.props:30` (`Microsoft.IdentityModel.Protocols.OpenIdConnect` `[8.23.0]`) and `:32` (`Microsoft.Bcl.Cryptography` `[10.0.16]`), the only lines the phase added to the file (commit `758c2fb`); only `GI/` references the first; `GI/packages.lock.json:17-21`, `:83-87`; `BE/Directory.Build.props:15` (lock files), `.github/actions/setup-dotnet/action.yml:16` (locked restore); package audit in `PH/03-RESEARCH.md:221-230`, the advisory in `:191` and `:240`. The second pin is younger than the age rule: row 74 of `.planning/QUESTIONS.md` | closed |
| 01 | No package installed; the lock files change only by project entries | Commit `c7469ab`: the new project's lock file holds the three analyzers every project gets and a project reference | closed |
| 05, 12 | No package installed; `package.json` and the lock file unchanged | Since the base `c129494`, `git log` is empty for `FE/package.json`, `FE/pnpm-lock.yaml` and `FE/pnpm-workspace.yaml` | closed |
| 25 | No package installed; no lock file changes | Commit `77239de` adds the user secrets id to the host project; no lock file in it | closed |
| 02 to 04, 07 to 11, 13 to 19, 21 to 24 | No package installed | Since the base `c129494`, `BE/Directory.Packages.props` changed only in `758c2fb` and the lock files only in `c7469ab` and `758c2fb`; `BE/.config/` and `.github/` did not change | closed |
| 20 | No package installed and no code changed | Not in this tree. Read on its branch at `8b8e163`: no package, lock or project file. Beside the documents it changes code comments and moves helpers of the keyboard tests, so "no code" holds for the product code only | closed; confirm at the merge |

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| R-03-01 | T-03-25 | Somebody who signs up again and again with a victim's unverified address ends every earlier link. The sign-up limit and the mail interval bound it, and a resend after the interval gives a working link. The other choice would let the first signer keep a password on the account (row 76 of `.planning/QUESTIONS.md`). Low severity | The threat register of plan 03-07 (autonomous run); the owner has not signed it off | 2027-01-01 |
| R-03-02 | T-03-43 | The result `account-exists` tells that an address has an account. It is told only to a person for whom Google states that the address is verified (`PH/03-CONTEXT.md:34`, `:38`; row 64). Medium severity | The threat register of plan 03-11 (autonomous run); the owner has not signed it off | 2027-01-01 |
| R-03-03 | T-03-55 | A crafted link can show one of four real texts to a visitor. The texts name no address and offer no action beside the page's own form, and the value leaves the address at once. Low severity | The threat register of plan 03-14 (autonomous run); the owner has not signed it off | 2027-01-01 |
| R-03-04 | T-03-58 | Whoever holds a current session of a Google-only account can add a password, because no password is asked again (`PH/03-CONTEXT.md:45`; row 69). Every other session ends, and the reset link takes the account back. No notice e-mail is sent. Medium severity | The threat register of plan 03-15 (autonomous run); the owner has not signed it off | 2027-01-01 |
| R-03-05 | T-03-63 | The consent page shows the address of a pending sign-up to whoever uses the same browser within fifteen minutes. It holds what the person just chose at the provider. Low severity | The threat register of plan 03-16 (autonomous run); the owner has not signed it off | 2027-01-01 |
| R-03-06 | T-03-67 | `google-in-use` tells that a Google account is linked to some account. It is told only to a signed-in user who just signed in to that Google account, and it names no account (`PH/03-CONTEXT.md:41`). Low severity | The threat register of plan 03-17 (autonomous run); the owner has not signed it off | 2027-01-01 |
| R-03-07 | T-03-68 | Whoever holds a current session can connect a Google account of their own and so keep a way in, because no password is asked again and no notice e-mail is sent (`PH/03-CONTEXT.md:45`; row 69). Every other session ends, and the owner can disconnect Google. Updated after the backend review: the acceptance no longer covers a session that a password reset or another change has ended; the store refuses it. Two limits remain: such a session can still read which ways in the account has until its next stamp check (at most five minutes, R-02-06), and a password reset alone does not remove a link that was made before it (U-03-01). Medium severity | The threat register of plan 03-17 (autonomous run); the owner has not signed it off | 2027-01-01 |
| R-03-08 | T-03-80 | A failed request shows its trace id to the person who made it. The id names one request, holds no secret and is what support asks for. Low severity | The threat register of plan 03-22 (autonomous run); the owner has not signed it off | 2027-01-01 |
| R-03-09 | T-03-85 | An operator's level rule under a named log provider could turn the host's request line, with the code and the state value, on again. The acceptance has ended: since fix WR-01 the floor is set under every provider name, and no level setting brings the line back. The row stays for the record | The threat register of plan 03-23 (autonomous run); the owner has not signed it off | 2027-01-01 |

*Accepted risks do not resurface in future audit runs.*

---

## Unregistered Flags

From the summaries: two flags. `outbound-call-at-start` (`PH/03-08-SUMMARY.md:447`) maps to no threat and is U-03-07
below. `session window` (`PH/03-17-SUMMARY.md:427`) is a case of T-03-68 and was closed by fix CR-01. The summaries of
plans 03, 07, 09, 11, 13, 15, 16, 18, 19 and 22 say "None"; the one of plan 01 names no surface beyond its threat
model; the others have no such section, and plan 20 has no summary yet.

Findings met while reading that no threat id covers. None is a missing declared mitigation and none counts toward
`threats_open`; each needs a decision of the owner or a later phase.

| ID | Finding | Where | Suggested severity | State |
|----|---------|-------|--------------------|-------|
| U-03-01 | A password reset ends every session but leaves a linked Google account in place, so whoever connected it before the reset still opens the account. The same holds without a stolen session: a person whose Google account still counts an address as verified, such as an earlier owner of the mailbox, can sign up with Google for it; the present owner later resets the password and uses the account while that link stays. The account page says "Connected" and not which Google account. Finding IN-06 of the backend review | `DAL/Accounts/AccountLinkStore.cs:171-183`; `ACC/google-row.tsx:46-50` | medium | Open; rows 70 and 79 of `.planning/QUESTIONS.md` hold the default |
| U-03-02 | A session cookie can be written again after a sign-out. The app orders the sign-out and the three changes of the ways in within one tab; an answer that renews the cookie, such as a request for the session or the ways in, a change in another tab, or a callback that still redeems a code (up to ten seconds) can arrive after the sign-out and leave the browser signed in | `FE/src/api/account-calls.ts:83-103`; `API/Session/SessionCookieEvents.cs:56-61`; `API/Account/GoogleCallbackEndpoint.cs:290-297` | low | Open; row 88 of `.planning/QUESTIONS.md`. Matters on a shared computer |
| U-03-03 | A page of another site can send a visitor's browser to the callback. That ends a sign-in that is running there, and twenty such requests use up the callback limit of the visitor's address for ten minutes. Nothing is opened or linked, and the sign-in with a password is not touched. The first half is finding IN-02 of the backend review | `API/Account/GoogleCookies.cs:117-125`; `GoogleCallbackEndpoint.cs:45` | low | Open; the price of a cookie that is used once |
| U-03-04 | The callback's query holds the code and the state value, and the floor of T-03-82 covers the host's own log only. The access log of a proxy in front of the product would hold both. A code works once, for a short time, and only with the verifier and the client secret | Outside the repository | low | Row 80; to settle with the deployment (Phase 34) |
| U-03-05 | The unencrypted key ring (R-02-03, U-02-02) now protects the flow cookie and the pending sign-up cookie too. Whoever copies the database file can make a pending sign-up for any address and subject, beside the session cookies and links it could make before | `API/Account/GoogleCookies.cs:38`, `:202-220`; `DAL/DalRegistration.cs` | medium | Extends U-02-02; row 54; before the first deployment (Phase 33) |
| U-03-06 | With two accounts in two tabs of one browser, a change of a way in acts on the account of the cookie, which may not be the account the tab shows. Finding IN-03 of the frontend review | `ACC/use-ways-in.ts:191-210` | low | Open |
| U-03-07 | The host asks the provider for its documents once at every start. The call sends no secret, follows the `https` rule and is bounded to five seconds | `GI/GoogleWarmUp.cs:50-67`, `:87` | low | Informational |
| U-03-08 | The control of T-03-22 had no test: nothing sent a discovery document that names a plain address under an `https` authority, so a change could have removed the refusal unnoticed | `GI/FactoryDocumentRetriever.cs:38-41`; `ProviderConfigurationCache.cs:163-172` | low | Closed after the audit: `IT/Google/ProviderAddressTests.cs`, one case per address; each fails without the rule |
| U-03-09 | Two edges of the kept configuration. While every reload fails, the old configuration is used with no greatest age, so a key the provider has withdrawn stays trusted. And a load that its own caller cancels records no try, so cancelled starts can each begin a load; the start limit bounds them | `GI/ProviderConfigurationCache.cs:124-133`, `:152-160` | low | Informational |

---

## Notes from the audit

These are observations, not open threats. None blocks.

- **What waited for plan 20.** T-03-74 and T-03-75, and the confirmation of its T-03-SC row. Its branch was read at
  `8b8e163`: the documents it changes describe the rules as the code has them (the linking rule, the stamp check of
  a connect, the limits, the start rules, the log floor), row F-13 keeps its proof, and a search finds no real client
  value. The 35 architecture tests passed on that branch, it is merged as `a4604f3`, and a second search of the merged
  tree found no client value, so both rows are closed.
- **The code of the review fixes, read again.**
  - `AccountLoginStore`: the stamp is compared after the state is judged and right before the write, and the write
    is bound to the row version, so a reset between the read and the write makes the store read and compare again. No
    way around it was found. An outdated session that connects the Google account its account already has gets the
    result `connected` and no cookie; nothing changes.
  - `GoogleCallbackEndpoint`: the state is compared before any work; an unexpected error is logged by its type and
    ends as a redirect with `failed`, with no body.
  - `HostLogging`: the pattern names the whole category twice and is the longest that fits, and the floor is added
    last for no provider and for every named provider, so it wins over every level rule.
  - `ProviderConfigurationCache`: a failed first load is remembered for thirty seconds; see U-03-09 for two edges.
  - `use-google-trip.ts`, `account-calls.ts`, `fresh-after-return.ts`: a page that was left does not pull the browser
    away, a sign-out waits for a running change of a way in, and a page the browser kept shows nothing of an earlier
    account. Text typed into a form stays on a kept page, as the browser does by itself.
- **Residuals of closed threats.**
  - T-03-09, T-03-59: another browser's session lives until its next stamp check, at most five minutes (R-02-06). In
    that time it can read the address and the ways in and change the language, but no way in.
  - T-03-09: a renewal that runs beside a change of a way in can bring the older cookie back. The user of this
    browser is then signed out at the next check; nobody gains access. Finding IN-04 of the backend review.
  - T-03-52: the pending cookie is deleted in the browser, and the stored link stops a second use. When accounts can
    be deleted (Phase 20), a copied pending cookie could make the account again within its fifteen minutes.
- **What only a real Google client can prove.** That Google enforces PKCE and which form of the issuer it sends: row
  77. The code sends PKCE always and accepts both forms of Google's issuer.
- **Document threats have no automated check.** T-03-75 was verified by search; the test of client values reads the
  settings files only. A new document is a review item.
- **Open owner items.** Rows 63 to 88 of `.planning/QUESTIONS.md` hold defaults and inputs the owner has not
  confirmed. The nine accepted risks are not signed off; one of them, R-03-09, has ended.
- **Proofs not run by the audit.** The audit ran no test suite; the full run at the end of the phase confirms them.

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2027-01-01 | 90 | 88 | 2 (T-03-74 low, T-03-75 medium; both wait for plan 20, non-blocking) | Phase security audit (ASVS level 1, block on high), tree `ddb73cc` |
| 2027-01-01 | 90 | 90 | 0 | Second look after the documents of plan 20 were merged, tree `a4604f3` |

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2027-01-01
