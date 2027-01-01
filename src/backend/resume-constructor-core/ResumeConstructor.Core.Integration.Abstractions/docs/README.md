# ResumeConstructor.Core.Integration.Abstractions

## Responsibility

The ports of the integrations: the interfaces through which the application layer reaches a service outside the
product. Today it holds two ports:

- `IMailSender` in `Mail/`, which sends one e-mail, and its DTO `MailMessageDto`: the recipient, the sender name,
  the sender address, the subject, the language code and the body, all plain text.
- `IIdentityProvider` in `Identity/`, which reaches an identity provider that says who a person is. `StartAsync`
  takes the absolute redirect address and answers `IdentityRequestDto`: the address the browser goes to, with the
  state value, the nonce and the PKCE verifier of this sign-in. It answers `null` when the provider could not be
  reached. `RedeemAsync` takes `IdentityRedemptionDto` (the code, the redirect address, the nonce and the
  verifier) and answers `IdentityOutcomeDto`: whether it succeeded and, when it did, `ExternalIdentityDto` with
  the subject, the e-mail address and whether the provider states that the address is verified.
  [0007 Google sign-in through an identity port](../../../docs/decisions/0007-google-sign-in-through-an-identity-port.md)
  records the decision.

## Allowed dependencies

None. The project references no other project and no package.

## Rules

- It holds no behaviour: only interfaces, DTOs, enums and constants.
- A port says what is asked of the outside service and nothing about the way. `IMailSender` names no file, no
  folder, no protocol and no provider, so a consumer cannot depend on how an e-mail leaves the process, and
  another adapter takes the place of the first one without a change of the port. `IIdentityProvider` names no
  provider, no protocol library and no token: only the subject, the e-mail address and the verified flag cross
  it.
- The identity port keeps nothing between its two calls. The caller keeps the state value, the nonce and the
  verifier that `StartAsync` returns and gives the last two back to `RedeemAsync`.
- A failure of `RedeemAsync` is one outcome with no detail, so no part of a code or a token can reach a log or a
  response through the port. The adapter of today logs none either: `GoogleSecretLogTests` and
  `IdentityProviderTests` of the integration tests prove it. For a new adapter it is a review item.
- A DTO has no public setter, and its one public constructor takes every member.
- It never references an implementation project or the HTTP contract.
- It references no EF Core package. `PackageReferenceTests` fails when its project file names one.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
