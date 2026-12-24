# Runs one Codex hook on the repository's Node on Windows; hook.sh is its shell twin.
# Usage: hook.ps1 <hook file>
param([Parameter(Mandatory = $true)][string]$Hook)
. (Join-Path $PSScriptRoot 'find-node.ps1')
$node = Get-RepoNode ([System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..')))
if (-not $node) {
  $command = Get-Command node.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($command) { $node = $command.Source }
}
if (-not $node) {
  [Console]::Error.WriteLine("hook.ps1: no Node for $(Split-Path -Leaf $Hook); run tools/node-setup/setup.ps1 once (tools/node-setup/README.md)")
  exit 1
}
& $node $Hook
exit $LASTEXITCODE
