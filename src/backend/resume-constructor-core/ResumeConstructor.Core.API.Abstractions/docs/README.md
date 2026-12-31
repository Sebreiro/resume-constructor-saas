# ResumeConstructor.Core.API.Abstractions

## Responsibility

The HTTP contract of the service: the request and response DTOs, their enums, the route constants in `ApiRoutes`
and the request header constants in `ApiHeaders`. It is what a client of the API depends on, and the source the
frontend's generated client follows.

| Route constant | Route | Contract types |
|----------------|-------|----------------|
| `ApiRoutes.Health` | `GET /health` | `HealthResponseDto`, `HealthCheckEntryResponseDto` and the enum `HealthCheckStatus`, in `Health/` |
| `ApiRoutes.ServiceStatus` | `GET /api/service-status` | `ServiceStatusResponseDto` and the enum `ServiceReadiness`, in `ServiceStatus/` |

The folder `Account/` holds the types of the nine account routes: one request DTO for each route that takes a
body, and the one response DTO of the session route with its enum. The operation name is the name of the route in
the published contract and in the generated client.

| Route constant | Route | Operation | Contract types |
|----------------|-------|-----------|----------------|
| `ApiRoutes.AccountSignUp` | `POST /api/account/sign-up` | `signUp` | `SignUpRequestDto` |
| `ApiRoutes.AccountVerifyEmail` | `POST /api/account/verify-email` | `verifyEmail` | `VerifyEmailRequestDto` |
| `ApiRoutes.AccountResendVerification` | `POST /api/account/resend-verification` | `resendVerification` | `ResendVerificationRequestDto` |
| `ApiRoutes.AccountSignIn` | `POST /api/account/sign-in` | `signIn` | `SignInRequestDto` |
| `ApiRoutes.AccountSignOut` | `POST /api/account/sign-out` | `signOut` | None: no body in the request or the answer |
| `ApiRoutes.AccountSession` | `GET /api/account/session` | `getSession` | `SessionResponseDto` and the enum `SessionState` |
| `ApiRoutes.AccountForgotPassword` | `POST /api/account/forgot-password` | `forgotPassword` | `ForgotPasswordRequestDto` |
| `ApiRoutes.AccountResetPassword` | `POST /api/account/reset-password` | `resetPassword` | `ResetPasswordRequestDto` |
| `ApiRoutes.AccountLanguage` | `PUT /api/account/language` | `setLanguage` | `SetLanguageRequestDto` |

Every account route but the session route answers `204` with no body when it succeeds, so the contract has no
response DTO for it. [Account routes](../../ResumeConstructor.Core.API/docs/README.md#account-routes) in the API project's document
states what each route answers.

The folder `Problems/` holds the types that the error answer of every route shares: the enum `ProblemCode`, the
value of the member `code` of a problem body; and `FieldErrorResponseDto` with the enum `FieldErrorCode`, an item
of its member `errors`. [Errors](../../../docs/code-architecture.md#errors) in the code architecture states the
rules of an error answer.

| Enum | Values after `Unknown` |
|------|------------------------|
| `ProblemCode` | `ValidationFailed`, `InvalidCredentials`, `NotSignedIn`, `EmailNotVerified`, `DocumentsChanged`, `LinkInvalid`, `RateLimited`, `RequestHeaderMissing` |
| `FieldErrorCode` | `Required`, `InvalidEmail`, `TooShort`, `TooLong`, `Invalid` |

A `FieldErrorResponseDto` names the field as the request body names it, the code of the broken rule and, for a
length rule, its limit. The web app knows both enums and shows a text of its own for each value, so no sentence
of the service reaches a user.

`ApiHeaders` holds the name and the value of the request header that every request under `/api` carries unless
its method is `GET`, `HEAD` or `OPTIONS`: `ApiHeaders.Request` and `ApiHeaders.RequestValue`.
[Request protection](../../../docs/code-architecture.md#request-protection) states the rule.

## Allowed dependencies

None. The project references no other project and no package.

## Rules

- It holds no behaviour: only DTOs, enums and constants.
- A class is a DTO named `*RequestDto` or `*ResponseDto`, sealed, with private setters and a constructor that sets
  every property. `ContractTypeTests` check the names and the setters.
- An enum starts with `Unknown = 0`, which is never sent and never accepted, and pins the wire name of every member
  with `[JsonStringEnumMemberName]`. Values are only added. `ContractTypeTests` check the first value and the pins.
- A domain enum is never used here: the contract has its own enums.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
