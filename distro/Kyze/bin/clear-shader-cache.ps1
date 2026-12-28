$here = Split-Path -Parent $PSScriptRoot
$targets = @(
    (Join-Path $here 'cache'),
    (Join-Path $here 'cache-kyze'),
    (Join-Path $here 'engine\cache')
)
foreach ($t in $targets) {
    if (Test-Path $t) {
        Remove-Item -Path (Join-Path $t '*') -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "Cleared cache: $t"
    }
}
Write-Host 'Shader cache cleared.'
