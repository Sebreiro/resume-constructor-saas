# 0002 Rules are enforced by tools

Status: Accepted, 2026-12-24

## Context

A written rule that nothing checks is followed until the first busy week. A rule that is checked, but whose
description lives in a second, hand-maintained place, drifts: the description says one thing and the tool does
another. KingdomZombies first kept such a second place for its C# rules, a rule matrix with registries, and then
removed it, because keeping it in step cost more than it gave.

## Decision

- A rule is a setting of a tool that fails a build or a test: a compiler or analyzer diagnostic at error severity,
  a banned-API entry, an architecture test, a lint rule, a package script.
- The docs describe the rules for a reader and name the diagnostic or the test that enforces each one. They are not
  a second source of truth: when a doc and a tool disagree, the tool is what runs, and the doc is corrected.
- A rule that no tool checks is listed as a review item, in one visible place per area, and moves out of that list
  when it gets a check.
- An exemption is recorded where it applies, with its reason: a `[SuppressMessage]` with a justification, or a
  scoped `.editorconfig` section with a comment. There is no exemption registry for C#.
- A custom check is tested where a test framework fits it: the analyzers have in-memory tests, and the
  frontend's custom lint rules and scripts have proofs with a known-bad and a clean sample. The backend's
  architecture tests have no tests of their own; whoever changes one tries it against a deliberate violation.
- The frontend keeps the rule matrix it came with. Its tooling reads the matrix, for example to know which inline
  suppressions are allowed, so there the matrix is itself a tool input, checked on every run by
  `pnpm run check:matrix`.

## Consequences

- A rule cannot be changed quietly: changing it means changing a tool setting, which shows in the diff and runs in
  CI.
- New rules cost a little more to add, because each needs a check or an honest place in a review list.
- The build is strict from the first commit. Code that breaks a rule does not compile, so there is no backlog of
  warnings to clean up later.
