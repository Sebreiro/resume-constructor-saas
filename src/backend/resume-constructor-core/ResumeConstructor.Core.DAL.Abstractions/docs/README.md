# ResumeConstructor.Core.DAL.Abstractions

## Responsibility

The ports of the data access layer: the interfaces through which the application layer reads and writes stored
data. Today it holds one port, `IDatabaseStatusReader` in `Persistence/`, which tells whether the database opens
and every migration is applied in it.

## Allowed dependencies

None. The project references no other project and no package. The layer graph allows the domain project; it joins
this section as a list item in the change that creates the project.

## Rules

- It holds no behaviour: only interfaces, DTOs, enums and constants.
- Its types name nothing of EF Core and nothing of the database engine: no context, no entity set and no
  provider type. A consumer therefore cannot depend on how the data is stored.
- It references no EF Core package. `PackageReferenceTests` fails when its project file names one.
- It never references an implementation project or the HTTP contract.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
