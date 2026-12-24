# Dot-sourced by setup.ps1, session-path.ps1 and hook.ps1; repo_node in find-node.sh is its shell twin.

# The .local folder of the main checkout, which all worktrees share, or $null.
function Get-RepoLocal([string]$top) {
  $common = & git -C $top rev-parse --path-format=absolute --git-common-dir 2>$null
  if ($LASTEXITCODE -ne 0 -or -not $common) { return $null }
  if ((Split-Path -Leaf $common) -ne '.git') { return $null }
  return [System.IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $common) '.local'))
}

# The full path of the Node pinned in node.json, or $null when it is not installed. It never writes anything.
function Get-RepoNode([string]$top) {
  $version = (Get-Content -Raw -LiteralPath (Join-Path $top 'tools/node-setup/node.json') | ConvertFrom-Json).version
  $local = Get-RepoLocal $top
  if (-not $version -or -not $local) { return $null }
  $exe = Join-Path $local "tools\node\node-v$version-win-x64\node.exe"
  if (Test-Path -LiteralPath $exe -PathType Leaf) { return $exe }
  return $null
}
