# ResumeConstructor.Core.API.Abstractions

## Responsibility

The HTTP contract of the service: the request and response DTOs, their enums and the route constants in
`ApiRoutes`. It is what a client of the API depends on, and the source the frontend's generated client will follow.

| Route constant | Route | Contract types |
|----------------|-------|----------------|
| `ApiRoutes.Health` | `GET /health` | `HealthResponseDto`, `HealthCheckEntryResponseDto` and the enum `HealthCheckStatus`, in `Health/` |
| `ApiRoutes.ServiceStatus` | `GET /api/service-status` | `ServiceStatusResponseDto` and the enum `ServiceReadiness`, in `ServiceStatus/` |

The folder `Problems/` holds the types that the error answer of every route shares: the enum `ProblemCode`, the
value of the member `code` of a problem body; and `FieldErrorResponseDto` with the enum `FieldErrorCode`, an item
of its member `errors`. [Errors](../../../docs/code-architecture.md#errors) in the code architecture states the
rules of an error answer.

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
