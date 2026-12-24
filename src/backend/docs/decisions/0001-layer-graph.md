# 0001 Layer graph

Status: Accepted, 2026-12-24

## Context

The backend will grow from one health endpoint into a product with use cases, a domain model, persistence and calls
to external providers. Without a fixed shape, a growing solution drifts: HTTP code reads the database directly, the
domain depends on infrastructure, and every project can see every other one. The LangProj backend already uses a
layer graph that prevents this, and its shape is not specific to that product.

## Decision

The solution uses the LangProj layer graph: one host project (CompositionRoot), implementation projects for the
HTTP layer, the application layer, persistence and each external provider, an `.Abstractions` project beside each
implementation that others depend on, and a domain project with no dependencies. The
[layer graph table](../code-architecture.md#layer-graph) shows every allowed reference of that shape.

Three things differ from LangProj:

- A project is created by the first feature that needs it. The solution does not hold empty layer projects.
- The allowed references of a project are listed in its own `docs/README.md`, and a test compares the project file
  with that list. LangProj checks every project against one edge table; here the layer graph table is not read
  by a test and is kept in step with the project documents by review.
- The ban on resolving services outside the host is a compiler error (`RS0030`), not an architecture test.

## Consequences

- A feature that needs a new layer adds the project, its `docs/README.md` and its solution entry in one change.
- A new reference between projects fails the architecture tests until the project's document allows it, so the
  change is reviewed as a change to the architecture.
- A registration whose factory delegate reads the service provider is written in CompositionRoot. A hosted
  service that opens a scope for each unit of work records a `[SuppressMessage]` with a justification at those
  lines.
