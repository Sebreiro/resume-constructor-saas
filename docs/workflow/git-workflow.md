# Git Workflow

These are the repository's rules for branches, commits, pull requests, versions and dependency updates. They apply
to whoever does the work: a person, an AI agent or any tool. Tool configuration only implements these rules; it
does not change them.

## Branches

- `main` is the integration branch and the GitHub default branch.
- Every piece of work runs on its own feature branch, created from `main`.
- Nobody pushes commits to `main` directly. Every change, whether code, docs or planning files, reaches `main` only
  through a feature branch and a pull request that the repository owner merges.
- Branch names follow `feature/<task-id>-<short-name>`:
  - `<task-id>` is the plan id when the work belongs to a plan, for example `01-03`
    (`feature/01-03-resume-entity`).
  - When one branch carries every plan of a phase, `<task-id>` is the phase number in two digits, for example
    `01` (`feature/01-local-run`). Its pull request title uses the phase number too, and each commit uses the id
    of its plan, or the phase number when it belongs to no single plan.
  - For work outside a plan, `<task-id>` is a short unique task id: the start date as `YYMMDD`, a dash and a suffix
    of lowercase letters and digits that no other task of that day uses, for example `261224-fnd`
    (`feature/261224-fnd-project-foundation`).
  - `<short-name>` is lowercase kebab-case ASCII, using only `a-z`, `0-9` and `-`.

## Stacked branches

- Work that depends on an unmerged branch is created from that branch instead of waiting for it.
- Every pull request targets `main`, stacked or not. Until the parent merges, a stacked pull request's diff also
  shows the parent's changes.
- The repository owner merges stacked pull requests in order.
- Force-pushing is allowed on feature branches only, never on `main`.
- A conflict in a `packages.lock.json` file is resolved by regenerating the lock files with
  `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --force-evaluate`, not by
  editing them by hand. A conflict in `pnpm-lock.yaml` is resolved by
  running `pnpm install` again.

## Commits and pull request titles

- Commit messages and pull request titles use `<type>(<task-id>): <short description>`, for example
  `feat(01-03): add the resume entity`.
- `<type>` is a Conventional Commit type: `feat`, `fix`, `docs`, `test`, `refactor`, `build`, `ci`, `chore`,
  `perf`, `style` or `revert`.

## Pull requests

- Pull requests target `main`.
- The implementer opens the pull request and never merges it. The repository owner reviews and merges.
- A pull request is opened as a draft when the work starts and marked ready when the work is finished and
  reviewed by the implementer.
- CI must be green before the pull request is handed to the repository owner. A red run is fixed on the same
  branch.
- The pull request description is a review card, in this order:
  - a one-paragraph summary;
  - the plan as a task list: one short line per step, with sub-items where a step has parts. Each step is
    followed by a collapsed `<details>` block that holds its longer description;
  - the requirements covered;
  - the commands and tests that prove them, with their results;
  - deviations from the request or the plan, and anything that was not verified;
  - "stacked on #N" when the branch is stacked.
- The plan in the description is kept current while the work runs. A step or sub-item is ticked when it is done,
  so the description always shows what is done and what is left. When the pull request is marked ready, every
  item is ticked or named under the deviations.
- The pull request title and description name no AI tool or agent. A commit message may carry a
  `Co-Authored-By` trailer.

## Versioning

- Versions follow SemVer 0.x until v1, which sets 1.0.0.
- The backend version is one value, `VersionPrefix` in `src/backend/resume-constructor-core/Directory.Build.props`.
- A release flow (tags, release notes) is defined when the first deployment is.

## Dependency updates

- Backend package versions are pinned exactly in `Directory.Packages.props`. A change to them also regenerates
  every `packages.lock.json` on the same branch.
- Frontend dependency versions are exact in `package.json`. A change to them also updates `pnpm-lock.yaml` on the
  same branch.
- The .NET SDK, Node and pnpm are updated by hand. The SDK is named in `global.json`, which also accepts a newer
  patch of the same feature band. Node is pinned in `.node-version`; the same version is repeated in
  `engines.node` of `package.json` (`check:toolchain` compares the two) and in `tools/node-setup/node.json`, the
  Node of agent sessions (a test compares the two). pnpm is pinned in `packageManager`.
- GitHub Actions are pinned to a commit hash with the version in a trailing comment, and are updated the same way.

## Scope notes

- Branch names, pull request targets and the form of the pull request description are enforced by this document,
  not by machine checks.
