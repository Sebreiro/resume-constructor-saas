# Codex SessionStart hook on Windows: prints the repository's Node folder as session context, or how to install it.
# session-path.sh is its shell twin. It never fails the session.
$ErrorActionPreference = 'SilentlyContinue'
. (Join-Path $PSScriptRoot 'find-node.ps1')
$node = Get-RepoNode ([System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..')))
if ($node) {
  $dir = (Split-Path -Parent $node).Replace("'", "''")
  Write-Output "Node for this repository. In each PowerShell command run first: `$env:Path = '$dir' + [IO.Path]::PathSeparator + `$env:Path"
} elseif (-not (Get-Command node.exe -CommandType Application)) {
  Write-Output 'GSD needs Node.js and this clone has none yet. Tell the user to run once from the repository root: powershell -NoProfile -ExecutionPolicy Bypass -File tools/node-setup/setup.ps1, then start a new session.'
}
exit 0
