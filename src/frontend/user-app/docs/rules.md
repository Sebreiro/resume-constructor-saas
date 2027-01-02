# Frontend code rules

These are the code rules of the frontend web app. They mirror the
[backend code rules](../../../backend/docs/code-style.md) where a rule translates to TypeScript, and add
the TypeScript and Prettier practices the backend has no counterpart for. The frontend has no parameter-count
rule: the backend's named-argument rule has no frontend equivalent.

Every rule is enforced, and a violation fails a check. The [rule matrix](rule-matrix.md) maps each rule to the
mechanism that enforces it, its scope and its proofs. Each rule has its own heading, and the `Enforcement:` line
under the heading links to the rule's matrix row. A rule, its row, its mechanism and its proof change together, in
the same change.

## Rule matrix

### Every rule has a matrix row and a proof

Enforcement: [F-01](rule-matrix.md#f-01)

Every rule in this file has a heading, an `Enforcement:` line and a row in the rule matrix, and every row names the
mechanism that enforces the rule, its scope, its level and at least one proof that exists. A rule is added together
with its row and its proof. An exemption is a row of the matrix's Exemptions table that matches tracked text, and
every decision record under `decisions/` has a `Status:` line, the Context, Decision and Consequences headings, and
a link from the [docs index](README.md).

## Types

### Strict type checking with no implicit any

Enforcement: [F-02](rule-matrix.md#f-02)

All TypeScript is checked with `strict` and the extra flags of `tsconfig.app.json`: exact optional property types,
checked indexed access, no property access from an index signature, explicit `override`, no implicit returns, no
switch fall-through, and no unused locals or parameters. A value whose type the compiler cannot infer gets an
explicit type, so no parameter or variable is an implicit `any`. Library typings are checked too (`skipLibCheck` is
`false`).

### No enum or namespace

Enforcement: [F-03](rule-matrix.md#f-03)

TypeScript `enum` and `namespace` are not used, because they are not erasable syntax: Node's type stripping and
other type-erasing tools cannot run them. Use a string-literal union or an `as const` object instead.

## Formatting and lint

### Prettier formats every file

Enforcement: [F-17](rule-matrix.md#f-17)

Every file Prettier can read is in the form Prettier prints with the app's `.prettierrc.json`: a print width of 120,
a 2-space indent, and Prettier's defaults for everything else. `pnpm run fix` rewrites the files; a file Prettier
would change fails the check.

### Lint passes with zero warnings

Enforcement: [F-18](rule-matrix.md#f-18)

ESLint lints every TypeScript file of the app, its tests, its tooling and its config files with the strict
type-checked and stylistic type-checked rules of typescript-eslint, the React, hooks and TanStack Query rules for
`src/`, and the rules below. Every enabled rule is an error, a warning fails the run as well (`--max-warnings 0`),
and a disable directive or inline config that changes nothing is an error. A finding is fixed in the code.

### No non-null assertion

Enforcement: [F-19](rule-matrix.md#f-19)

The non-null assertion `!` is not used, the analog of the backend's ban on the null-forgiving operator. Handle the
`undefined` or `null` case instead, for example with `??`, an early return or a narrowing check.

### Lines of 120 characters or fewer

Enforcement: [F-20](rule-matrix.md#f-20)

No line is longer than 120 characters, code, strings, comments and JSX text alike. Prettier wraps code at 120 but
does not break a long string or comment, so ESLint checks every line as well.

### No inline suppression outside the rule matrix

Enforcement: [F-22](rule-matrix.md#f-22)

No rule is switched off in place. The code holds no ESLint disable directive or inline ESLint config comment, no
TypeScript ignore, no-check or expect-error comment, no Prettier ignore comment, no jscpd ignore marker and no V8,
c8 or Istanbul coverage ignore hint. No test is skipped, focused, left as a to-do or marked as an expected failure,
whether through `test` itself, an alias or extension of it, a function destructured from it, its options object, or
the test context or Playwright's `testInfo`.
`eslint.config.ts` sets no rule to off or warn, directly, through a type wrapper or a constant, or in a `rules` object
held in a variable, and keeps unused disable directives and inline configs at error. No package script passes a
`--max-warnings` other than 0 or `--passWithNoTests`, or ignores a failure with `||` or `;`. The only allowed
suppressions are the exemption rows of this rule in the rule matrix, each naming the file and the exact line. Fix
the finding in the code instead wherever that is possible.

## Files and exports

### File and folder names are kebab-case

Enforcement: [F-23](rule-matrix.md#f-23)

Every file and folder of the app has a kebab-case name: lower-case letters and digits in words joined by `-`, such
as `request-display-state.ts` and `shared/ui/`. Extensions after the name keep the same form
(`button.module.css`, `button.test.tsx`, `vite.config.ts`), and a leading dot is allowed (`.node-version`).
Components and types stay PascalCase in code; only the names of files and folders follow this rule. A TypeScript
file name starts with a letter. A name a tool fixes, such as the generated MSW worker, is an exemption row of this
rule.

### Named exports only

Enforcement: [F-24](rule-matrix.md#f-24)

Every module exports by name. No file has an `export default`, exports a name as `default`
(`export { x as default }`), or passes on another module's default export (`export { default } from`,
`export { x as default } from`, `export * as default from`). Named exports keep one name for a symbol across the
app, so a rename reaches every import. Only the tool configs whose tools read a default export (`eslint.config.ts`,
`orval.config.ts`, `playwright.config.ts`, `vite.config.ts` and `vitest.config.ts`) are exempt, as one exemption row.

### TSDoc on every exported symbol

Enforcement: [F-25](rule-matrix.md#f-25)

Every exported function, constant, type, interface and class has a TSDoc comment, and every TSDoc comment is
well-formed TSDoc: `@param name - text` with the hyphen, known tags only and closed inline tags such as
`{@link name}`. A symbol that is not exported needs no comment. The comment says what the symbol is for.

### One index.ts per module, at its root

Enforcement: [F-26](rule-matrix.md#f-26)

A module's public API is one `index.ts` at its root: `src/api/index.ts`, `src/features/<name>/index.ts` and
`src/shared/<name>/index.ts`. No index file sits below a module root (no nested barrels), the app shell has none,
and no module index is an `index.tsx`. Inside a module, files import each other by their exact path. The generated
client writes no index file.

## Modules and layers

The app has five layers under `src/`: the app shell (`src/app/`), the features (`src/features/<name>/`), the shared
modules (`src/shared/<name>/`), the api module (`src/api/`) and the generated client inside it
(`src/api/generated/`). Each feature and each shared module is a module of its own.

### Imports follow app shell, features, shared; only the api module imports the generated client

Enforcement: [F-28](rule-matrix.md#f-28)

The app shell may import features, shared modules and the api module. A feature may import shared modules and the
api module, and no other feature. A shared module may import other shared modules and the api module. Only the api
module imports the generated client, so every request goes through the api module's validation and error family;
the generated client may import the api module's request function. Nothing imports the app shell, and nothing below
the app shell imports a feature. The rule holds for every form of import: a relative path, an `@/` alias path, an
`import type`, an `export … from` re-export and a dynamic `import()`.

### Every source file belongs to a layer

Enforcement: [F-29](rule-matrix.md#f-29)

Every source file under `src/` sits in one of the five layers. A file directly under `src/`, under
`src/features/` or `src/shared/` outside a module folder, or in any other folder fails, so no code escapes the
layer rule.

### Modules are imported only through their index.ts

Enforcement: [F-30](rule-matrix.md#f-30)

From outside a module, code imports a feature, a shared module or the api module only through its root `index.ts`
(`@/shared/ui`, not `@/shared/ui/button`). Imports inside a module, and the api module's imports of the generated
client, use exact file paths.

### Only the shared i18n module imports the translation library

Enforcement: [F-38](rule-matrix.md#f-38)

Only the files of `src/shared/i18n/` import the translation library, the packages `i18next` and `react-i18next`, by
name or by sub-path and in every form: an `import`, an `import type`, an `export … from` re-export and a dynamic
`import()`. Every other file under `src/` reads its texts and switches the language through the exports of
`@/shared/i18n`, so the keys stay typed, the app has one translation instance, and a change of the library touches
one module.

### Only the formatted text module imports the editor packages

Enforcement: [F-39](rule-matrix.md#f-39)

Only the files of `src/shared/formatted-text/` import the packages of the text editor, `@tiptap/*` and the packages
under them, `prosemirror-*`, by name or by sub-path and in every form: an `import`, an `import type`, an
`export … from` re-export and a dynamic `import()`. Every other file under `src/` edits and shows a formatted text
through the exports of `@/shared/formatted-text` and knows a text as a list of runs. So every editor has the same
closed schema and the same paste rule, and a change of the packages touches one module.

### Only files for the tests import the test helpers

Enforcement: [F-41](rule-matrix.md#f-41)

The files of `src/shared/testing/` are for the component tests only. A test and a harness that tests share import them;
a production file under `src/` does not, by the alias or by a relative path and in every form: an `import`, an
`import type`, an `export … from` re-export and a dynamic `import()`. The production type check and the coverage leave
the helpers out, so an import from production code would ship code that neither of them looks at.

### The resume module stands by itself

Enforcement: [F-42](rule-matrix.md#f-42)

The production files of `src/shared/resume/` import only each other, by a path that starts with `./`. They import no
package, no other module of the app and no type of one, they re-export nothing of them, and they load nothing with
`import()`. They use no clock, no random number and no object of the browser, such as `Date`, `Math.random`, `window`
or a timer; a property with such a name is allowed. So [what a resume shows](resume-resolver.md) follows from the library
and the resume alone, is the same in every browser and can be computed in a worker. The module declares the types of its
inputs itself, and the types of the generated client fit them by their shape. The tests of the module may import the
test runner and the test helpers.

## Components and functions

The backend's member-body rules translate to TypeScript functions: function declarations, function expressions (class
and object methods, getters and setters included) and arrow functions. They hold in the app, its tests, its tooling
and its tool configs. A React component is a function, so both rules apply to it. The component rules keep similar
components from copying each other: a shared component is a base component, such as `Button` in
`src/shared/ui/`, plus variant components that wrap it with fixed props, such as `PrimaryButton`.

### Function bodies of 60 lines or fewer

Enforcement: [F-31](rule-matrix.md#f-31)

A function body has at most 60 lines, as a member body has in the backend. Every line between the body's braces
counts, blank lines included, so the signature does not count and an empty body passes. An arrow function's
expression body counts the physical lines of its expression; a `=>` that ends the line before it and the parentheses
around it are not counted. A nested function's lines also count toward the function around it. For a component, the
JSX inside its body counts toward its 60 lines like any other line, so a component that grows past 60 lines is split
into smaller components.

### No comments inside function bodies

Enforcement: [F-32](rule-matrix.md#f-32)

No `//`, `/* */` or JSX `{/* */}` comment sits inside a function body: between its braces, or after an arrow
function's `=>`. TSDoc inside a body, for example on a nested function, is a body comment too. TSDoc above a function
and comments outside function bodies pass. What a comment would say goes in the TSDoc above the function or in a name.

### Components have at most 3 optional props of their own

Enforcement: [F-33](rule-matrix.md#f-33)

A component has at most 3 optional props of its own. A component is a function whose name, or the name of the
variable it is assigned to, starts with an upper-case letter, and its props are the type of its first parameter as
TypeScript sees it, so optional props from a base type, an intersection or an `Omit` count too. An optional prop
counts when the app's source declares it. Passing native HTML attributes through to the element, such as
`ButtonHTMLAttributes<HTMLButtonElement>` or `children`, counts as one prop outside the 3, whatever number of
attributes it brings. Required props do not count. A component that needs a fourth option is split: the extra
options move into a variant component that wraps the base with fixed props. The generated client is not checked.

### Variants wrap a base component and hold no copied logic

Enforcement: [F-34](rule-matrix.md#f-34)

Similar components share one implementation, so a bug is fixed in one place. A variant component wraps its base
component with fixed props and holds no logic of its own, as `PrimaryButton` wraps `Button`. The duplication check
runs jscpd over the hand-written TypeScript and TSX under `src/`, tests included, and fails on any block copied
between two places, in one file or in two, at or above the threshold of 6 lines: jscpd's `minLines` is 6, and jscpd
reports a copied block whose last line is at least 6 lines after its first line, counting the lines where the copy
starts and ends part-way, so its report shows such a block as 7 lines. A copied block is fixed by moving it into one
shared function or component, never by an ignore marker. The generated client is not checked. Copies the check
cannot see, such as the same logic written in other words, are caught in PR review.

### No raw HTML

Enforcement: [F-40](rule-matrix.md#f-40)

No file under `src/` writes a text into the page as HTML, because a text a user typed or pasted could then run code. A
text is shown as React elements, and React escapes it. The rule reports the React prop `dangerouslySetInnerHTML`, as an
attribute and as an object key, an assignment to `innerHTML` or `outerHTML`, and a call of `insertAdjacentHTML`, each
with a dot and with brackets. It holds in every module, also in the two that may import a library no other module
imports. The rule reads names: it does not see a name the code builds at run time, nor another way to parse HTML, such
as `setHTMLUnsafe`; review checks those.

## Toolchain

### Node is pinned in one file

Enforcement: [F-08](rule-matrix.md#f-08)

The Node version is written once, in [`.node-version`](../.node-version). CI installs Node from that file. The
only other file that names a Node version is `tools/node-setup/node.json`, the Node that agent sessions run, and it
names the same version.
`engines.node` in `package.json` repeats the exact pin, and the Node that runs the checks must be that version.
`packageManager` pins pnpm as an exact `pnpm@x.y.z`, and the pnpm that runs the package scripts must be that
version.

### Direct dependencies use exact versions

Enforcement: [F-09](rule-matrix.md#f-09)

Every dependency, devDependency and optional dependency in `package.json` is an exact version, such as `1.2.3` or
`1.2.3-beta.1`. A range (`^`, `~`, `>=`, `1.x`, `*`), a tag such as `latest`, a git URL, a tarball URL and an `npm:`
alias are not allowed. `savePrefix` in `pnpm-workspace.yaml` is empty, so `pnpm add` writes an exact version.

### The lockfile is frozen and dependency install scripts stay off

Enforcement: [F-10](rule-matrix.md#f-10)

`pnpm-lock.yaml` is committed, and every install outside a deliberate dependency change uses
`pnpm install --frozen-lockfile`, which fails when the lockfile is missing or the install would change it.
`pnpm-workspace.yaml` gives every package with a build script an `allowBuilds` value of the YAML boolean `false`; a
`true` is allowed only when an exemption row of the rule matrix lists it. It sets `strictDepBuilds: true`, so a build
script with no decision fails the install, and never sets `dangerouslyAllowAllBuilds`. `minimumReleaseAge` is not set,
so it keeps its default, and `minimumReleaseAgeExclude` is not used, so no package skips the release age.
The check reads the file fail-closed: it understands only top-level keys made of letters from its own list
(`allowBuilds`, `strictDepBuilds`, `engineStrict` and `savePrefix`) and, under a block `allowBuilds`, entries whose
package name is plain or simply quoted, and it reports every other line. A YAML spelling the check cannot read, such
as a quoted, escaped or tagged key, a merge key, an explicit `?` key, an anchor, an alias or a flow mapping, fails the
check, and a new setting is added to the check's list before the file uses it.

## Generated code and bundle

### The generated client and worker are committed and current

Enforcement: [F-11](rule-matrix.md#f-11)

The orval client and mocks under `src/api/generated/` are generated from `contract/api.json`, the committed copy of
the contract the backend publishes, and the MSW worker `public-dev/mockServiceWorker.js` from the installed MSW
version; all of them are committed. Nobody edits them by hand, and nobody types the contract by hand: a change of the
contract starts in the backend, `pnpm run contract:write` writes the new copy while the backend runs, then
`pnpm run generate` runs and its output is committed with the change. The backend test
`OpenApiDocument_CommittedCopy_EqualsTheServedDocument` fails when the copy differs from the document the backend
serves.

### No mock code in the production build

Enforcement: [F-12](rule-matrix.md#f-12)

The production bundle in `dist/` holds no mock code: no MSW worker script, no MSW browser setup and no faker. Mock
code is loaded only by the component tests: their test project serves `public-dev/`, and their setup file starts
the mock worker. The app's entry imports no mock code, so the dev server and the build load none.

## Backend calls

### No call to the backend monitoring route, and no request to a foreign origin in e2e tests

Enforcement: [F-13](rule-matrix.md#f-13)

The backend monitoring route is for backend monitoring only, so no frontend source file names it. No page in the e2e
tests requests an origin other than the app's own; every API call there goes to the real backend through the app's
own origin. The server of the built app, as the dev server, forwards two paths to that backend, `/api/` and
`/dev/google-stand-in/`, so the page of the local stand-in for Google sign-in opens on the app's own origin too.

## Requests and errors

### Request failures go through one typed error family and one display mapper

Enforcement: [F-14](rule-matrix.md#f-14)

Every request goes through the api module's mutator, which throws one of four errors: `ApiHttpError` for a status
outside 2xx (with the problem details, the trace id, and the problem code and the field errors when the server sent
them), `ApiNetworkError` when no response arrives, `ApiTimeoutError` when the transport times out, and
`ApiValidationError` when a 2xx body breaks the generated schema. An abort rejects with the abort reason unchanged.

A screen passes `query.error` to `toRequestDisplayState`, which returns one of five kinds and no text. Four kinds
(`failed`, `offline`, `timed-out` and `invalid-response`) carry the trace id when the server sent one. The fifth,
`problem`, carries the server's problem code and its field errors as codes, and the trace id when the server sent
one. A code the app does not know is `failed`, with the trace id when the server sent one. The screen shows its own
translated text for the kind, for a problem code and for a field code, and it may show the trace id. Under the text
of a problem it knows it shows no trace id. It shows the text of a failed request, with the trace id, for a code the
page has no text for, for a refused request that names no field error, and for a field error of a field the page
does not have. So no screen handles request errors itself, and the title and the detail of a problem, a raw body, a
stack or a validation detail never reach the page.

The decision behind the codes is the repository-wide record
[0004 Error codes and request protection](../../../../docs/architecture/decisions/0004-error-codes-and-request-protection.md):
the app holds the texts and keeps the codes.

## Interface texts

### Screen text lives in the translation files

Enforcement: [F-36](rule-matrix.md#f-36)

A production component holds no screen text: every text a user reads or hears is a text of the translation files,
read by its key through `@/shared/i18n`. The lint rule reports three places in a `.tsx` file under `src/`: JSX
text; a string literal or a template literal used as a JSX child; and a string literal or a template literal as the
value of the attributes `aria-label`, `aria-description`, `aria-placeholder`, `aria-roledescription`,
`aria-valuetext`, `title`, `alt`, `placeholder` and `label`, written with or without braces. A child or such a
value is reported when it is the literal itself, and when it is a conditional or a logical expression (`&&`, `||`,
`??`) with the literal in one of its branches. Text with no letter, such as digits, punctuation and spaces, passes,
and so does the value of every other attribute, such as `className`, `id`, `type`, `role`, `lang` and `data-*`.
Test files are outside the rule, because a test asserts the visible texts by their literal values and a text of a
test never reaches a user.

The rule reads literals in JSX only. It cannot see a text that reaches the screen through a constant, a prop or a
function result; review checks those.

### Every language has every text

Enforcement: [F-37](rule-matrix.md#f-37)

The interface texts are JSON files under `src/shared/i18n/locales/<language>/`, one folder per interface language,
and English (`en`) is the reference. Every language has the same translation files and the same keys; a nested object
counts as dotted keys. Every value is a text, no text is empty or whitespace only, and a text carries the same
`{{name}}` placeholders in every language. A new text goes into every language in the same change. A text with a
number has one key for each plural form, such as `roles_one` and `roles_other`, and these are keys like any other.

## Tests

### Component coverage of 90% lines and 80% branches

Enforcement: [F-15](rule-matrix.md#f-15)

The component tests run in Vitest Browser Mode on Chromium, beside the files they test, and cover at least 90% of the
lines and 80% of the branches of the hand-written source under `src/`. A run below either threshold fails. Generated
code, the tests themselves, the harnesses and helpers that only tests use and the browser entry are outside the measure,
each as an exemption row. To run component tests on another browser by hand, set the variable `COMPONENT_BROWSER` to
`webkit` or `firefox`; CI does not set it. Not every test holds on WebKit: the comment at the variable in
`vitest.config.ts` names the two reasons.

### Every generated mock passes its schema

Enforcement: [F-16](rule-matrix.md#f-16)

Every mock factory the generator writes returns data that passes the generated Zod schema of its response, for every
faker seed the test fixes, so the mock server does not answer with a body the app's own validation rejects. A new
factory needs a matching schema in the test before the test passes.

### Tests follow every production lint rule

Enforcement: [F-21](rule-matrix.md#f-21)

The colocated component tests, the e2e tests and the tooling tests are linted and formatted with the same rules as
the production source, as in the backend. No lint or format rule has a test-only exception but three, which the rule
matrix records. The rule that keeps screen text in the translation files covers production components only, because a
test asserts the visible texts by their literal values ([FX-33](rule-matrix.md#fx-33)). The rule that keeps the test
helpers out of production code leaves out the files for the tests, because the helpers are for them
([FX-38](rule-matrix.md#fx-38)). The rule that lets the resume module depend on nothing leaves out its tests, because
they need the test runner ([FX-41](rule-matrix.md#fx-41)). Only the proof samples
under `proofs/` are left out: all of them from the normal lint run, which the proofs replace by linting each sample in
a copy of the app, and the known-bad ones from the format run, because they break the rules on purpose.

### Component tests sit beside their file; browser tests sit in e2e/

Enforcement: [F-27](rule-matrix.md#f-27)

A component or unit test sits beside the file it tests and is named after it with `.test.ts` or `.test.tsx`
(`button.test.tsx` beside `button.tsx`). A browser test sits in `e2e/` and is named `*.spec.ts`. A `*.spec.ts(x)`
file under `src/` or a `*.test.ts(x)` file under `e2e/` fails.

## CI

### CI runs every frontend check on three engines

Enforcement: [F-35](rule-matrix.md#f-35)

The `frontend` workflow runs the app's own package scripts, so CI and a local run check the same things:
`pnpm run check:static`, `pnpm run test:component`, and the e2e tests on Chromium, Firefox and WebKit in the same run
with fail-fast off, so a failure on any one engine fails CI. It runs on a push to `main` and on pull
requests when a file it depends on changes: its path filter covers the app folder, the workflow and action files
the frontend workflow uses, and the backend workflow tests that the rule matrix cites. The browser tests start the
real backend, so the path filter also covers the backend solution folder (`src/backend/resume-constructor-core/`),
`global.json` and the `setup-dotnet` action, and the e2e job runs that action before the tests: it installs the .NET
SDK of `global.json`, restores the backend in locked mode and builds it in Release. A
newer push to a pull request cancels the older run. CI installs pnpm from `packageManager` and Node from
`.node-version` and installs with the lockfile frozen, and every job has a timeout, read-only permissions, the pinned
runner and actions pinned by commit SHA. No job uses a container: no workflow file and no action file has a service
container, a job container or a line that names Docker.
