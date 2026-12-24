#!/bin/sh
# SessionStart hook: puts the repository's Node on PATH for this agent session.
# Claude Code: appends one export line to $CLAUDE_ENV_FILE, which later Bash tool calls load.
# Codex (--codex) cannot change PATH, so the line is printed as session context instead.
# Without the pinned Node or any other node, it prints how to install it. It never fails the session.
here=$(cd "$(dirname "$0")" && pwd) || exit 0
. "$here/find-node.sh" || exit 0
if ! repo_node "$here/../.."; then
  command -v node >/dev/null 2>&1 || echo 'GSD needs Node.js and this clone has none yet. Tell the user to run once from the repository root: powershell -NoProfile -ExecutionPolicy Bypass -File tools/node-setup/setup.ps1 (Linux: sh tools/node-setup/setup.sh), then start a new session.'
  exit 0
fi
if command -v cygpath >/dev/null 2>&1; then node_dir=$(cygpath -u "$node_dir"); fi
line="export PATH='$(printf '%s' "$node_dir" | sed "s/'/'\\\\''/g")':\"\$PATH\""
if [ "${1:-}" = --codex ]; then
  printf 'Node %s for this repository. In each shell command run first: %s\n' "$node_version" "$line"
elif [ -n "${CLAUDE_ENV_FILE:-}" ]; then
  grep -qxF "$line" "$CLAUDE_ENV_FILE" 2>/dev/null || printf '%s\n' "$line" >> "$CLAUDE_ENV_FILE"
fi
exit 0
