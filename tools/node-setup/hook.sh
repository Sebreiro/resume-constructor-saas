#!/bin/sh
# Runs one agent hook on the repository's Node:
#   sh "$CLAUDE_PROJECT_DIR"/tools/node-setup/hook.sh "$CLAUDE_PROJECT_DIR"/.claude/hooks/<file> [args...]
# Hook processes do not get the PATH that session-path.sh sets, so every GSD hook command goes through this file.
# It uses the pinned Node, else node on PATH. Without either it prints one hint and exits 1, which Claude Code shows
# as a hook error without blocking the tool call (only exit 2 blocks). stdin, stdout and the exit status pass through.
hook=${1:-}
[ $# -eq 0 ] || shift
if [ ! -f "$hook" ]; then echo "hook.sh: no hook file ${hook:-(none given)}" >&2; exit 1; fi

here=$(cd "$(dirname "$0")" && pwd)
. "$here/find-node.sh"
if repo_node "$here/../.."; then
  if command -v cygpath >/dev/null 2>&1; then node_dir=$(cygpath -u "$node_dir"); fi
  PATH=$node_dir:$PATH
  export PATH
elif ! command -v node >/dev/null 2>&1; then
  echo "hook.sh: no Node for ${hook##*/}; run tools/node-setup/setup.ps1 or setup.sh once (tools/node-setup/README.md)" >&2
  exit 1
fi
case $hook in
  *.sh) exec bash "$hook" "$@" ;;
  *) exec node "$hook" "$@" ;;
esac
