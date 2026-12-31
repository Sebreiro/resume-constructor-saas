---
phase: "02"
slug: "accounts"
status: verified
verdict: SECURED
threats_total: 129
threats_closed: 129
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
block_on: high
created: "2026-12-31"
---

# Phase 02 — Security

> Per-phase security contract: threat register, accepted risks, and audit trail.

The register holds 128 numbered threats (T-02-01 to T-02-128) and T-02-SC, the supply chain threat that each of the
35 plans states for itself. T-02-SC counts as one threat; its rows are listed in their own table and each was
verified. 118 threats have the disposition mitigate (T-02-SC among them), 11 accept, none transfer. Every threat of
high severity is closed. Evidence was read in the code at ASVS level 1: the control and its proof exist at the cited
place. No test suite was run by the audit. The tree read is the branch `feature/02-accounts` at commit `75c76ab`,
with the fixes of the backend review in it and the fixes of the frontend review not yet in it.

Path prefixes: `BE/` is `src/backend/resume-constructor-core/`, `API/` is `BE/ResumeConstructor.Core.API/`, `APIA/`
is `BE/ResumeConstructor.Core.API.Abstractions/`, `APP/` is `BE/ResumeConstructor.Core.Application/`, `DAL/` is
`BE/ResumeConstructor.Core.DAL/`, `DALA/` is `BE/ResumeConstructor.Core.DAL.Abstractions/`, `HOST/` is
`BE/ResumeConstructor.Core.CompositionRoot/`, `MC/` is `BE/ResumeConstructor.Core.Integration.MailCatcher/`, `IT/`
is `BE/ResumeConstructor.Core.IntegrationTests/`, `AT/` is `BE/ResumeConstructor.Core.ArchitectureTests/`, `FE/` is
`src/frontend/user-app/`, `ACC/` is `FE/src/features/account/`, `PH/` is `.planning/phases/02-accounts/`. A file
name with no folder is in the folder of the file named before it in the same cell.

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| Visitor → account routes | The nine `/api/account/*` routes take untrusted JSON from anybody | Address, password, language, document versions, the account id and token of a link |
| Another site → `/api/` | A page of another origin can make the browser send a request with the user's cookie | The session cookie |
| Backend → browser | The session cookie is the only proof of a session; no answer may tell who has an account | The cookie `rc_session`, the session answer, problem codes |
| Backend → client (errors) | An error answer tells what happened and nothing about the inside | Problem details with a code, field errors and a trace id |
| Application → database | The password reaches the database only as a hash; the queue holds no token, link or address; the key ring is in the same file | Hashes, consents, queue rows, Data Protection keys |
| Queue row → e-mail → mail port | The worker turns a row without secrets into a message with a link; the local adapter writes it to a file | Recipient address, a link with a token |
| Request → link | Nothing of a request may shape a link | `App:PublicAddress` only |
| Operator → host configuration | A host outside Development takes its public address, mail adapter, sender and cookie setting from the operator | Settings |
| Backend → log | The log is read by operators and kept | Method, path, status, duration, ids; no secret |
| `/health` → anybody | The route is open and shows statuses only | Statuses and durations |
| Server answer → web app → page | The app validates every answer and shows codes as its own texts | The session answer, problem codes, field errors |
| E-mail link → page | An account id and a token arrive in the fragment of the address | The token, kept in memory only |
| Address bar → app | The search value `returnTo` can be written by anybody who makes a link | A path of the app |
| Test run → settings, network, disk | Weak values, caught e-mails and saved browser state stay inside the run | Test settings, e-mail files, cookies of test accounts |
| Package feed → build | Two new NuGet packages enter the build | Third-party code |
| Repository documents → readers | A document is read by whoever can read the repository | Example values only |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation (evidence) | Status |
|-----------|----------|-----------|----------|-------------|-----------------------|--------|
| T-02-01 | Information disclosure | the stored password | high | mitigate | `DAL/Accounts/AccountStore.cs:57` hashes with Identity's `PasswordHasher` before the transaction opens and `:274` stores the account through `UserManager.CreateAsync`; the two other writers of the hash use the hasher too (`AccountSignInStore.cs:195-207`, `AccountLinkStore.cs:171-183`); tests `IT/Account/SignUpTests.cs:40`, `IT/Account/AccountStoreTests.cs:98`, `IT/Account/IdentitySettingsTests.cs:34` | closed |
| T-02-02 | Spoofing | two accounts for one address in another letter case | medium | mitigate | `DAL/Accounts/AccountMapping.cs:19-24` (unique indexes on the normalized address and user name), `AccountIdentitySetup.cs:37` (`RequireUniqueEmail`); tests `IT/Account/SignUpTests.cs:66`, `IT/Account/StoredAccountTests.cs:80`, `IT/Account/AccountStoreTests.cs:187` | closed |
| T-02-03 | Tampering | a route that binds a body before its rules exist | medium | accept | Accepted in `PH/02-05-PLAN.md` for the waves before the rules existed and logged below as R-02-01. The acceptance has ended: `APP/Account/SignUpService.cs:113-141` checks every member; `IT/Account/SignUpRulesTests.cs:39-262` | closed |
| T-02-04 | Tampering | a local-only default on a real host | high | mitigate | `HOST/appsettings.json` names no public address, mail adapter, sender or mail folder (`:53-58` is the whole `Mail` section); the local values are only in `HOST/appsettings.Development.json:5-18`; a host without them does not start (`APP/Mail/PublicAddressOptionsValidator.cs:27-39`, `MC/MailCatcherOptionsValidator.cs:18-29`); tests `IT/Hosting/HostSettingsTests.cs:31`, `IT/Mail/MailSettingsTests.cs:29`, `:153`, `IT/Mail/LocalMailCatcherTests.cs:252` | closed |
| T-02-05 | Information disclosure | the session cookie over plain HTTP | high | mitigate | `HOST/appsettings.json:17` (`Session:CookieSecure` is `Always` in the base file); test `IT/Hosting/HostSettingsTests.cs:46`; the start refusal of T-02-79 stands behind it | closed |
| T-02-06 | Denial of service | weak test values on a real host | medium | mitigate | No settings file holds a weak value (`HOST/appsettings.json:22-29`, `:35-52`); the test hosts set theirs with `UseSetting` and the browser run with environment variables (`FE/playwright.config.ts:23-33`); tests `IT/Hosting/HostSettingsTests.cs:83`, `:156` | closed |
| T-02-07 | Information disclosure | the password readable on the screen | low | accept | Accepted in `PH/02-03-PLAN.md` and logged below as R-02-02. The box is not ticked at first: `FE/src/shared/ui/password-field.tsx:27`; test `password-field.test.tsx:14` | closed |
| T-02-08 | Tampering | a pasted password cut by the field | medium | mitigate | No `maxLength` in the product code of `FE/src`; tests `FE/src/shared/ui/password-field.test.tsx:40`, `ACC/reset-password-screen.test.tsx:174`, `ACC/sign-in-screen.test.tsx:240` | closed |
| T-02-09 | Tampering | markup in a translated text | low | mitigate | `FE/src/shared/i18n/rich-text.tsx:90-102` makes elements only of the marks the caller names (`:18` gives them safe names); `instance.ts:59` turns the library's own HTML nodes off; tests `rich-text.test.tsx:126`, `:143` | closed |
| T-02-10 | Tampering | a language code that came from the server | low | mitigate | `FE/src/shared/i18n/instance.ts:127-134` (`adoptLanguage` applies only a language of the app); test `instance.test.tsx:199` | closed |
| T-02-11 | Information disclosure | a text that tells who has an account | medium | mitigate | `FE/src/shared/i18n/locales/en/account.json:40`, `:44`, `:45`, `:46` equal rows 26, 30, 42 and 43 of the contract (`PH/02-UI-SPEC.md:574`, `:578`, `:590`, `:591`); the Spanish texts say the same (`es/account.json:40`, `:44-46`); tests `ACC/sign-up-screen.test.tsx:351`, `ACC/forgot-password-screen.test.tsx:115` | closed |
| T-02-12 | Information disclosure | the Data Protection keys, not encrypted at rest | medium | accept | Accepted in `PH/02-07-PLAN.md` for the local run and logged below as R-02-03. Recorded in `src/backend/docs/decisions/0005-accounts-on-identity-inside-dal.md:53-56`, `:81-87`, `0006-email-through-a-stored-queue-and-a-mail-port.md:66-72` and `DAL/docs/README.md:108`. The code is as accepted: `DAL/DalRegistration.cs:99-104` | closed |
| T-02-13 | Spoofing | a weak password hash | high | mitigate | `DAL/Accounts/AccountIdentitySetup.cs:51-54` (iteration count from `Account:PasswordHashIterations`), `HOST/appsettings.json:22-29` (220000), `AccountStoreOptionsValidator.cs:18-37` (start refused for a count out of range); tests `IT/Account/IdentitySettingsTests.cs:34` (format, HMAC-SHA512 and the count read from the stored hash), `:88`, `IT/Account/AccountSignInStoreTests.cs:315`, `IT/Hosting/HostSettingsTests.cs:83` | closed |
| T-02-14 | Information disclosure | a token or link at rest in the queue | high | mitigate | `DAL/Outbox/OutboxMessage.cs:39-63` has no column for a token, a link or an address; the migrations make no token table; tests `IT/Persistence/TimeConventionTests.cs:128`, `IT/Account/AccountStoreTests.cs:604` | closed |
| T-02-15 | Tampering | a cookie or token of another installation | medium | mitigate | `DAL/DalRegistration.cs:99-104` (application name set, keys in the installation's own database); tests `IT/Persistence/KeyRingTests.cs:45`, `:65` | closed |
| T-02-16 | Information disclosure | links written to files on a real host | high | mitigate | `MC/MailCatcherOptionsValidator.cs:18-29`: the adapter runs only where `Mail:Adapter` names it and a folder is set; the base settings file names neither; tests `IT/Mail/LocalMailCatcherTests.cs:252`, `:273`, `IT/Hosting/HostSettingsTests.cs:31` | closed |
| T-02-17 | Information disclosure | an address or link in a log line of the catcher | high | mitigate | `MC/LocalMailCatcher.cs:62` and `MailCatcherLog.cs:19-23` log the file name only; test `IT/Mail/LocalMailCatcherTests.cs:190` (every logger of the host) | closed |
| T-02-18 | Tampering | a forged header line in a caught e-mail | low | mitigate | `MC/LocalMailCatcher.cs:78-95` (`OneLine` replaces line breaks in the four header values); test `IT/Mail/LocalMailCatcherTests.cs:158` | closed |
| T-02-19 | Information disclosure | caught e-mails on the local disk | low | accept | Accepted in `PH/02-08-PLAN.md` and logged below as R-02-04. `README.md:127-136` says where they are; `.gitignore:3` skips `/.local/` | closed |
| T-02-20 | Information disclosure | exception text in a 400 or 500 answer | high | mitigate | `API/ApiRegistration.cs:178-181` (`ThrowOnBadRequest` off, wired at `:62`), the exception handler before and after routing (`:109`, `:113`), the code by status only (`:162-176`); tests `IT/Http/ProblemCodeTests.cs:113`, `IT/Http/ProblemDetailsTests.cs:51`, `:64`, `:81` | closed |
| T-02-21 | Tampering | an unknown server answer shown raw | medium | mitigate | `FE/src/api/http-client.ts:49-62` reads a problem through the schema and drops a code it does not know; tests `http-client.test.ts:254`, `:268`, `:279` | closed |
| T-02-22 | Repudiation | a failed request that cannot be traced | low | mitigate | The trace id is kept also with an unknown code (`FE/src/api/http-client.ts:49-62`) and carried to the page (`request-display-state.ts:61-73`); tests `http-client.test.ts:223`, `:254`, `request-display-state.test.ts:45`, `:65` | closed |
| T-02-23 | Tampering | a new tab that reaches its opener | medium | mitigate | `FE/src/shared/ui/text-link.tsx:24`, `:48` (`rel="noopener noreferrer"` whatever the caller passes); the only `_blank` of the product code; test `text-link.test.tsx:38` | closed |
| T-02-24 | Information disclosure | a problem text rendered as markup | low | mitigate | `FE/src/shared/ui/form-message.tsx:60-69` renders text nodes; no `dangerouslySetInnerHTML` or `innerHTML` in `FE/src`; test `form-message.test.tsx:79` | closed |
| T-02-25 | Repudiation | an account without a stored acceptance | high | mitigate | `DAL/Accounts/AccountStore.cs:59-84`: one transaction writes the account, the two consent rows, the first queue row and the mail stamp; tests `IT/Account/AccountStoreTests.cs:41`, `:125` | closed |
| T-02-26 | Denial of service | repeated e-mails to one address | medium | mitigate | `DAL/Accounts/AccountMailQueue.cs:86-122` (a stamp per account and kind), `AccountStore.cs:143-171`; tests `IT/Account/AccountStoreTests.cs:355`, `:383`, `:419` | closed |
| T-02-27 | Information disclosure | a token at rest | high | mitigate | `DAL/Accounts/AccountStore.cs:175-202` makes a token when it is asked for and stores nothing; tests `IT/Account/AccountStoreTests.cs:604`, `IT/Persistence/TimeConventionTests.cs:128` | closed |
| T-02-28 | Information disclosure | the hash or the stamp leaving the data access layer | medium | mitigate | `DALA/Account/AccountDto.cs:25-34` has four members (id, address, verified flag, language), mapped at `DAL/Accounts/AccountStore.cs:232-244`; test `IT/Account/AccountStoreTests.cs:249`. The hash never leaves; the stamp leaves only for the session principal (see the notes) | closed |
| T-02-29 | Tampering | one e-mail sent by two passes | medium | mitigate | `DAL/Outbox/OutboxStore.cs:45-55` (conditional take); tests `IT/Outbox/OutboxStoreTests.cs:149`, `:181` | closed |
| T-02-30 | Denial of service | a row stuck as taken | medium | mitigate | `DAL/Outbox/OutboxStore.cs:65-76` (`ReleaseExpiredAsync`); tests `IT/Outbox/OutboxStoreTests.cs:216`, `:252`, `IT/Mail/OutboxRetryTests.cs:227`, `:248` | closed |
| T-02-31 | Denial of service | a row retried for ever | low | mitigate | `DAL/Outbox/OutboxStore.cs:116-125` (park), `APP/Mail/OutboxSender.cs:133-156`; tests `IT/Outbox/OutboxStoreTests.cs:320`, `IT/Mail/OutboxRetryTests.cs:173`, `:202` | closed |
| T-02-32 | Spoofing | a cross-site request with the user's cookie | high | mitigate | `API/Protection/RequestHeaderMiddleware.cs:35-61`, `:63-73`: every request under `/api` that is not GET, HEAD or OPTIONS needs `X-RC-Request: 1` (`APIA/ApiHeaders.cs:11`, `:14`), also on a path with no route; wired at `API/ApiRegistration.cs:114`, before the limiter and authentication; every changing route is under `/api` and the service has no CORS policy; tests `IT/Protection/RequestHeaderTests.cs:39` (every mapped route), `:75`, `:93`, `:140`, `:185` | closed |
| T-02-33 | Denial of service | guessing or flooding from one address | high | mitigate | Six policies (`API/ApiRegistration.cs:215-224`), `API/Protection/ClientAddressLimitPolicy.cs:63-85`, `:92-100`, `SignInLimitPolicy.cs:48-62`, `RateLimitRejection.cs:26-37`; taken by `API/Account/SignUpEndpoint.cs:40`, `SignInEndpoint.cs:46`, `ResendVerificationEndpoint.cs:41`, `ForgotPasswordEndpoint.cs:41`, `VerifyEmailEndpoint.cs:42`, `ResetPasswordEndpoint.cs:46`; numbers in `HOST/appsettings.json:35-52`; body cap `RequestBodyLimitMiddleware.cs:28-75`; tests `IT/Protection/RateLimitTests.cs:51`, `:103`, `:262`, `:291`, `IT/Account/VerifyEmailTests.cs:199`, `IT/Account/ResetPasswordTests.cs:423`, `IT/Protection/RequestBodyLimitTests.cs:34` | closed |
| T-02-34 | Denial of service | many clients behind one proxy | low | accept | Accepted in `PH/02-13-PLAN.md` and logged below as R-02-05. Recorded in `docs/architecture/decisions/0004-error-codes-and-request-protection.md:110-111`, `:154` and `src/backend/docs/code-architecture.md:235-236` | closed |
| T-02-35 | Tampering | a limit switched off by a wrong setting | medium | mitigate | `API/Protection/RateLimitOptionsValidator.cs:20-41`, validated at start (`API/ApiRegistration.cs:183-195`); tests `IT/Protection/RateLimitTests.cs:148`, `:169` | closed |
| T-02-36 | Information disclosure | a server sentence or stack on a page | medium | mitigate | `FE/src/api/request-display-state.ts:12-22`, `:61-73` hold kinds, codes, field errors and a trace id only; tests `request-display-state.test.ts:105`, `:136`, `:143` | closed |
| T-02-37 | Spoofing | the app's own request refused by the cross-site check | low | mitigate | `FE/src/api/transport.ts:38`, `:43`, `:146`: the one transport sends the header on every request; tests `transport.test.ts:43`, `:50` | closed |
| T-02-38 | Repudiation | acceptance of a version the visitor did not see | medium | mitigate | One constant (`FE/src/shared/legal/document-versions.ts:7-10`) is shown on the document pages (`FE/src/features/legal/document-screen.tsx:83-86`) and sent by the form (`ACC/sign-up-form.tsx:163-164`); tests `FE/tooling/document-versions.test.ts:23` (against the backend settings), `FE/src/features/legal/legal-screens.test.tsx:108`, `:112`; the server refuses another version (`IT/Account/SignUpRulesTests.cs:262`) | closed |
| T-02-39 | Spoofing | a draft read as the legal text | low | mitigate | `FE/src/features/legal/document-screen.tsx:60`, `:83-86` (the draft note and the version line); tests `legal-screens.test.tsx:108`, `:112` | closed |
| T-02-40 | Information disclosure | who has an account, through sign-up | high | mitigate | `APP/Account/SignUpService.cs:84-91` gives one outcome for a new and a known address and `:153-166` tells the owner by e-mail; `API/Account/SignUpEndpoint.cs:73-81`; the hash is made before the duplicate check (`DAL/Accounts/AccountStore.cs:57`); tests `IT/Account/SignUpKnownAddressTests.cs:45`, `:70`, `:92`, `:174` | closed |
| T-02-41 | Tampering | takeover by signing up again | high | mitigate | `APP/Account/SignUpService.cs:153-166`: a sign-up for a known address changes nothing of the account; tests `IT/Account/SignUpKnownAddressTests.cs:145`, `IT/Account/AccountStoreTests.cs:75`. The reverse case is U-02-01 below | closed |
| T-02-42 | Repudiation | an account without a valid acceptance | high | mitigate | `APP/Account/SignUpService.cs:59-69` (the rules, then the current versions), `:130-134` (`AcceptsDocuments`); tests `IT/Account/SignUpRulesTests.cs:172`, `:262`, `:304`, `IT/Account/SignUpTests.cs:86` | closed |
| T-02-43 | Denial of service | a flood of sign-ups | medium | mitigate | `API/Account/SignUpEndpoint.cs:40` (limit), `APP/Account/AccountMailRequest.cs:43-54` (mail interval); tests `IT/Account/SignUpKnownAddressTests.cs:199`, `:119` | closed |
| T-02-44 | Tampering | weak passwords | medium | mitigate | `APP/Account/AccountRules.cs:48-61` (lengths from the settings), `HOST/appsettings.json:22-29` (12 to 128), `APP/Account/AccountOptionsValidator.cs:18-30`; tests `IT/Account/SignUpRulesTests.cs:100`, `:117`, `:150`, `:326` | closed |
| T-02-45 | Information disclosure | an unknown address told from a wrong password, by outcome or time | high | mitigate | `DAL/Accounts/AccountSignInStore.cs:52-56` verifies a hash for an unknown address too; `APP/Account/SignInService.cs:44-46`, `:61` give one outcome; tests `IT/Account/AccountSignInStoreTests.cs:97`, `IT/Account/SignInLongValueTests.cs:39`, `:70`, `IT/Account/SignInTests.cs:158`. A residual of about 2 ms is in the notes | closed |
| T-02-46 | Spoofing | guessing against one account | high | mitigate | Lockout from the settings (`DAL/Accounts/AccountIdentitySetup.cs:40-43`, `HOST/appsettings.json:22-29`: 5 tries, 5 minutes), counted and applied at `AccountSignInStore.cs:58-76`; tests `IT/Account/AccountSignInStoreTests.cs:165`, `:243`, `:274`, `:394` | closed |
| T-02-47 | Spoofing | a reset link that is reused or too old | high | mitigate | `DAL/Accounts/AccountLinkStore.cs:67-89`, `:143-150` (the reset provider and purpose), `:171-183` (the new password changes the stamp, so the token dies), `AccountIdentitySetup.cs:68-72` (lifetime), `PasswordResetTokenProvider.cs:14-34`; tests `IT/Account/AccountLinkStoreTests.cs:213`, `:352`, `:381` | closed |
| T-02-48 | Elevation of privilege | a verification token used to reset the password | high | mitigate | Two providers with their own purposes (`DAL/DalRegistration.cs:90-93`, `DAL/Accounts/AccountLinkStore.cs:143-150`); tests `IT/Account/AccountLinkStoreTests.cs:324` (with the token of the other kind), `IT/Account/VerifyEmailTests.cs:109` (with a reset token), `IT/Account/ResetPasswordTests.cs:103` | closed |
| T-02-49 | Information disclosure | why a link is wrong | low | mitigate | One outcome for every bad link (`DALA/Account/LinkOutcome.cs:13-20`, `DAL/Accounts/AccountLinkStore.cs:75-80`); tests `IT/Account/AccountLinkStoreTests.cs:81`, `:324`, `:352` | closed |
| T-02-50 | Spoofing | a link built from the `Host` header | high | mitigate | `APP/Mail/MailLinkBuilder.cs:17-21` takes the base from `App:PublicAddress` only; `PublicAddressOptionsValidator.cs:27-39` refuses a missing address and, outside Development, one that is not https; the backend reads no `Request.Host` and no forwarded header; tests `IT/Mail/OutboxWorkerTests.cs:203`, `IT/Mail/MailSettingsTests.cs:29`, `:54`, `:76` | closed |
| T-02-51 | Information disclosure | a token in a server or proxy log, or in a Referer | high | mitigate | `APP/Mail/MailLinkBuilder.cs:65-69` puts the id and the token into the fragment; `MailLog.cs:32-81` logs ids, the kind and a failure type; tests `IT/Mail/OutboxWorkerTests.cs:233`, `:266` | closed |
| T-02-52 | Information disclosure | a token at rest between the request and the e-mail | high | mitigate | The token is made when the row is sent (`APP/Mail/MailComposer.cs:93-123`, `DAL/Accounts/AccountStore.cs:175-202`); the row holds none (`DAL/Outbox/OutboxMessage.cs:39-63`); tests `IT/Account/AccountStoreTests.cs:604`, `IT/Persistence/TimeConventionTests.cs:128` | closed |
| T-02-53 | Denial of service | a worker that dies on its first failure | medium | mitigate | `APP/Mail/OutboxWorker.cs:65-76`: a failed pass is a warning and the loop goes on; tests `IT/Mail/OutboxWorkerTests.cs:295`, `:326` | closed |
| T-02-54 | Tampering | weak test settings copied into a settings file | medium | mitigate | The weak values exist only as environment variables of the browser run (`FE/playwright.config.ts:23-33`, `:44-46`); `HOST/docs/README.md:146` states the rule; tests `IT/Hosting/HostSettingsTests.cs:83`, `:156` | closed |
| T-02-55 | Information disclosure | a browser test that calls another origin | low | mitigate | `FE/e2e/fixtures.ts:43-53`, `:64-76`, `:92-106` (the guard on every context; a second context is refused without it); tests `FE/e2e/foreign-origin-guard.spec.ts:68`, `:83`, `:121` | closed |
| T-02-56 | Information disclosure | caught e-mails of a test run left on disk | low | mitigate | The mail folder is inside the run's temp folder (`FE/e2e/mail-folder.ts:12`), which is removed when the process ends (`FE/e2e/database-folder.ts:12-18`, `:38-42`); tests `FE/tooling/e2e-database-folder.test.ts:82`, `FE/tooling/e2e-caught-mail.test.ts:200` | closed |
| T-02-57 | Information disclosure | who has an account, through sign-in | high | mitigate | `API/Account/SignInEndpoint.cs:95-105`: a bad body is 400, an unverified address with the right password 403, everything else `401 InvalidCredentials`; `DAL/Accounts/AccountSignInStore.cs:160-188` gives "not verified" only after the right password; tests `IT/Account/SignInTests.cs:139`, `:158`, `:200`, `:249` | closed |
| T-02-58 | Spoofing | the cookie read by script | high | mitigate | `API/Session/SessionCookieSetup.cs:35` (`HttpOnly`); tests `IT/Account/SignInTests.cs:49`, `FE/e2e/session.spec.ts:190` | closed |
| T-02-59 | Information disclosure | the cookie over plain HTTP | high | mitigate | `API/Session/SessionCookieSetup.cs:38` takes `Session:CookieSecure` (`HOST/appsettings.json:17`: `Always`); `SessionOptionsValidator.cs:30-33`; tests `IT/Account/SignInTests.cs:96`, `IT/Hosting/SessionStartupTests.cs:29`, `:45`, `:98` | closed |
| T-02-60 | Spoofing | password guessing | high | mitigate | The lockout (`DAL/Accounts/AccountSignInStore.cs:58-76`) and the limit per client address (`API/Account/SignInEndpoint.cs:46`, `API/Protection/SignInLimitPolicy.cs:48-62`); tests `IT/Account/SignInTests.cs:249`, `:277`, `:312` (a locked account refuses the right password), `:345` (429), `:376`. Since the review fix a locked account answers 401, not 429 (see the notes) | closed |
| T-02-61 | Spoofing | a cross-site sign-in | medium | mitigate | The header check covers the route (`API/Protection/RequestHeaderMiddleware.cs:35-61`) and the cookie is `SameSite=Lax` (`API/Session/SessionCookieSetup.cs:36`); tests `IT/Protection/RequestHeaderTests.cs:39`, `IT/Account/SignInTests.cs:49` | closed |
| T-02-62 | Elevation of privilege | session fixation | low | mitigate | `API/Account/SignInEndpoint.cs:82-93` makes a new principal and a new cookie at every sign-in; the server keeps no session id that a visitor could bring (`API/Session/SessionAuthentication.cs:35-45`, `:57-65`); tests `IT/Account/SignInTests.cs:49`, `IT/Account/SessionTests.cs:77`, `IT/Session/SessionStampTests.cs:191` | closed |
| T-02-63 | Denial of service | a failing adapter that makes the worker spin | medium | mitigate | `APP/Mail/OutboxSender.cs:133-156` (a growing delay, then parking), `RetryDelay.cs:20-29`; tests `IT/Mail/OutboxRetryTests.cs:50`, `:62`, `:102`, `:173`, `:202` | closed |
| T-02-64 | Information disclosure | the adapter's exception text in a log | medium | mitigate | `APP/Mail/OutboxSender.cs:110-131`: only the send is inside the catch and `:124` logs the type of the exception; tests `IT/Mail/OutboxRetryTests.cs:272`, `IT/Mail/OutboxComposeFailureTests.cs:42` | closed |
| T-02-65 | Denial of service | the mail adapter taking `/health` to 503 | medium | mitigate | `MC/MailCatcherHealthCheck.cs:45` (tag `non-critical`); tests `IT/Health/HealthEndpointTests.cs:106`, `:244` | closed |
| T-02-66 | Information disclosure | `/health` naming the mail folder | low | mitigate | `MC/MailCatcherHealthCheck.cs:34` gives no description, exception or data; tests `IT/Health/HealthEndpointTests.cs:200`, `:106` (asserts at `:128` that the body does not name the file) | closed |
| T-02-67 | Elevation of privilege | a protected route without a session | high | mitigate | `API/Account/LanguageEndpoint.cs:43` (`RequireAuthorization`, the one protected route), `:90-101`; `API/Session/SessionCookieEvents.cs:72-76`; tests `IT/Account/LanguageTests.cs:113`, `:132`, `:153`, `IT/Session/SessionStampTests.cs:71` | closed |
| T-02-68 | Information disclosure | a cached session answer | medium | mitigate | `API/Account/SessionEndpoint.cs:64` (`Cache-Control: no-store`); test `IT/Account/SessionTests.cs:143` | closed |
| T-02-69 | Information disclosure | a redirect or an HTML answer | low | mitigate | `API/Session/SessionCookieEvents.cs:72-76` (401) and `:81-85` (403) in place of a redirect; tests `IT/Account/LanguageTests.cs:113`, `IT/Account/SignInTests.cs:423` | closed |
| T-02-70 | Spoofing | a cross-site sign-out or language change | medium | mitigate | `API/Protection/RequestHeaderMiddleware.cs:35-61`; tests `IT/Account/SessionTests.cs:202`, `IT/Account/LanguageTests.cs:174` | closed |
| T-02-71 | Information disclosure | the account id or the stamp in the session answer | low | mitigate | `APIA/Account/SessionResponseDto.cs:26`, `:32`, `:38` (state, address, language); `API/Account/SessionEndpoint.cs:71-90`; tests `IT/Account/SessionTests.cs:41`, `:59` | closed |
| T-02-72 | Information disclosure | who has an account, through send-again | high | mitigate | `APP/Account/EmailVerificationService.cs:65-88` gives one answer for an unknown, an unverified and a verified address; `API/Account/ResendVerificationEndpoint.cs:63-72`; tests `IT/Account/ResendVerificationTests.cs:72`, `:94`, `:118` | closed |
| T-02-73 | Denial of service | a flood of verification e-mails | medium | mitigate | `API/Account/ResendVerificationEndpoint.cs:41` (limit), `APP/Account/AccountMailRequest.cs:43-54`, `DAL/Accounts/AccountMailQueue.cs:86-122`; tests `IT/Account/ResendVerificationTests.cs:146`, `:225` | closed |
| T-02-74 | Spoofing | a forged or foreign verification token | high | mitigate | `DAL/Accounts/AccountLinkStore.cs:38-52`, `LinkToken.cs:36-63`, `API/Account/VerifyEmailEndpoint.cs:57-72`; tests `IT/Account/VerifyEmailTests.cs:109`, `IT/Account/AccountLinkStoreTests.cs:81`, `:106` | closed |
| T-02-75 | Elevation of privilege | a verification link that signs in | medium | mitigate | `API/Account/VerifyEmailEndpoint.cs:57-72` signs nobody in; test `IT/Account/VerifyEmailTests.cs:148` | closed |
| T-02-76 | Information disclosure | which part of a link is wrong | low | mitigate | `API/Account/VerifyEmailEndpoint.cs:71` (the one code `LinkInvalid`); test `IT/Account/VerifyEmailTests.cs:109` | closed |
| T-02-77 | Elevation of privilege | a stolen session that survives a reset | high | mitigate | `API/Session/SessionCookieEvents.cs:49-67` compares the stamp, rejects and signs out; `:91-95` (interval); `DAL/Accounts/AccountLinkStore.cs:171-183` changes the stamp; tests `IT/Session/SessionStampTests.cs:45`, `:71` | closed |
| T-02-78 | Elevation of privilege | the window between a reset and the next stamp check | low | accept | Accepted in `PH/02-24-PLAN.md` and logged below as R-02-06. The window is `Session:StampCheckInterval` (`HOST/appsettings.json:19`, 5 minutes); `IT/Session/SessionStampTests.cs:98` shows it; `HOST/docs/README.md:138` states it | closed |
| T-02-79 | Information disclosure | the cookie over HTTP in production | high | mitigate | `API/Session/SessionOptionsValidator.cs:30-33`: outside Development a value other than `Always` refuses the start; tests `IT/Hosting/SessionStartupTests.cs:29`, `:45`, `:61`, `:98` | closed |
| T-02-80 | Spoofing | a session that never ends | medium | mitigate | `API/Session/SessionCookieSetup.cs:39-40` (lifetime and sliding renewal), `HOST/appsettings.json:18` (30 days), `SessionOptionsValidator.cs:35-43`; tests `IT/Session/SessionLifetimeTests.cs:37`, `:56`, `:78`, `IT/Account/SignInTests.cs:449` | closed |
| T-02-81 | Tampering | a cookie of another deployment | medium | mitigate | `DAL/DalRegistration.cs:99-104`; tests `IT/Session/SessionLifetimeTests.cs:126`, `:149` | closed |
| T-02-82 | Information disclosure | who has an account, through forgot-password | high | mitigate | `APP/Account/PasswordResetService.cs:51-74`, `API/Account/ForgotPasswordEndpoint.cs:62-70`; tests `IT/Account/ForgotPasswordTests.cs:99`, `:121`, `FE/e2e/password-reset.spec.ts:252`. A residual of about 2 ms is in the notes | closed |
| T-02-83 | Spoofing | a reset link used twice | high | mitigate | `DAL/Accounts/AccountLinkStore.cs:67-89`, `:143-150`, `:171-183`; `API/Account/ResetPasswordEndpoint.cs:92`; tests `IT/Account/ResetPasswordTests.cs:66`, `:372`, `IT/Account/AccountLinkStoreTests.cs:213`, `:381` | closed |
| T-02-84 | Elevation of privilege | a stolen session that survives the owner's reset | high | mitigate | `DAL/Accounts/AccountLinkStore.cs:171-183`, `API/Session/SessionCookieEvents.cs:49-67`; tests `IT/Account/ResetPasswordTests.cs:287`, `IT/Session/SessionStampTests.cs:45`, `FE/e2e/password-reset.spec.ts:214` | closed |
| T-02-85 | Denial of service | a flood of reset e-mails | medium | mitigate | `API/Account/ForgotPasswordEndpoint.cs:41` (limit), `APP/Account/AccountMailRequest.cs:43-54`; tests `IT/Account/ForgotPasswordTests.cs:150`, `:240` | closed |
| T-02-86 | Information disclosure | an address, password or token in a log | high | mitigate | The request log holds method, path, status and duration (`API/ApiRegistration.cs:143-150`); secrets travel in the body, never in a path or query; none of the seven log messages of the product code takes an address, a password or a token; tests `IT/Account/SecretLogTests.cs:43` (every level, sign-up to sign-out), `:68` | closed |
| T-02-87 | Elevation of privilege | a reset link that signs in | medium | mitigate | `API/Account/ResetPasswordEndpoint.cs:78-85` signs out and never in; test `IT/Account/ResetPasswordTests.cs:188` | closed |
| T-02-88 | Information disclosure | a password or token in the query cache | medium | mitigate | `FE/src/api/account-calls.ts:29` (`retry: false`, `gcTime: 0` on every call); tests `account-calls.test.ts:184`, `:295` | closed |
| T-02-89 | Spoofing | a stale "signed in" | low | mitigate | A 401 marks the session stale (`FE/src/app/query-client.ts:18-22`, `:33-41`); sign-out sets signed out (`FE/src/api/account-calls.ts:119-126`); tests `FE/src/app/query-client.test.tsx:77`, `:88`, `:99`, `FE/src/api/account-calls.test.ts:253`, `:263` | closed |
| T-02-90 | Tampering | mock handlers shipped to users | medium | mitigate | Mocks load by dynamic import only (`FE/src/api/account-mock-scenarios.ts:307-308`, `mock-scenarios.ts:73-74`, `mock-worker.ts:65`); `FE/tooling/check-dist.ts:10`, `:18-36` scans the bundle and `FE/package.json:28`, `:33` runs it after the build; tests `FE/tooling/proofs/pipeline-checks.test.ts:162`, `:172` | closed |
| T-02-91 | Information disclosure | server text shown on a page | low | mitigate | `ACC/form-texts.ts:116-124` maps codes to keys of the app's texts and `:238` (`toFormProblem`) gives keys only; tests `form-texts.test.ts:169`, `:199`, `use-form-request.test.tsx:206`, `:240` | closed |
| T-02-92 | Information disclosure | a password echoed or kept in hook state | medium | mitigate | `ACC/use-form-request.ts:137-142`: the hook takes a function to run, not the values; tests `ACC/sign-in-screen.test.tsx:240`, `:265`, `ACC/use-form-request.test.tsx:240` | closed |
| T-02-93 | Tampering | the checks of the browser trusted | low | accept | Accepted in `PH/02-27-PLAN.md` and logged below as R-02-07. The server applies every rule again: `APP/Account/SignUpService.cs:113-141` | closed |
| T-02-94 | Tampering | an address with markup in the inbox view | medium | mitigate | `ACC/inbox-view.tsx:133` renders the address as text; test `inbox-view.test.tsx:137` | closed |
| T-02-95 | Information disclosure | a page that tells whether an address has an account | medium | mitigate | One result view for every address; tests `ACC/sign-up-screen.test.tsx:351`, `ACC/forgot-password-screen.test.tsx:115`; texts as in T-02-11 | closed |
| T-02-96 | Information disclosure | a document tab that reaches its opener | low | mitigate | `ACC/sign-up-form.tsx:193` uses `TextLink` with `newTab` (T-02-23); tests `ACC/sign-up-screen.test.tsx:441`, `FE/e2e/sign-up.spec.ts:87` | closed |
| T-02-97 | Repudiation | an account without a recorded acceptance | medium | mitigate | `ACC/sign-up-form.tsx:87-90` fails the form without the tick and `:158-164` sends the tick with the versions; tests `ACC/sign-up-screen.test.tsx:212`, `FE/e2e/sign-up.spec.ts:65`; the server refuses too (`IT/Account/SignUpRulesTests.cs:172`). A pending frontend fix touches this (see the notes) | closed |
| T-02-98 | Information disclosure | which of address and password is wrong | medium | mitigate | One text for the one code (`ACC/form-texts.ts:119`, `FE/src/shared/i18n/locales/en/account.json:27`); test `ACC/sign-in-screen.test.tsx:283` | closed |
| T-02-99 | Tampering | an address with markup on the account page | medium | mitigate | `ACC/account-screen.tsx:145-151` renders the address as text; test `account-screen.test.tsx:199` | closed |
| T-02-100 | Information disclosure | the password kept in page state | low | mitigate | `FE/src/api/account-calls.ts:29`; test `ACC/sign-in-screen.test.tsx:265`. A pending frontend fix touches the same file (see the notes) | closed |
| T-02-101 | Spoofing | the account page trusted as a guard | low | accept | Accepted in `PH/02-29-PLAN.md` and logged below as R-02-08. The server decides: `API/Account/LanguageEndpoint.cs:43`; `IT/Account/LanguageTests.cs:113` | closed |
| T-02-102 | Information disclosure | the token in the address bar, the history or a Referer | high | mitigate | The link carries the token in the fragment (`APP/Mail/MailLinkBuilder.cs:65-69`); `ACC/link-fragment.ts:61-73` reads it once and removes every fragment with a replacing move; tests `ACC/link-fragment.test.tsx:130`, `:147`, `:172`, `ACC/verify-email-screen.test.tsx:367`, `ACC/reset-password-screen.test.tsx:201`, `:383`. A residual and a pending frontend fix are in the notes | closed |
| T-02-103 | Information disclosure | the token in storage or the query cache | medium | mitigate | `ACC/link-fragment.ts:61-73` keeps the values in component state only; calls keep nothing (`FE/src/api/account-calls.ts:29`); the only storage use of the product code is the language (`FE/src/shared/i18n/instance.ts:20`); tests `ACC/link-fragment.test.tsx:182`, `FE/src/api/account-calls.test.ts:295`, `FE/e2e/session.spec.ts:215` | closed |
| T-02-104 | Tampering | a fragment with unexpected content | low | mitigate | `ACC/link-fragment.ts:41-47` takes the two named parts and nothing else; the values are sent, never rendered; tests `ACC/link-fragment.test.tsx:106`, `:123`, `:172` | closed |
| T-02-105 | Spoofing | a link that makes the page act without the user | low | accept | Accepted in `PH/02-30-PLAN.md` and logged below as R-02-09. Verifying signs nobody in (`IT/Account/VerifyEmailTests.cs:148`); the reset page sends only on submit (`ACC/reset-password-screen.test.tsx:156`) | closed |
| T-02-106 | Spoofing | an open redirect through `returnTo` | high | mitigate | `FE/src/app/return-path.ts:6-14`, `:36`: the value must equal one of the app's own pages; used at `session-guards.tsx:67`; tests `return-path.test.ts:16` (foreign and malformed values), `:40`, `session-guards.test.tsx:146` | closed |
| T-02-107 | Elevation of privilege | the route guard taken for access control | low | accept | Accepted in `PH/02-31-PLAN.md` and logged below as R-02-10. The server refuses: `API/Account/LanguageEndpoint.cs:43`; `IT/Account/LanguageTests.cs:113`, `:132` | closed |
| T-02-108 | Information disclosure | account content shown for a moment | low | mitigate | `FE/src/app/session-guards.tsx:46-51`; the page shows the address only when the session says signed in (`ACC/account-screen.tsx:162`, `:200`); tests `FE/src/app/session-guards.test.tsx:84`, `ACC/account-screen.test.tsx:134`, `:295` | closed |
| T-02-109 | Denial of service | a loop of session requests | low | mitigate | `FE/src/app/query-client.ts:33-41` leaves the session query's own failure out; `FE/src/api/session-query.ts:40`, `:52-53`; tests `FE/src/app/query-client.test.tsx:77`, `:134`, `FE/src/api/session-query.test.ts:90` | closed |
| T-02-110 | Spoofing | a failed sign-out that says nothing | medium | mitigate | `FE/src/app/sign-out-button.tsx:33-39`, `:63-68` show the failure; `FE/src/api/account-calls.ts:119-126` sets signed out only on success; tests `FE/src/app/sign-out.test.tsx:181`, `:216` | closed |
| T-02-111 | Spoofing | a cross-site sign-out or language change from the header | low | mitigate | Both go through the one transport with the header (`FE/src/api/transport.ts:38`, `:43`, `:146`); the server refuses without it (`IT/Account/SessionTests.cs:202`, `IT/Account/LanguageTests.cs:174`) | closed |
| T-02-112 | Information disclosure | the address in the header or a link | low | mitigate | The header shows fixed texts (`FE/src/app/account-nav.tsx:92-102`, `sign-out-button.tsx:82`); test `sign-out.test.tsx:146` | closed |
| T-02-113 | Spoofing | an e-mail link to another host followed by a test | high | mitigate | `FE/e2e/account.ts:165-167` asserts the origin of the link before it is opened; the backend builds links from the setting only (T-02-50); tests `FE/e2e/sign-up.spec.ts:122`, `FE/e2e/password-reset.spec.ts:161`, `IT/Mail/OutboxWorkerTests.cs:203` | closed |
| T-02-114 | Repudiation | an account without acceptance through the real form | medium | mitigate | `FE/e2e/sign-up.spec.ts:65` (no request leaves without the tick); `IT/Account/SignUpRulesTests.cs:172`. Same pending frontend fix as T-02-97 | closed |
| T-02-115 | Information disclosure | a browser test that calls a third party | low | mitigate | `FE/e2e/fixtures.ts:43-53`; every spec takes `test` from `./fixtures.ts`; tests `FE/e2e/foreign-origin-guard.spec.ts:68`, `FE/e2e/session.spec.ts:175` | closed |
| T-02-116 | Information disclosure | a real address or secret in a document | low | mitigate | The documents hold only `ada@example.test`, `no-reply@app.test` and `no-reply@resume-constructor.localhost`; a search of every Markdown file for a token, a protected value, a key element or a link fragment with an id finds nothing. Checked by search; no automated check exists | closed |
| T-02-117 | Tampering | a document that tells an operator to weaken a setting | medium | mitigate | `HOST/docs/README.md:105-117` lists what a host must be given and must not weaken (`:115`: `Session:CookieSecure` stays `Always`), `:146`; `README.md:95-104` changes a number for one run by an environment variable; the start refusals stand behind it (`IT/Hosting/SessionStartupTests.cs:29`, `IT/Mail/MailSettingsTests.cs:76`) | closed |
| T-02-118 | Information disclosure | a saved browser state in the repository | low | mitigate | `FE/e2e/session.spec.ts:116-120` keeps the storage state in memory, with no path; no such file is tracked; tests `FE/e2e/session.spec.ts:158`, `FE/e2e/foreign-origin-guard.spec.ts:100` | closed |
| T-02-119 | Elevation of privilege | a session that survives sign-out or a reset in a real browser | high | mitigate | `FE/e2e/session.spec.ts:241`, `:261`, `FE/e2e/password-reset.spec.ts:214`, `:235`, in the three engines of `FE/playwright.config.ts:80-93` | closed |
| T-02-120 | Spoofing | a reset link that works twice in a browser | high | mitigate | `FE/e2e/password-reset.spec.ts:189` | closed |
| T-02-121 | Tampering | the short stamp interval of the tests copied | low | accept | Accepted in `PH/02-35-PLAN.md` and logged below as R-02-11. The value exists only at `FE/playwright.config.ts:44-46` | closed |
| T-02-122 | Information disclosure | a sign-in window shorter than the lockout | medium | mitigate | `API/Protection/RateLimitOptionsValidator.cs:33-36`, `:69-72` refuse the start; `SignInLimitPolicy.cs:48-62` (sliding window, ten segments); tests `IT/Protection/RateLimitTests.cs:191`, `:215`, `:236`, `IT/Hosting/HostSettingsTests.cs:101`, `IT/Account/SignInTests.cs:376` | closed |
| T-02-123 | Repudiation | a refused request with no trace in the log | low | mitigate | The request log runs before the header check and the limiter (`API/ApiRegistration.cs:112`, `:143-150`); tests `IT/Protection/RequestHeaderTests.cs:110`, `IT/Protection/RateLimitTests.cs:319` | closed |
| T-02-124 | Information disclosure | a locked account told from an unknown address | medium | mitigate | `DAL/Accounts/AccountSignInStore.cs:58-62`: a locked account costs one hash, stores nothing and is rejected like an unknown address; tests `IT/Account/SignInTests.cs:249`, `:277`, `:312`, `IT/Account/AccountSignInStoreTests.cs:198` | closed |
| T-02-125 | Elevation of privilege | parts of Identity that nobody reviewed | medium | mitigate | `DAL/DalRegistration.cs:90-93` registers `AddIdentityCore` with the EF Core stores and the token providers only; no roles, sign-in manager, Identity cookie scheme or Identity endpoint in `BE/`; tests `IT/OpenApi/ApiContractTests.cs:228`, `:243` | closed |
| T-02-126 | Information disclosure | a key, token, link or address copied into a document | low | mitigate | Same search as T-02-116: nothing found. Checked by search; no automated check exists | closed |
| T-02-127 | Repudiation | the reason for the queue and the mail port lost | low | mitigate | `src/backend/docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md` (`:3` status, `:5`, `:23`, `:56`), linked from `src/backend/AGENTS.md:63`; tests `AT/Documentation/DecisionRecordTests.cs:21`, `AT/Documentation/AgentIndexTests.cs:61` | closed |
| T-02-128 | Elevation of privilege | the browser that did the reset stays signed in | medium | mitigate | `API/Account/ResetPasswordEndpoint.cs:78-85` signs out with the answer; tests `IT/Account/ResetPasswordTests.cs:225`, `:256`, `FE/e2e/password-reset.spec.ts:235` | closed |
| T-02-SC | Tampering | package installs (35 plan rows, see below) | high | mitigate | Every row verified in the table below | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

### T-02-SC by plan

| Plan | Declared mitigation | Evidence | Status |
|------|---------------------|----------|--------|
| 01 | Two Microsoft packages with exact pins, committed lock files, locked restore | `BE/Directory.Packages.props:18` (`Microsoft.AspNetCore.Identity.EntityFrameworkCore` `[10.0.16]`) and `:20` (`Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` `[10.0.16]`), the only lines the phase added to the file (commit `c8391a4`); referenced only by `DAL/ResumeConstructor.Core.DAL.csproj:6-7`; `DAL/packages.lock.json:11-14`, `:20-23`; `BE/Directory.Build.props:15`; `.github/actions/setup-dotnet/action.yml:16` (`--locked-mode`); the package audit is `PH/02-RESEARCH.md:192` | closed |
| 08 | No package installed; the lock files change only by the framework, the analyzers and project references | Commits `865cfb6` and `eb62727`: two new projects whose lock files hold the three analyzer packages and project references only | closed |
| 18 | No package installed; the lock files change only by a project reference | Commit `c364d52`: the reference to `Integration.Abstractions` only | closed |
| 02 to 07, 09 to 17, 19 to 35 | No package installed | Since the base `fa36a86`, `BE/Directory.Packages.props` changed only in `c8391a4` and the lock files only in the four commits named above; `BE/.config/dotnet-tools.json` and `.github/` did not change; `git log fa36a86..HEAD` is empty for `FE/package.json`, `FE/pnpm-lock.yaml` and `FE/pnpm-workspace.yaml` | closed |

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| R-02-01 | T-02-03 | For the waves before the rules existed, the sign-up route bound a body with no rules. The acceptance has ended: the use case checks every member (`APP/Account/SignUpService.cs:113-141`) and the header check covers the route | The threat register of plan 02-05 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-02 | T-02-07 | "Show password" makes the password readable when the user ticks the box. The box is unticked at first and the user decides; the UI contract asks for it (`PH/02-UI-SPEC.md:288`). Low severity | The threat register of plan 02-03 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-03 | T-02-12 | The Data Protection keys are stored in the database file and are not encrypted at rest. Accepted for the local run only: whoever copies the file can make session cookies and link tokens. Records 0005 and 0006 say so and leave the encryption to the production host (rows 36 and 54 of `.planning/QUESTIONS.md`). Nothing refuses the start of a host outside Development with such a key ring (U-02-02) | The threat register of plan 02-07 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-04 | T-02-19 | The local mail adapter writes each e-mail, with its link, into `.local/mail/`. Local run only: git skips the folder, the README names it, and the adapter runs only where a host names it (T-02-16). Low severity | The threat register of plan 02-08 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-05 | T-02-34 | The client address is the address of the connection, so every client behind one reverse proxy shares one limit until the service reads the forwarded address. Accepted for the local run; reading the forwarded address comes with the proxy (`PH/02-CONTEXT.md:89`, `:191`). Low severity | The threat register of plan 02-13 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-06 | T-02-78 | After a reset, a session of another browser lives until its next stamp check, at most `Session:StampCheckInterval` (5 minutes). The browser that did the reset is signed out at once (T-02-128). Checking on every request would cost one read of the account per request. Low severity | The threat register of plan 02-24 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-07 | T-02-93 | The checks of the browser are a help for the user and can be skipped by anybody; the server applies every rule again (`IT/Account/SignUpRulesTests.cs:39-262`). Low severity | The threat register of plan 02-27 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-08 | T-02-101 | The account page is no guard: it shows what the session answer holds, and the server decides what is allowed. Low severity | The threat register of plan 02-29 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-09 | T-02-105 | The verification page sends its request by itself when a link is opened (`ACC/verify-email-screen.tsx:55-81`). A verified address is the only effect and nobody is signed in; the reset page sends nothing until the user submits. Low severity | The threat register of plan 02-30 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-10 | T-02-107 | The route guards of the app are a convenience and can be skipped in the browser; the one protected route refuses on the server. A new protected route must take `RequireAuthorization`. Low severity | The threat register of plan 02-31 (autonomous run); the owner has not signed it off | 2026-12-31 |
| R-02-11 | T-02-121 | The browser tests run with a stamp interval of one second, as an environment variable of the run. No settings file holds it; the base file says 5 minutes (`HOST/appsettings.json:19`). Low severity | The threat register of plan 02-35 (autonomous run); the owner has not signed it off | 2026-12-31 |

*Accepted risks do not resurface in future audit runs.*

---

## Unregistered Flags

None from the summaries. Fourteen summaries have a "Threat Flags" section (plans 09, 13, 20, 22, 24, 26 to 33 and
35) and each says "None"; the other summaries have no such section.

Findings met while reading that no threat id covers. None is a missing declared mitigation and none counts toward
`threats_open`; each needs a decision of the owner or a later phase.

| ID | Finding | Where | Suggested severity | State |
|----|---------|-------|--------------------|-------|
| U-02-01 | An account that somebody else made for an address, and that is not verified, keeps that person's password when the owner of the address signs up and verifies: the sign-up for a known address changes nothing (the rule that closes T-02-41), so the first signer can sign in to the verified account until the owner resets the password. Finding M3 of the backend review | `APP/Account/SignUpService.cs:153-166` | medium | Not fixed; row 57 of `.planning/QUESTIONS.md` holds the default |
| U-02-02 | Outside Development nothing refuses a start with a key ring that is not encrypted at rest. T-02-12 accepts the unencrypted keys for the local run only. Finding M6 of the backend review | `DAL/DalRegistration.cs:99-104` | medium | Not fixed; rows 36 and 54; to settle before the first deployment (Phase 33) |
| U-02-03 | On PostgreSQL two sign-ups for one address at the same moment may meet the unique index in another way than on SQLite. Finding L1 of the backend review | `DAL/Accounts/AccountStore.cs:59-84` | low | Open; row 48; Phase 33 |
| U-02-04 | `/health` is open, has no limit and now touches the file system at each call: the mail check makes the configured folder when it is missing. The path comes from the configuration only | `MC/MailCatcherHealthCheck.cs`; `PH/02-21-SUMMARY.md:420-421` | low | Informational |
| U-02-05 | The low findings L2, L5 and L7 of the backend review (the size of a worker pass, no cap of queue rows per account, the language code with a region) stay open with their defaults | row 59 of `.planning/QUESTIONS.md` | low | Open |

## Notes from the audit

These are observations, not open threats. None blocks.

- **Where the code differs from the declared mitigation.**
  - T-02-60 and T-02-124: the plan answered a locked account with 429. Since the fix of review finding H1 a locked
    account answers `401 InvalidCredentials`, exactly as an unknown address; the lockout itself still refuses the
    right password. The 429 of the route comes only from the limit per client address. This closes T-02-124 more
    fully than declared; `docs/architecture/decisions/0004-error-codes-and-request-protection.md:117-119` records it.
  - T-02-33: six policies, not four (the two routes that use a link got limits), IPv6 clients count by their /64
    network, and a body over 16384 bytes answers 413.
  - T-02-01: the hash is made by the hasher before the transaction and stored by `CreateAsync` without a second
    hashing.
  - T-02-28: the security stamp leaves the data access layer through `PasswordCheckResultDto` and
    `GetSecurityStampAsync`, because the session principal needs it. `AccountDto` holds no stamp and no hash.
  - T-02-119: the browser tests run in three engines, not two.
- **Frontend threats that depend on a fix not yet in this tree.** All are closed on the tree as it is; verify them
  again when the fixes of the frontend review land.
  - T-02-102, T-02-103, T-02-104 (finding WR-04, `ACC/link-fragment.ts:61-73`): today a fragment that arrives later
    is removed and not used. The fix will read it; the removal with a replacing move and the state-only storage
    must stay, and `ACC/link-fragment.test.tsx:130-182` must still pass.
  - T-02-97, T-02-114 (finding IN-05, `ACC/sign-up-screen.tsx:37`): "Use another address" brings the form back with
    the consent box ticked. No request leaves without a tick and the server refuses one, so the threat is closed;
    the fix should bring the box back unticked.
  - T-02-88, T-02-89, T-02-100 (finding WR-02, `FE/src/api/account-calls.ts:103-110`): the fix changes the sign-in
    call. The setting of `:29` must stay on every call.
  - T-02-110 (finding IN-09): a neighbouring test of the sign-out has a weak wait; the two cited proofs do not
    depend on it.
- **Residuals of high threats.**
  - Time (T-02-40, T-02-45, T-02-72, T-02-82): a known address answers about 2 ms later than an unknown one on
    sign-in and forgot-password, because something is stored for it. The declared mitigation, one outcome and equal
    hash work, is in place. Finding M2 of the backend review; row 56 of `.planning/QUESTIONS.md` accepts it for v1
    by default.
  - History list (T-02-102): a link that was opened and not used stays in the browser's own list of visited
    addresses with its token; no code of the page can remove it. A reset token lives one hour and works once.
    Finding IN-07 of the frontend review; row 60.
- **A log line with an exception object.** `APP/Mail/MailLog.cs` logs the exception of a failed pass of the worker
  as an object. That is a failure of the store, not of the mail adapter (T-02-64 logs the type only), and EF Core
  does not write parameter values into its exceptions here; a new store call with an address in an exception
  message would need a look.
- **The e2e guard is still opt-in (T-02-55, T-02-115).** No tool fails a spec that imports `test` from
  `@playwright/test` instead of `e2e/fixtures.ts`. All specs comply today.
- **Document threats have no automated check (T-02-116, T-02-117, T-02-126).** They were verified by search and by
  reading; a new document is a review item.
- **Open owner items.** Rows 36, 48, 54, 55, 56, 57, 58, 59 and 60 of `.planning/QUESTIONS.md` hold defaults the
  owner has not decided; row 39 is outdated by row 55. The eleven accepted risks are not signed off.
- **Proofs not run by the audit.** The audit ran no test suite; the full run at the end of the phase confirms them.

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2026-12-31 | 129 | 129 | 0 | Phase security audit (ASVS level 1, block on high), tree `75c76ab` |

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-12-31
