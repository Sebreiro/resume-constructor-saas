# Repository layout

This page says what each folder is for and where a new thing goes. Put a file where this page says; if no line
fits, add the line in the same change.

## Tree

```text
.
├── AGENTS.md, CLAUDE.md        entry point and index of the docs
├── README.md                   repository map, build and run
├── global.json                 .NET SDK pin and test runner
├── .editorconfig               text conventions of every file
├── .github/
│   ├── actions/                local composite actions shared by the workflows
│   └── workflows/              CI: backend*.yml and frontend*.yml
├── docs/
│   ├── architecture/           system shape, this page, repository-wide decisions
│   └── workflow/               git workflow, documentation rules, verification, GSD
├── src/
│   ├── backend/
│   │   ├── AGENTS.md           backend index
│   │   ├── docs/               code style, code architecture, user data, testing, backend decisions
│   │   └── resume-constructor-core/
│   │       ├── ResumeConstructor.Core.slnx
│   │       ├── Directory.*.props, Directory.Build.targets, .editorconfig
│   │       ├── build/          banned-API lists
│   │       ├── ResumeConstructor.Core.<Layer>/     product projects, each with docs/README.md
│   │       ├── ResumeConstructor.Core.Integration.<Name>/  the ports of the integrations and one
│   │       │                                               project per adapter, such as the local mail catcher
│   │       └── packages/Sebreiro.<Name>/           reusable, product-agnostic projects
│   └── frontend/
│       ├── AGENTS.md           frontend index
│       └── user-app/           the browser app: src, contract, e2e, tooling, proofs, docs
├── tools/                      helper scripts that are not part of the product
└── .local/                     data of this machine's local run, skipped by git:
                                data/ holds the database file, mail/ the caught e-mails
```

## Rules

- Product code lives under `src/`, split first by side (`backend`, `frontend`) and then by deployable unit.
- A backend service is one folder under `src/backend/` in kebab-case, holding one solution. Its projects are
  PascalCase and named `<Product>.<Service>.<Layer>`; the folder, the project file and the root namespace share
  that name.
- Inside a .NET project, folders are PascalCase and group code by feature. A folder name is a namespace segment;
  [code architecture](../../src/backend/docs/code-architecture.md#folders-and-namespaces) names the checks.
- A backend project that reaches a service outside the product is an integration project, named
  `<Product>.<Service>.Integration.<Name>`: `Integration.Abstractions` holds the ports, and each adapter is a
  project of its own. The [layer graph](../../src/backend/docs/code-architecture.md#layer-graph) says what each
  may reference.
- A reusable .NET project that knows nothing about the product goes under the solution's `packages/` folder and is
  named `Sebreiro.<Name>`.
- A frontend app is one folder under `src/frontend/` in kebab-case. Inside it every file and folder is kebab-case,
  and its source is split into `src/app`, `src/features/<name>`, `src/shared/<name>` and `src/api`.
- Tests live with what they test: backend test projects sit beside the product projects in the solution folder,
  frontend component tests sit beside their file, and frontend browser tests sit in the app's `e2e/`.
- Docs live at the level they describe: repository-wide docs in `docs/`, backend-wide docs in `src/backend/docs/`,
  and the docs of one project or app in its own `docs/` folder. [Documentation](../workflow/documentation.md) has
  the rules.
- Build output and tool state are never committed. `.gitignore` lists them.
- What a local run of the product writes goes under `.local/` at the repository root, which git skips: the
  database file in `.local/data/` and the caught e-mails in `.local/mail/`. The backend makes both folders
  itself. The [README](../../README.md#local-data) describes them.
- A deployment folder (`deploy/`) and a second backend service are added when they are needed, each with its line
  in the tree above.
