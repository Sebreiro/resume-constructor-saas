# Sourced by setup.sh, session-path.sh and hook.sh; Get-RepoNode in find-node.ps1 is its PowerShell twin.
# repo_node TOP finds the Node pinned in TOP's node.json under the main checkout's .local, which all worktrees share.
# It sets node_version, node_platform, node_local, node_dir and node_exe, writes nothing, and returns 0 only when the
# executable exists.
repo_node() {
  node_top=$1
  if command -v cygpath >/dev/null 2>&1; then node_top=$(cygpath -m "$1"); fi
  node_version=$(sed -n 's/^ *"version": *"\([0-9.]*\)".*/\1/p' "$node_top/tools/node-setup/node.json" 2>/dev/null | head -n 1)
  [ -n "$node_version" ] || return 1
  case $(uname -sm) in
    MINGW*|MSYS*|CYGWIN*) node_platform=win32-x64 node_folder=node-v$node_version-win-x64 node_exe=node.exe ;;
    'Linux x86_64') node_platform=linux-x64 node_folder=node-v$node_version-linux-x64/bin node_exe=node ;;
    *) return 1 ;;
  esac
  node_common=$(git -C "$node_top" rev-parse --path-format=absolute --git-common-dir 2>/dev/null) || return 1
  [ "${node_common##*/}" = .git ] || return 1
  node_local=${node_common%/.git}/.local
  node_dir=$node_local/tools/node/$node_folder
  [ -f "$node_dir/$node_exe" ]
}
