# GSD core and Node

[GSD core](https://github.com/open-gsd/gsd-core) 1.25.0 is committed in `.claude/` (Claude Code) and `.codex/` (Codex), so a clone already has it. Do not run the GSD installer again after cloning.

GSD runs on Node.js. Node itself is not committed: the version pinned in [node.json](node.json) goes into the gitignored `.local/` folder, once per clone. Git worktrees use the main checkout's copy. Nothing changes the user or machine `PATH`.

## After cloning

Run once from the repository root, then start a new Claude Code or Codex session:

| System | Command |
| --- | --- |
| Windows | `powershell -NoProfile -ExecutionPolicy Bypass -File tools/node-setup/setup.ps1` |
| Linux x64 | `sh tools/node-setup/setup.sh` |

If Node.js 24 or newer is already on `PATH`, you can skip this. On other systems, install it yourself.

Accept the project hooks when Claude Code asks. In Codex, trust them once with `/hooks`.

## How agents find Node

- Claude Code: [session-path.sh](session-path.sh) puts it on `PATH` for Bash tool calls when a session starts. PowerShell tool calls do not get it; run the line that `setup.ps1` prints there.
- Codex cannot change `PATH`, so its session hook prints the `PATH` line for the agent to use.
- GSD hooks run through [hook.sh](hook.sh), or [hook.ps1](hook.ps1) for Codex on Windows.

## Updating GSD

The GSD installer writes this computer's paths into its files, so run [gsd-portable.cjs](gsd-portable.cjs) after it. In Git Bash, from the root of the main checkout:

```sh
eval "$(sh tools/node-setup/setup.sh)"
npx @opengsd/gsd-core@latest --claude --codex --local --relative-includes
node tools/node-setup/gsd-portable.cjs
```

Then commit the changes. `node tools/node-setup/gsd-portable.cjs --check` lists any file that would not work in another clone.
