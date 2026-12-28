# KYZE: toggle OptiScaler (upscaler) or MVFG (frame generation) in data\7952987A\settings.ini.
param([Parameter(Mandatory)][ValidateSet('optiscaler', 'mvfg')][string]$Item)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $PSScriptRoot
if (Get-Process -Name kyze -ErrorAction SilentlyContinue) {
    Write-Warning 'Close the game before changing this setting.'
    exit 1
}
$engineDir = if (Test-Path (Join-Path $here 'engine')) { Join-Path $here 'engine' } else { $PSScriptRoot }
if ($Item -eq 'optiscaler' -and -not (Test-Path (Join-Path $engineDir 'optiscaler\nvngx.dll'))) {
    Write-Warning 'Missing engine\optiscaler\nvngx.dll. Add OptiScaler files to engine\optiscaler\ first.'
    exit 1
}
$ini = Join-Path $here 'data\7952987A\settings.ini'
if (-not (Test-Path $ini)) {
    New-Item -ItemType Directory -Force (Split-Path $ini) | Out-Null
    $rec = Join-Path $here 'launcher\settings-recommended.ini'
    if (Test-Path $rec) { Copy-Item $rec $ini } else { Set-Content $ini '' }
}
$script:text = [IO.File]::ReadAllText($ini)
function Read-Key($k) { if ($script:text -match "(?m)^$k[ \t]*=[ \t]*([^;\r\n]*)") { $Matches[1].Trim() } }
function Set-Key($k, $v) {
    $re = [regex]"(?m)^$k[ \t]*=[^\r\n]*"
    if ($re.IsMatch($script:text)) { $script:text = $re.Replace($script:text, "$k = $v", 1) }
    else { $script:text = "$k = $v`r`n" + $script:text }
}
if ($Item -eq 'optiscaler') {
    if ((Read-Key 'upscaler') -eq 'optiscaler') {
        Set-Key 'upscaler' 'fsr'
        $msg = 'OptiScaler disabled; switched back to FSR.'
    } else {
        Set-Key 'upscaler' 'optiscaler'
        $msg = 'OptiScaler enabled. Run again to switch back to FSR.'
    }
} else {
    if ((Read-Key 'frame_generator') -eq 'mvfg' -and (Read-Key 'frame_generation') -ne 'off') {
        Set-Key 'frame_generation' 'off'
        $msg = 'MVFG disabled (frame_generation = off).'
    } else {
        Set-Key 'frame_generator' 'mvfg'
        Set-Key 'frame_generation' '2x'
        $msg = 'MVFG enabled (frame_generator = mvfg, frame_generation = 2x).'
    }
}
[IO.File]::WriteAllText($ini, $script:text)
Write-Host $msg -ForegroundColor Green
