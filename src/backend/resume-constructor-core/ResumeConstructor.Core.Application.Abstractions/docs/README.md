# ResumeConstructor.Core.Application.Abstractions

## Responsibility

The ports of the application layer: the interfaces of the use cases, with the DTOs and the enums they take and
return. It is what the HTTP layer depends on to reach a use case. Today it holds one port, `IServiceStatusService`,
and its enum `ServiceState`, in `ServiceStatus/`.

## Allowed dependencies

None. The project references no other project and no package.

## Rules

- It holds no behaviour: only interfaces, DTOs, enums and constants.
- Its types name nothing of HTTP and nothing of the database. A port says what a use case answers, not how the
  answer is carried or stored.
- An enum here never reaches a client: the HTTP layer maps it to an enum of `API.Abstractions`, as the service
  status endpoint maps `ServiceState` to `ServiceReadiness`.
- It never references `API.Abstractions`, an implementation project or an EF Core package. `PackageReferenceTests`
  fails on an EF Core package in its project file.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
