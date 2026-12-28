# KYZE launcher: starts the game with engine\kyze.exe as an Xbox Series S and waits for it to end.
# Started by kyze.cmd. -Intro keeps the game's intro video.
#
# The game folder is read from game-dir.txt (configure.cmd writes it), and frame_rate / stream_budget
# are read from options.ini at each launch. Cache, saves/settings, and logs stay in cache-kyze\,
# data\, and logs\play.log.
param([switch]$Intro, [switch]$SeriesS)
$modeName = 'KYZE'
$ErrorActionPreference = 'Stop'
$bin = $PSScriptRoot
$here = Split-Path -Parent $bin
$engineDir = if (Test-Path (Join-Path $here 'engine\kyze.exe')) { Join-Path $here 'engine' } else { $bin }
$exe = Join-Path $engineDir 'kyze.exe'

$gameFile = Join-Path $here 'game-dir.txt'
if (-not (Test-Path $gameFile)) { throw 'Missing game-dir.txt: configure the game folder in KyzeLauncher or run configure.cmd first.' }
$gameDir = (Get-Content $gameFile -TotalCount 1).Trim()
$title = Join-Path $gameDir 'game_scarlett_master.exe'
if (-not (Test-Path $title)) { throw "no game at ${title}: run configure.cmd again" }

# options.ini: `key = value` lines, `;` starts a comment. A key left out keeps the value below.
$ini = Join-Path $here 'options.ini'
$opt = @{ frame_rate = '60'; stream_budget = 'default' }
if (Test-Path $ini) {
    foreach ($line in Get-Content $ini) {
        $t = ($line -replace '[;#].*$', '').Trim()
        if (-not $t) { continue }
        $k, $v = $t -split '=', 2 | ForEach-Object { $_.Trim().ToLowerInvariant() }
        # A key this version does not know (left from an older package, as wave_lanes) is skipped, not fatal.
        if ($null -eq $v -or -not $opt.ContainsKey($k)) { Write-Warning "${ini}: skipped, not an option of this version: $line"; continue }
        $opt[$k] = $v
    }
}
if ($opt['frame_rate'] -notin '30', '40', '60') {
    throw "${ini}: frame_rate is 30, 40 or 60, not $($opt['frame_rate'])"
}
if ($opt['stream_budget'] -notmatch '^(default|[1-9][0-9]{0,6})$') {
    throw "${ini}: stream_budget is default or a number of MB (as 2000), not $($opt['stream_budget'])"
}

# Only these switches: none taken over from the shell this is started in.
Get-ChildItem env:LARP_* | ForEach-Object { Remove-Item "env:$($_.Name)" }
$env:LARP_CACHE_DIR = Join-Path $here 'cache-kyze'
$env:LARP_DATA_DIR = Join-Path $here 'data'
$env:LARP_FRAME_RATE = $opt['frame_rate']
$env:LARP_DLSS_PATH = Join-Path $engineDir 'dlss'
$env:LARP_FSR_PATH = Join-Path $engineDir 'fsr'
$env:LARP_DS_TRIGGERS = '1'
$env:LARP_PROMPTS = 'auto'
$env:LARP_TRAINER = '1'
# --- GTX 16 series (DXR tier 1.0): software ray tracing ---
$env:LARP_SOFT_RT = '1'
$env:LARP_SOFT_RT_MISS = '1'
$env:LARP_RDNA1_AMBIENT = '0.85'
$env:LARP_RDNA1_AMBIENT_SHADE = '0.85,0.35'
$env:LARP_RDNA1_AMBIENT_REFLECT = '1.0'
# --- CPU patches ---
$env:LARP_SSE4A_PATCH = '1'
$env:LARP_CLZERO_PATCH = '1'
$env:LARP_CLZERO_PTR_LOOP = '1'
$env:LARP_MWAITX_PATCH = '1'
# --- Threading & frame pacing ---
$env:LARP_WAIT_SPIN_US = '50'
$env:LARP_FRAME_THREAD_PRIORITY = '1'
$env:LARP_AUDIO_DECODE_THREAD = '1'
$env:LARP_PIPELINE_WAIT_MS = '12'
$env:LARP_XESS_PATH = Join-Path $engineDir 'xess'
$env:LARP_DYN_LOD = '15,19,0.5,0.75'
$env:LARP_ALLOW_NO_RT = '1'
$shaderRep = if (Test-Path (Join-Path $engineDir 'shader-replace-softrt')) { Join-Path $engineDir 'shader-replace-softrt' } else { Join-Path $bin 'shader-replace-softrt' }
$env:LARP_SHADER_REPLACE = $shaderRep

# NVIDIA shader heap defaults to 512 MiB which can cause 0x887A0005; raise to 1024 MiB once as admin.
try {
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    $heap = (& $exe nvprofile 2>&1) | Out-String
    $ErrorActionPreference = $prevEap
    if ($heap -match "in no profile|not set|512 MiB") {
        Write-Host 'KYZE: NVIDIA shader heap is at 512 MiB (can cause 0x887A0005). Accept the admin prompt once to raise it to 1024 MiB.'
        Start-Process -FilePath $exe -ArgumentList 'nvprofile' -Verb RunAs -Wait -WindowStyle Hidden
    }
} catch {
    $ErrorActionPreference = 'Stop'
    Write-Warning "KYZE: could not update NVIDIA shader heap ($($_.Exception.Message)). Run fix-nvidia-crash-ADMIN.cmd as administrator."
}

# Memoria: RAM + arquivo de paginacao abaixo de 32 GB fecha o jogo ou deixa texturas sem carregar.
try {
    $os = Get-CimInstance Win32_OperatingSystem
    $commitGb = [math]::Round($os.TotalVirtualMemorySize / 1MB)
    if ($commitGb -lt 32) {
        Write-Warning ("KYZE: RAM + arquivo de paginacao = $commitGb GB. O jogo precisa de 32 GB ou mais (40 recomendado): " +
            "aumente o arquivo de paginacao (Sistema > Sobre > Configuracoes avancadas > Desempenho > Memoria virtual). " +
            "RAM + page file = $commitGb GB; the game needs 32 GB or more (40 recommended): raise the page file.")
    }
} catch { }

$logs = Join-Path $here 'logs'
New-Item -ItemType Directory -Force $env:LARP_CACHE_DIR, $env:LARP_DATA_DIR, $logs | Out-Null
$log = Join-Path $logs 'play.log'
Set-Location $here
$args_ = @('run', "`"$title`"", '--execute')
if ($SeriesS) { $args_ += @('--console', 'series-s') }
if ($opt['stream_budget'] -ne 'default') { $args_ += @('--stream-budget', $opt['stream_budget']) }
$args_ += '--'
if (-not $Intro) { $args_ += '-skipToIIS' }
$buildFile = Join-Path $here 'BUILD.txt'
if (Test-Path -LiteralPath $buildFile) { Write-Host (Get-Content -LiteralPath $buildFile -TotalCount 1) }
Write-Host "game: $title, as an Xbox Series $(if ($SeriesS) { 'S' } else { 'X' })"
Write-Host "options.ini: $($opt['frame_rate']) frames a second, stream budget $($opt['stream_budget'])"
Write-Host "log:  $log"
# Write log directly to logs\play.log
$line = '"' + $exe + '" ' + ($args_ -join ' ') + ' > "' + $log + '" 2>&1'
$p = Start-Process -FilePath $env:ComSpec -ArgumentList ('/d /s /c "' + $line + '"') -NoNewWindow -PassThru
$null = $p.Handle
# prioridade acima do normal para o processo do jogo
for ($i = 0; $i -lt 50; $i++) {
    $game = Get-CimInstance Win32_Process -Filter "ParentProcessId=$($p.Id) AND Name='kyze.exe'" -ErrorAction SilentlyContinue
    if ($game) {
        try { (Get-Process -Id $game.ProcessId).PriorityClass = [System.Diagnostics.ProcessPriorityClass]::AboveNormal } catch { }
        break
    }
    if ($p.HasExited) { break }
    Start-Sleep -Milliseconds 100
}
$p.WaitForExit()
# guarda o log de cada execucao em logs\old / keeps each run's log in logs\old
$old = Join-Path $logs 'old'
New-Item -ItemType Directory -Force $old | Out-Null
$kept = Join-Path $old ("play-$modeName-" + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
Copy-Item -LiteralPath $log -Destination $kept
Write-Host "log: $kept"
Write-Host "exit $($p.ExitCode)"

# Erros conhecidos, explicados / Known errors, explained
$text = Get-Content -LiteralPath $log -Raw -ErrorAction SilentlyContinue
if ($text) { $text = $text -replace '\x1b\[[0-9;]*m', '' }
if ($text) {
    $why = $null
    if ($text -match '(?m)^build\s+unknown \(') {
        $why = "A VERSAO DO SEU JOGO NAO E SUPORTADA: o KYZE so funciona com a build b99f876b do game_scarlett_master.exe (veja a linha 'build' no log). Use os arquivos do jogo dessa build.`nYOUR GAME VERSION IS NOT SUPPORTED: KYZE only runs build b99f876b of game_scarlett_master.exe (see the 'build' line in the log)."
    } elseif ($text -match '(?m)^gpu\s+[^\r\n]*vendor 0x1002' -or ($text -notmatch '(?m)^gpu\s' -and $text -match 'vendor=0x1002')) {
        $why = "ESTA E A VERSAO PARA NVIDIA E SUA PLACA E AMD. RX 6000 ou mais nova: baixe a release 'KYZE AMD'. RX 580 / RX 570: baixe a release 'KYZE RX 580'. RX 5000 e Vega nao funcionam.`nTHIS IS THE NVIDIA BUILD AND YOUR CARD IS AMD. RX 6000 and newer: get the 'KYZE AMD' release. RX 580 / RX 570: get the 'KYZE RX 580' release."
    } elseif ($text -match 'enhanced barriers|host device: unsupported GPU' -or $p.ExitCode -eq 78) {
        $why = "SUA PLACA NVIDIA NAO E SUPORTADA: o jogo precisa de mesh shaders e SV_Barycentrics (shader model 6.6), que so existem da GTX 16xx / RTX para cima. GTX 900 e GTX 1000 (1050, 1060, 1070, 1070 Ti, 1080 Ti...) nao funcionam. Se a sua e GTX 16xx ou RTX, atualize o driver da NVIDIA.`nYOUR NVIDIA CARD IS NOT SUPPORTED: the game needs mesh shaders and SV_Barycentrics (shader model 6.6), GTX 16xx / RTX and up. GTX 900 / GTX 1000 do not work. On a GTX 16xx or RTX, update the NVIDIA driver."
    } elseif ($text -match '0x887A0005|device removed') {
        $why = "A PLACA DE VIDEO PAROU DE RESPONDER (0x887A0005): rode fix-nvidia-crash-ADMIN.cmd como administrador, atualize o driver da NVIDIA, deixe a geracao de quadros desligada (F10) e, se continuar, baixe stream_budget no options.ini (ex.: 1800).`nTHE VIDEO CARD STOPPED RESPONDING (0x887A0005): run fix-nvidia-crash-ADMIN.cmd as administrator, update the NVIDIA driver, keep frame generation off (F10), and if it goes on lower stream_budget in options.ini (as 1800)."
    }
    if ($why) {
        Write-Host ''
        Write-Host $why -ForegroundColor Yellow
        "KYZE launcher: $($why -replace "`n", ' / ')" | Add-Content -LiteralPath $log
        "KYZE launcher: $($why -replace "`n", ' / ')" | Add-Content -LiteralPath $kept
    }
}
exit $p.ExitCode
