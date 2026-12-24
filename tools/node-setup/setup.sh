#!/bin/sh
# Installs the Node pinned in node.json into the main checkout's gitignored .local/tools/node/ and prints one shell
# PATH line on stdout. A second run downloads nothing. It changes no user or machine PATH.
# Usage: eval "$(sh tools/node-setup/setup.sh)"
# Git Bash on Windows hands the installation to setup.ps1; Linux x64 needs curl, sha256sum and tar with xz.
set -eu
fail() { printf 'setup.sh: %s\n' "$1" >&2; exit 1; }

here=$(cd "$(dirname "$0")" && pwd)
if command -v cygpath >/dev/null 2>&1; then here=$(cygpath -m "$here"); fi
command -v git >/dev/null 2>&1 || fail 'git is not on PATH'
. "$here/find-node.sh"
node_platform=
if repo_node "${here%/tools/node-setup}"; then
  printf 'Node %s is already installed; nothing downloaded.\n' "$node_version" >&2
else
  case $node_platform in
    win32-x64)
      powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$here/setup.ps1")" >/dev/null || exit 1 ;;
    linux-x64)
      [ -n "${node_local:-}" ] || fail 'no .git folder found for this checkout'
      file=node-v$node_version-linux-x64.tar.xz
      sha=$(grep -F "\"$file\"" "$here/node.json" | grep -oE '[0-9a-f]{64}') || fail "node.json has no pin for $file"
      mkdir -p "$node_local/tools/node"
      staging=$(mktemp -d "$node_local/tools/node/.setup.XXXXXX")
      trap 'rm -rf "$staging"' EXIT
      printf 'Downloading %s.\n' "$file" >&2
      curl --fail --silent --show-error --location --proto '=https' --output "$staging/$file" \
        "https://nodejs.org/download/release/v$node_version/$file"
      printf '%s  %s\n' "$sha" "$staging/$file" | sha256sum -c - >/dev/null || fail "$file does not match node.json"
      tar -xJf "$staging/$file" -C "$staging"
      mv "$staging/node-v$node_version-linux-x64" "$node_local/tools/node/" ;;
    *) fail "no pinned Node for $(uname -sm); install Node.js 24 or newer yourself and put it on PATH" ;;
  esac
  repo_node "${here%/tools/node-setup}" || fail 'Node is still missing after the installation'
fi
dir=$node_dir
if command -v cygpath >/dev/null 2>&1; then dir=$(cygpath -u "$dir"); fi
[ "$("$dir/$node_exe" --version)" = "v$node_version" ] || fail "$dir/$node_exe is not Node $node_version"
printf "export PATH='%s':\"\$PATH\"\n" "$(printf '%s' "$dir" | sed "s/'/'\\\\''/g")"
