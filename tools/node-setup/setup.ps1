# Installs the Node pinned in node.json into the main checkout's gitignored .local/tools/node/ and prints one
# PowerShell PATH line on stdout. A second run downloads nothing. It changes no user or machine PATH.
# Usage: setup.ps1 [-Archive <local copy of the zip>]
# The archive's SHA-256 is checked before it is unpacked. Messages go to stderr.
param([string]$Archive)
$ErrorActionPreference = 'Stop'

function Say([string]$message) { [Console]::Error.WriteLine($message) }
function Fail([string]$message) { Say "setup.ps1: $message"; exit 1 }

. (Join-Path $PSScriptRoot 'find-node.ps1')
if (-not (Get-Command git -CommandType Application -ErrorAction SilentlyContinue)) { Fail 'git is not on PATH' }
$top = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$local = Get-RepoLocal $top
if (-not $local) { Fail "no .git folder found for $top" }

$manifest = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'node.json') | ConvertFrom-Json
$version = $manifest.version
$pin = $manifest.archives.'win32-x64'
$folder = "node-v$version-win-x64"
if ($pin.file -ne "$folder.zip" -or $pin.sha256 -notmatch '^[0-9a-f]{64}$') { Fail 'node.json has no valid win32-x64 pin' }
$install = Join-Path $local "tools\node\$folder"
$node = Join-Path $install 'node.exe'
$download = Join-Path $local "downloads\node\$($pin.file)"

function Assert-Archive([string]$file) {
  $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash.ToLowerInvariant()
  if ($actual -ne $pin.sha256) { Fail "$file has SHA-256 $actual; node.json expects $($pin.sha256)" }
}

if (Test-Path -LiteralPath $node -PathType Leaf) {
  Say "Node $version is already installed; nothing downloaded."
} else {
  $toolsRoot = Split-Path -Parent $install
  New-Item -ItemType Directory -Force -Path $toolsRoot, (Split-Path -Parent $download) | Out-Null
  $nonce = [guid]::NewGuid().ToString('N')
  $part = "$download.$nonce.part"
  $staging = Join-Path $toolsRoot ".$nonce.tmp"
  try {
    if (-not (Test-Path -LiteralPath $download -PathType Leaf)) {
      if ($Archive) {
        Say "Copying $Archive."
        Copy-Item -LiteralPath $Archive -Destination $part
      } else {
        $url = "https://nodejs.org/download/release/v$version/$($pin.file)"
        Say "Downloading $url."
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        $ProgressPreference = 'SilentlyContinue'
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $part
      }
      Assert-Archive $part
      Move-Item -LiteralPath $part -Destination $download
    }
    Assert-Archive $download
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::ExtractToDirectory($download, $staging)
    if (Test-Path -LiteralPath $install) { Fail "$install exists without node.exe; delete that folder and rerun" }
    Move-Item -LiteralPath (Join-Path $staging $folder) -Destination $install
  } finally {
    if (Test-Path -LiteralPath $part) { Remove-Item -LiteralPath $part -Force }
    if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
  }
  Say "Installed Node $version."
}
$reported = & $node --version
if ($reported -ne "v$version") { Fail "$node reports '$reported'; expected v$version" }
Write-Output "`$env:Path = '$($install.Replace("'", "''"))' + [IO.Path]::PathSeparator + `$env:Path"
