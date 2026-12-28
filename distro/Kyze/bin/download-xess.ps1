$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $PSScriptRoot
$engine = if (Test-Path (Join-Path $here 'engine')) { Join-Path $here 'engine' } else { $PSScriptRoot }
$dest = Join-Path $engine 'xess'
New-Item -ItemType Directory -Force -Path $dest | Out-Null

Write-Host 'Checking latest Intel XeSS release from GitHub...'
$headers = @{ 'User-Agent' = 'kyze-launcher' }
$rel = Invoke-RestMethod 'https://api.github.com/repos/intel/xess/releases/latest' -Headers $headers
$asset = $rel.assets | Where-Object { $_.name -match '\.zip$' } | Select-Object -First 1
if (-not $asset) { throw 'No XeSS ZIP archive found in the latest release.' }

$tmpZip = Join-Path $env:TEMP 'kyze-xess.zip'
$tmpDir = Join-Path $env:TEMP 'kyze-xess-extract'
if (Test-Path $tmpDir) { Remove-Item $tmpDir -Recurse -Force }
Invoke-WebRequest $asset.browser_download_url -OutFile $tmpZip
Expand-Archive $tmpZip $tmpDir -Force

Get-ChildItem $tmpDir -Recurse -Include 'libxess.dll','libxess_fg.dll','libxell.dll' |
    ForEach-Object { Copy-Item $_.FullName $dest -Force }

Remove-Item $tmpZip -Force -ErrorAction SilentlyContinue
Remove-Item $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Intel XeSS installed in: $dest"
