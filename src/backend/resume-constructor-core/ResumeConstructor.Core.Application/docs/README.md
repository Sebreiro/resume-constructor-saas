# ResumeConstructor.Core.Application

## Responsibility

The application layer: the use cases of the product. A use case is a class that implements a port of
`Application.Abstractions` and reaches stored data only through the ports of `DAL.Abstractions`.
`ApplicationRegistration.AddApplication` registers the use cases. Today it holds one, `ServiceStatusService` in
`ServiceStatus/`, which tells whether the service can read its database.

## Allowed dependencies

- `ResumeConstructor.Core.Application.Abstractions`
- `ResumeConstructor.Core.DAL.Abstractions`

Application never references API, DAL or CompositionRoot. The layer graph also allows the domain project and the
abstractions of the integrations; each one joins this list in the change that creates the project.

The project uses the framework reference `Microsoft.AspNetCore.App` and adds no package for the types of the
service collection, of hosted services and of health checks.

## Rules

- It is an implementation project: its only public type is `ApplicationRegistration`, and everything else is
  `internal`. Only CompositionRoot and the test projects may reference it.
- It uses no infrastructure type: no EF Core type, and no database, HTTP or file-system type. What it needs from
  the database it asks through a port of `DAL.Abstractions`.
- It references no EF Core package. `PackageReferenceTests` fails when its project file names one.
- A use case answers with the DTOs and the enums of `Application.Abstractions`, never with a type of the HTTP
  contract.
- A use case gets its dependencies through its constructor and never resolves a service from `IServiceProvider`
  (`RS0030`).
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
