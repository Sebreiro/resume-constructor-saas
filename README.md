# Resume Constructor

A SaaS for building resumes: a .NET 10 backend and a React single-page app, in one repository.

[AGENTS.md](AGENTS.md) is the index of every doc and holds the rules for every change. Start there.

## Repository map

| Path | What it holds |
|------|---------------|
| `src/backend/` | The backend: the .NET solution in `resume-constructor-core/`, its code rules and its docs. Its one host serves the API under `/api/` and keeps its data in a SQLite file |
| `src/frontend/` | The frontend: the browser app in `user-app/`, its checks and its docs. Its dev server gives the one address the product is opened at, and forwards `/api/` to the backend |
| `docs/` | Repository-wide docs: architecture and decisions in `architecture/`, working rules in `workflow/` |
| `.github/` | The CI workflows and the local actions they share |
| `tools/node-setup/` | Scripts that give GSD a local Node after cloning |
| `.claude/`, `.codex/` | The GSD planning tool, committed for Claude Code and Codex |
| `global.json` | The pinned .NET SDK and the test runner |
| `.editorconfig` | The text conventions: UTF-8, LF, and four spaces, or two in project, JSON and YAML files and in the frontend app |

## Start the product

These steps take a fresh checkout to the open page. You need:

- The .NET SDK named in `global.json`; a newer patch of the same feature band also works.
- Exactly the Node version in `src/frontend/user-app/.node-version`, and the pnpm version in the `packageManager`
  field of the app's `package.json`. With that Node installed, `corepack enable pnpm` provides that pnpm. The
  app's `check:toolchain` script fails on any other version. The Node that the
  [node setup](tools/node-setup/README.md) scripts download serves the planning tool only: it is not put on
  `PATH`.
- No Docker, no container and no database server.

Then:

1. Open two terminals at the repository root.
2. In the first terminal, start the backend:

   ```sh
   dotnet run --project src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot
   ```

   The first start restores and builds the backend, and makes the database file (see [Local data](#local-data)).
   The backend then listens on `http://localhost:5080`.
3. In the second terminal, start the web app:

   ```sh
   cd src/frontend/user-app
   pnpm install --frozen-lockfile
   pnpm dev
   ```

   Where `corepack enable pnpm` was not run, write `corepack pnpm` in place of `pnpm`.
4. Open `http://localhost:5173`. The page shows the product name, "Resume Constructor", the links "Sign in" and
   "Sign up", the language select and the line "The service is ready."

`http://localhost:5173` is the one address of the product. The page calls only that address: the dev server
forwards every request under `/api/` to the backend on `http://localhost:5080`. Nobody opens the backend's own
address in a browser. To forward to a backend at another address, set the environment variable `BACKEND_URL`
before `pnpm dev`.

When the page shows that the server failed to answer, the backend is not running or is not on the address the dev
server forwards to. When the page shows stale data, the browser still holds the mock service worker that the dev
server served before it used the real backend: unregister it once in the browser's developer tools.

Stop each program with Ctrl+C in its terminal.

### Walk the account flow

A local run sends no e-mail over a network. The backend writes each e-mail as one text file into `.local/mail/`
under the repository root (see [Local data](#local-data)), and a developer reads the file in place of an inbox:

1. Start the product, as above.
2. Open `http://localhost:5173/sign-up`. Enter an address, such as `ada@example.test`, and a password of 12
   characters or more, accept the two documents and press "Create account". The page shows "Check your inbox".
3. Read the newest file in `.local/mail/`. A file name starts with the UTC time of the e-mail, so the newest file
   is the last one by name. Its subject line reads "Verify your e-mail address", and its body holds one link.
4. Open that link in the browser. The page says that the address is verified.
5. Open `http://localhost:5173/sign-in` and sign in with the address and the password. The account page shows
   the address.

A forgotten password takes the same road: `/forgot-password` sends an e-mail with the subject "Set a new
password", and its link opens the page that sets the new one.

The account pages of the local run, each under `http://localhost:5173`:

| Page | What it is for |
|------|----------------|
| `/sign-up` | Makes an account from an e-mail address and a password |
| `/verify-email` | Opened by the link of the verification e-mail; verifies the address |
| `/sign-in` | Signs in; an address that is not verified yet can ask for the e-mail again here |
| `/forgot-password` | Asks for the e-mail with the link that sets a new password |
| `/reset-password` | Opened by the link of that e-mail; sets the new password |
| `/account` | The page of the signed-in user; a visitor is sent to `/sign-in` |
| `/terms`, `/privacy` | The two documents a sign-up accepts |

Three numbers show on a local run, each a setting of the backend:

- One account gets an e-mail of one kind at most once a minute (`Account:MailInterval`). "Send the e-mail again"
  within that minute writes no new file.
- Five wrong passwords in a row lock an account for five minutes (`Account:LockoutMaxFailedAttempts`,
  `Account:LockoutDuration`).
- One client address may send five sign-ins in ten minutes, and as many sign-ups, resent verification e-mails and
  forgotten-password requests (`RateLimits`).

A setting is changed for one run by an environment variable with the name of the setting and two underscores in
place of each colon, set before `dotnet run`: `Account__MailInterval`, `Mail__PollInterval`. The
[host's docs](src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md#settings)
list every setting with its default, and say which ones a host outside the Development environment has to be
given.

## Local data

- The backend keeps its data in one SQLite file, `.local/data/resume-constructor.db` under the repository root.
  It makes the folder and the file at its first start, and it applies the migrations itself at every start. No
  command sets the database up.
- Git skips the folder `.local/`, so neither the file nor a caught e-mail is ever committed.
- That file is the default of the Development environment only, which is the environment the `dotnet run` step
  above starts the backend in. In any other environment the backend has no default: it does not start until the
  setting names a file, and its error names the setting.
- The setting `Database:Path`, or the environment variable `Database__Path`, names another file. The
  [host's docs](src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md) say how
  a path is resolved.
- When the backend cannot make or open the file, it does not start: it ends with an exit code other than zero, and
  one error line of its log names the full path of the file.
- When a start was killed during a migration, the next start can wait on the migration lock that the killed one
  left in the file, and never begins to listen. Stop the backend and delete the file, with the `-shm` and `-wal`
  files beside it. The next start makes a new one. The file holds only the data of this machine's local run.
- The backend writes every e-mail of the local run into the folder `.local/mail/` under the repository root, and
  makes the folder when it is missing. One e-mail is one UTF-8 text file with the extension `.txt` that a person
  can read: the lines `To`, `From`, `Subject` and `Language`, an empty line and the body, which holds the link of
  a verification e-mail or of a reset e-mail. Nothing is sent over a network, so any address can be signed up,
  and no real mailbox is reached.
- The backend never deletes a caught e-mail. Empty the folder whenever you like.
- That folder is the default of the Development environment only, like the database file. The setting
  `MailCatcher:Folder`, or the environment variable `MailCatcher__Folder`, names another folder; a relative path
  is resolved as the database path is.
- The links of the e-mails start with the setting `App:PublicAddress`, `http://localhost:5173` on a local run.
  When the web app is opened at another address, set the environment variable `App__PublicAddress` to it before
  the backend starts.

## Build and check

Backend, from the repository root:

```sh
dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release
dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release
```

Frontend, from `src/frontend/user-app/`:

```sh
pnpm install --frozen-lockfile
pnpm check
```

[Verification](docs/workflow/verification.md) lists every check and what CI runs.
