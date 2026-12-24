# 0001 Layer graph

Status: Accepted, 2026-12-24

## Context

The backend will grow from one health endpoint into a product with use cases, a domain model, persistence and calls
to external providers. Without a fixed shape, a growing solution drifts: HTTP code reads the database directly, the
domain depends on infrastructure, and every project can see every other one. The LangProj backend already uses a
layer graph that prevents this, and its shape is not specific to that product.

## Decision

The solution uses the LangProj layer graph: one host project (CompositionRoot), implementation projects for the
HTTP layer, the application layer and persistence, an `.Abstractions` project beside each implementation that
others depend on, and a domain project with no dependencies. The
[layer graph table](../code-architecture.md#layer-graph) is the full list of allowed references.

Three things differ from LangProj:

- A project is created by the first feature that needs it. The solution does not hold empty layer projects.
- The allowed references of a project are stated in its own `docs/README.md`, and a test compares the project file
  with that section. There is no separate edge table to keep in step.
- The ban on resolving services outside the host is a compiler error (`RS0030`), not an architecture test.

## Consequences

- A feature that needs a new layer adds the project, its `docs/README.md` and its solution entry in one change.
- A new reference between projects fails the architecture tests until the project's document allows it, so the
  change is reviewed as a change to the architecture.
- A factory lambda in a registration class that must read the service provider needs a `[SuppressMessage]` with a
  justification at that line.
