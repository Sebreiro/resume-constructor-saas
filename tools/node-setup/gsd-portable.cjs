'use strict';
// Makes the installed GSD files work from any clone. The GSD installer writes this computer's paths into its hook
// commands and Codex agents; this script points the hooks at the launchers in this folder and makes the paths relative.
// Run it after every GSD install or update:
//   node tools/node-setup/gsd-portable.cjs           rewrite the files
//   node tools/node-setup/gsd-portable.cjs --check   change nothing; list what is not portable and exit 1
const fs = require('node:fs');
const path = require('node:path');

const ROOT = path.resolve(__dirname, '../..');
const check = process.argv.includes('--check');
const findings = [];
const rewritten = {'.claude': [], '.codex': []};

const {tryFileHash, recordManifestFileHashes} =
  require(path.join(ROOT, '.codex/gsd-core/bin/lib/install-manifest-record.cjs'));

function save(file, before, after) {
  if (before === after) return;
  const relative = path.relative(ROOT, file).replaceAll('\\', '/');
  findings.push(relative);
  if (check) return;
  const preHash = tryFileHash(file);
  fs.writeFileSync(file, after);
  rewritten[relative.split('/')[0]].push({path: file, preHash});
}
function editJson(name, edit) {
  const file = path.join(ROOT, name);
  const before = fs.readFileSync(file, 'utf8');
  const data = JSON.parse(before);
  edit(data);
  const after = JSON.stringify(data, null, 2) + '\n';
  // Only content counts, not formatting.
  if (JSON.stringify(JSON.parse(before)) !== JSON.stringify(data)) save(file, before, after);
}

// Claude Code: every command that runs a file in .claude/hooks goes through hook.sh.
editJson('.claude/settings.local.json', settings => {
  for (const hook of Object.values(settings.hooks).flat().flatMap(group => group.hooks)) {
    const name = /\.claude\/hooks\/([\w.-]+\.(?:c?js|sh))/.exec(hook.command)?.[1];
    if (!name) continue;
    hook.command = `sh "$CLAUDE_PROJECT_DIR"/tools/node-setup/hook.sh "$CLAUDE_PROJECT_DIR"/.claude/hooks/${name}`;
    delete hook.shell;
  }
});

// Codex: the same, finding the checkout through git, plus the session hook that tells the agent where Node is.
const shell = run => `sh -c 'top=$(git rev-parse --show-toplevel 2>/dev/null) || exit 0; ${run}'`;
const powershell = run => 'powershell -NoProfile -ExecutionPolicy Bypass -Command "try { $top = git rev-parse '
  + `--show-toplevel 2>$null; if ($top) { ${run} } } catch {}; exit 0"`;
editJson('.codex/hooks.json', settings => {
  for (const hook of Object.values(settings.hooks).flat().flatMap(group => group.hooks)) {
    const name = /\.codex[\\/]hooks[\\/]([\w-]+)\.(?:cmd|c?js)/.exec(hook.command)?.[1];
    if (!name) continue;
    hook.command = shell(`exec sh "$top/tools/node-setup/hook.sh" "$top/.codex/hooks/${name}.js"`);
    hook.commandWindows = powershell(
      `& (Join-Path $top 'tools/node-setup/hook.ps1') (Join-Path $top '.codex/hooks/${name}.js')`);
  }
  // A reinstall does not recognize the rewritten hook and adds its own again, so identical groups are dropped.
  for (const [event, groups] of Object.entries(settings.hooks)) {
    settings.hooks[event] = [...new Map(groups.map(group => [JSON.stringify(group), group])).values()];
  }
  const start = settings.hooks.SessionStart ??= [];
  if (!JSON.stringify(start).includes('session-path')) {
    start.push({hooks: [{
      type: 'command',
      command: shell('sh "$top/tools/node-setup/session-path.sh" --codex; exit 0'),
      commandWindows: powershell(`& (Join-Path $top 'tools/node-setup/session-path.ps1')`),
      timeout: 10,
    }]});
  }
});

// Everything else: this checkout's absolute path becomes relative to the repository root, the form GSD's own
// --relative-includes uses, or relative to the file itself in .cmd files.
const root = ROOT.replaceAll('\\', '/') + '/';
const literal = text => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const absolute = new RegExp(literal(root).replaceAll('/', '[\\\\/]+'), 'gi');
for (const folder of ['.claude', '.codex']) {
  for (const entry of fs.readdirSync(path.join(ROOT, folder), {recursive: true, withFileTypes: true})) {
    const file = path.join(entry.parentPath, entry.name);
    if (!entry.isFile() || path.relative(ROOT, file).startsWith(path.join('.claude', 'worktrees'))) continue;
    const before = fs.readFileSync(file, 'utf8');
    save(file, before, before.replace(absolute, entry.name.endsWith('.cmd') ? '%~dp0../../' : ''));
  }
  // GSD's own record of intended edits, so its next update does not report these files as local changes.
  if (!check) recordManifestFileHashes(path.join(ROOT, folder), rewritten[folder]);
}

const files = [...new Set(findings)];
if (files.length === 0) console.log('GSD files are portable.');
else console.log(`${check ? 'Not portable' : 'Rewrote'}:\n  ${files.join('\n  ')}`);
process.exitCode = check && files.length > 0 ? 1 : 0;
