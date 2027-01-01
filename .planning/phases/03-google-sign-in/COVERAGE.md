# API Coverage — Google sign-in (OpenID Connect)

> Full coverage by default. Opt-outs are explicit, reasoned decisions.

| capability | decision | reason |
|---|---|---|
| discovery-document | INTEGRATE | |
| authorization-endpoint-code-flow | INTEGRATE | |
| state-nonce-and-pkce-s256 | INTEGRATE | |
| account-chooser-prompt | INTEGRATE | |
| token-endpoint-code-exchange | INTEGRATE | |
| published-key-set | INTEGRATE | |
| id-token-validation | INTEGRATE | |
| claims-sub-email-email-verified | INTEGRATE | |
| provider-error-on-the-redirect | INTEGRATE | |
| userinfo-endpoint | OPT-OUT | not needed: the ID token already carries the subject, the address and the verified flag |
| refresh-tokens-and-offline-access | OPT-OUT | not needed: the product keeps no Google token and calls no Google API after the sign-in |
| token-revocation | OPT-OUT | not needed: no Google token is stored, so there is nothing to revoke |
| profile-scope-and-other-scopes | OPT-OUT | explicitly out of scope: only the identifier is stored; the scopes are openid and email (context decision) |
| implicit-and-hybrid-flows | OPT-OUT | explicitly out of scope: the server runs the code flow as a confidential client (context decision) |
| google-identity-services-script | OPT-OUT | explicitly out of scope: the app loads no script of Google (context decision) |
| hosted-domain-and-login-hint | OPT-OUT | not needed: any Google account may sign in and the account chooser is always shown |
| sign-out-at-the-provider | OPT-OUT | not needed: signing out of the product ends the product's session only |
| security-event-tokens | OPT-OUT | not needed yet: no plan of this version reads account events from Google |
