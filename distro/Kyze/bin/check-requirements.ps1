$ErrorActionPreference = 'SilentlyContinue'
$here = Split-Path -Parent $PSScriptRoot
$engine = if (Test-Path (Join-Path $here 'engine\kyze.exe')) { Join-Path $here 'engine' } else { $PSScriptRoot }

Write-Host '=== KYZE System Requirements Check ===' -ForegroundColor Cyan
$os = Get-CimInstance Win32_OperatingSystem
$ramGb = [math]::Round($os.TotalVisibleMemorySize / 1MB, 1)
$commitGb = [math]::Round($os.TotalVirtualMemorySize / 1MB, 1)
Write-Host "OS: $($os.Caption) (Build $($os.BuildNumber))"
Write-Host "RAM: $ramGb GB | Total Commit (RAM + Pagefile): $commitGb GB"
if ($commitGb -lt 32) {
    Write-Warning "Recommended total virtual memory is 32 GB+ (increase Windows pagefile if needed)."
}

Get-CimInstance Win32_VideoController | ForEach-Object {
    Write-Host "GPU: $($_.Name) | Driver: $($_.DriverVersion)"
}

Write-Host "`n=== KYZE Files Check ===" -ForegroundColor Cyan
$checks = @(
    @('Engine (kyze.exe)', (Join-Path $engine 'kyze.exe')),
    @('D3D12 Agility SDK (D3D12Core.dll)', (Join-Path $engine 'D3D12\D3D12Core.dll')),
    @('SDL3.dll', (Join-Path $engine 'SDL3.dll')),
    @('Intel XeSS (libxess.dll)', (Join-Path $engine 'xess\libxess.dll')),
    @('Game Folder (game-dir.txt)', (Join-Path $here 'game-dir.txt'))
)
foreach ($c in $checks) {
    $ok = Test-Path $c[1]
    $status = if ($ok) { '[OK]' } else { '[MISSING]' }
    $color = if ($ok) { 'Green' } else { 'Yellow' }
    Write-Host "$status $($c[0]) -> $($c[1])" -ForegroundColor $color
}
