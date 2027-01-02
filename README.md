# Resume Constructor

A SaaS for building resumes: a .NET 10 backend and a React single-page app, in one repository.

[AGENTS.md](AGENTS.md) is the index of every doc and holds the rules for every change. Start there.

## Repository map

| Path | What it holds |
|------|---------------|
| `src/backend/` | The backend: the .NET solution in `resume-constructor-core/`, its code rules and its docs. Its one host serves the API under `/api/` and keeps its data in a SQLite file |
| `src/frontend/` | The frontend: the browser app in `user-app/`, its checks and its docs. Its dev server gives the one address the product is opened at, and forwards `/api/` and the page of the local Google stand-in to the backend |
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
forwards every request under `/api/` to the backend on `http://localhost:5080`, and with it the page of the local
stand-in for Google under `/dev/google-stand-in/` (see [Google sign-in](#google-sign-in)). Nobody opens the
backend's own address in a browser. To forward to a backend at another address, set the environment variable
`BACKEND_URL` before `pnpm dev`.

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
5. Open `http://localhost:5173/sign-in` and sign in with the address and the password. The page "Your resumes"
   opens. Press "Account" in the header: the account page shows the address.
6. Sign up with Google, with no Google account. Press "Sign out", open `http://localhost:5173/sign-up` and press
   "Continue with Google". The browser opens the developer page "Google stand-in (development only)", which the
   backend serves in place of Google. Enter another address, such as `grace@example.test`, and press "Continue".
   The page "Sign up with Google" shows that address: accept the two documents and create the account. The
   page "Your resumes" opens. From now on "Continue with Google" on the sign-in page, with the same address on the
   developer page, opens this account. [Google sign-in](#google-sign-in) says what the stand-in is.
7. Press "Library" in the header. The page holds the profile, the contacts, the summaries, the work experience,
   the education, the skills, the languages, the projects, the certifications and the sections of the user's own. Add a
   contact and a job with its role, and load the page again: both are still there. Another account sees none of it.

A forgotten password takes the same road: `/forgot-password` sends an e-mail with the subject "Set a new
password", and its link opens the page that sets the new one.

The pages of the local run, each under `http://localhost:5173`:

| Page | What it is for |
|------|----------------|
| `/sign-up` | Makes an account from an e-mail address and a password, or starts a sign-up with Google |
| `/sign-up/google` | Finishes a sign-up with Google: shows the address Google gave and takes the acceptance of the two documents |
| `/verify-email` | Opened by the link of the verification e-mail; verifies the address |
| `/sign-in` | Signs in; an address that is not verified yet can ask for the e-mail again here |
| `/forgot-password` | Asks for the e-mail with the link that sets a new password |
| `/reset-password` | Opened by the link of that e-mail; sets the new password |
| `/resumes` | The resumes of the signed-in user, and the first page after a sign-in; a visitor is sent to `/sign-in` |
| `/resumes/{id}` | One resume of the signed-in user; a visitor is sent to `/sign-in` |
| `/account` | The page of the signed-in user, who adds and removes the ways to sign in here, a password and Google; a visitor is sent to `/sign-in` |
| `/library` | The library of the signed-in user: the profile with the contacts, the summaries, the work experience, the education, the skills, the languages, the projects, the certifications and the sections of the user's own; a visitor is sent to `/sign-in` |
| `/terms`, `/privacy` | The two documents a sign-up accepts |

Three numbers show on a local run, each a setting of the backend:

- One account gets an e-mail of one kind at most once a minute (`Account:MailInterval`). "Send the e-mail again"
  within that minute writes no new file.
- Five wrong passwords in a row lock an account for five minutes (`Account:LockoutMaxFailedAttempts`,
  `Account:LockoutDuration`).
- One client address may send five sign-ins in ten minutes, and as many sign-ups, resent verification e-mails,
  forgotten-password requests and sign-ups with Google, and it may start a Google sign-in twenty times
  (`RateLimits`).

A setting is changed for one run by an environment variable with the name of the setting and two underscores in
place of each colon, set before `dotnet run`: `Account__MailInterval`, `Mail__PollInterval`. The
[host's docs](src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md#settings)
list every setting with its default, and say which ones a host outside the Development environment has to be
given.

### Google sign-in

A local run needs nothing from Google: no Google account, no client and no secret. In the Development
environment the backend answers as the identity provider itself. "Continue with Google" opens a developer page
under the one address of the product, `http://localhost:5173/dev/google-stand-in/`, and the e-mail address typed
there is the Google account that signs in. The page is in English only, and no host outside the Development
environment serves it. The same client code asks the stand-in and Google; only the settings differ.
[Decision record 0007](src/backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md) states the
design.

The backend asks the stand-in at its own listening address, which the setting `Google:Authority` names: on a
local run `http://localhost:5080/dev/google-stand-in`. When the backend listens on another address, set the
environment variable `Google__Authority` to that address followed by `/dev/google-stand-in` before `dotnet run`.

To ask Google itself, a host needs two values of a Google OAuth client, its client id and its client secret.
The repository owner makes the client at Google:

- The client has the type for a web application and asks for the scopes `openid` and `email` only.
- Google shows the client secret once, when the client is made. Store it at that moment.
- Every environment gets one redirect address registered at the client: the public address of that environment,
  which is its setting `App:PublicAddress`, followed by `/api/account/google/callback`. For the local run that
  is `http://localhost:5173/api/account/google/callback`. Google compares the address letter by letter, with
  the scheme, the case and a trailing slash, and a sign-in from an address that is not registered ends at
  Google with an error.

The two values are never written into a settings file and never committed. A host gets them in one of two ways:

- From the environment variables `Google__ClientId` and `Google__ClientSecret`. This is the way of every host
  outside the Development environment.
- In the Development environment only, from the user secrets of the host project, which .NET keeps in a file
  of the user's profile on that machine, outside the repository and not encrypted. From the folder
  `src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot`:

  ```sh
  dotnet user-secrets set "Google:ClientId" "<the client id>"
  dotnet user-secrets set "Google:ClientSecret" "<the client secret>"
  ```

  An environment variable wins over a user secret of the same setting.

A host outside the Development environment does not start without the two values: its error names the missing
setting and never a value. It does not start either when `Google:Provider` names the stand-in, or when
`Google:Authority` is not an `https` address. Its settings file already names Google as the provider and
`https://accounts.google.com` as the authority, so there the two values are all it has to be given for Google.

To run the local product against Google, give the backend four settings, not two. The Development settings
file names the stand-in as the provider and pins the authority to the address of the stand-in, so both are set
beside the two client values, from the same folder:

```sh
dotnet user-secrets set "Google:Provider" "Google"
dotnet user-secrets set "Google:Authority" "https://accounts.google.com"
dotnet user-secrets set "Google:ClientId" "<the client id>"
dotnet user-secrets set "Google:ClientSecret" "<the client secret>"
```

The local redirect address above has to be registered at the client. While the four are set, every local run of
the backend on that machine asks Google. To go back to the stand-in, remove the four, each with
`dotnet user-secrets remove "<setting>"`, or remove every user secret of the host with
`dotnet user-secrets clear`.

No test reads these values. The integration tests and the backend that the browser tests start set the
provider, the authority, the client id and the client secret themselves, to the stand-in, so a developer's own
values never reach a test and no test asks Google. `HostSettingsTests` in the integration tests prove it for
the test host, and that no settings file holds a client id or a client secret other than the fixed values of
the stand-in, which are no secrets.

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
- A file that a newer build of the backend has migrated does not fit an older one. A build that knows the skills, the
  education and the projects of the library leaves the file as it is and starts, but it is not ready: the start page
  says so, and an error line of the log names the migration it does not know. A build from before them starts all the
  same, and answers an error for each account that holds an item it does not know. Nothing in the file is lost either
  way. Start the newer build again, or delete the file as above to begin with an empty one.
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
