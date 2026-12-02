<#
.SYNOPSIS
  Sweet Spot bot simulasyonunu Unity batchmode ile kosar (SweetSpot.SimEditor.SimCli.Run) ve ciktiyi denetler.

.DESCRIPTION
  1. Unity'yi `-batchmode -nographics -executeMethod SweetSpot.SimEditor.SimCli.Run -quit -simConfig <yol>` ile baslatir
     ve kendi surec numarasini bekler (pgrep/ada gore arama yok).
  2. Cikti klasorunde (records.csv, summary.md) dosyalarinin bu kosuda uretildigini, bos olmadigini ve
     CSV baslik satirinin sozlesmedeki sutunlarla birebir ayni oldugunu denetler.
  3. Gunluk dosyasinda `SIM-BITTI` satirini arar; yoksa basarisiz sayar.

  -ReportFrom <records.csv>: oyun kosturmadan mevcut ham kayittan summary.md yeniden uretir. Cikti once gecici klasore yazilir, Unity basarili olunca hedefe
  tasinir (mevcut summary.md, ornegin elle eklenen Kosu bilgisi bolumu, basarisizlikta korunur; basarida ustune yazilir). -Out yoksa hedef records.csv klasorudur.
  -Levels verilmezse UYARI yazilir: ozet tier bilgisi icermez ve resmi ozetten farkli cikar.

  Cikis kodu: 0 = basarili, 1 = cikti sartlari saglanmadi, 2 = Unity kosusu basarisiz / zaman asimi / yapilandirma yok.

  Unity kosulari paylasimli oldugu icin cagiran, komutu su sarmalayici icinde calistirmalidir (tek PowerShell cagrisi):
    $m = New-Object System.Threading.Mutex($false,'Global\SweetSpotUnity'); [void]$m.WaitOne();
    try { <bu betik> } finally { $m.ReleaseMutex() }

.PARAMETER Config
  Deney yapilandirma dosyasi (zorunlu). Bicim: ExperimentConfig (levels, out, bots, previews, seeds, firstSeed).

.PARAMETER Levels
  Seviye klasoru; verilirse yapilandirmadaki `levels` degerini gecersiz kilar (-simLevels).

.PARAMETER Out
  Cikti klasoru; verilirse yapilandirmadaki `out` degerini gecersiz kilar (-simOut). Verilmezse yapilandirmadaki
  `out` satiri, o da yoksa TestResults\sim kullanilir.
#>
[CmdletBinding()]
param(
    [string]$Config = '',
    [string]$ReportFrom = '',
    [string]$Levels = '',
    [string]$Out = '',
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe',
    [string]$Project = '',
    [string]$LogFile = '',
    [int]$TimeoutMinutes = 180
)

Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'

if ($Project -eq '') { $Project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path }
if ($LogFile -eq '') { $LogFile = Join-Path $Project 'Logs\sim.log' }

function Fail([string]$message, [int]$code) {
    Write-Host "BASARISIZ: $message" -ForegroundColor Red
    exit $code
}

function Resolve-Under([string]$base, [string]$path) {
    if ([System.IO.Path]::IsPathRooted($path)) { return $path }
    return [System.IO.Path]::GetFullPath((Join-Path $base $path))
}

if (-not (Test-Path -LiteralPath $Unity)) { Fail "Unity bulunamadi: $Unity" 2 }
# Yalniz rapor: oyun kosturmadan mevcut records.csv'den summary.md uretir (records.csv'ye dokunulmaz).
# Mevcut summary.md (ornegin docs/results icin elle eklenen 'Kosu bilgisi' bolumu) Unity BASARIYLA bitmeden silinmez ya da degistirilmez:
# cikti once gecici klasore yazilir, basarili olunca hedefe tasinir. -Out verilmezse hedef records.csv'nin klasorudur.
if ($ReportFrom -ne '') {
    $recordsPath = Resolve-Under $Project $ReportFrom
    if (-not (Test-Path -LiteralPath $recordsPath)) { Fail "records.csv yok: $recordsPath" 2 }
    $reportOut = $Out
    if ($reportOut -eq '') { $reportOut = Split-Path -Parent $recordsPath } else { $reportOut = Resolve-Under $Project $Out }
    $summaryPath = Join-Path $reportOut 'summary.md'
    $tempOut = Join-Path ([System.IO.Path]::GetTempPath()) ('sweetspot-sim-report-' + [Guid]::NewGuid().ToString('N'))
    $tempSummary = Join-Path $tempOut 'summary.md'
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $LogFile) | Out-Null
    New-Item -ItemType Directory -Force -Path $tempOut | Out-Null
    if (Test-Path -LiteralPath $LogFile) { Remove-Item -LiteralPath $LogFile -Force }
    $warning = ''
    if ($Levels -eq '') {
        $warning = "-Levels verilmedi: ozet seviye niyetlerini (tier) icermez, S3 'Niyet (tier) bilgisi verilmedi' der; seviye klasoruyle uretilen resmi ozetten FARKLI cikar."
        Write-Host "UYARI: $warning" -ForegroundColor Yellow
    }
    $argvR = @('-batchmode', '-nographics', '-projectPath', "`"$Project`"",
               '-executeMethod', 'SweetSpot.SimEditor.SimCli.Run', '-quit',
               '-logFile', "`"$LogFile`"", '-simReport', "`"$recordsPath`"", '-simOut', "`"$tempOut`"")
    if ($Levels -ne '') { $argvR += @('-simLevels', "`"$(Resolve-Under $Project $Levels)`"") }
    Write-Host "Unity baslatiliyor (yalniz rapor)..."
    $startedR = Get-Date
    $processR = Start-Process -FilePath $Unity -ArgumentList $argvR -PassThru
    $processIdR = $processR.Id
    if (-not $processR.WaitForExit($TimeoutMinutes * 60 * 1000)) {
        Stop-Process -Id $processIdR -Force -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath $tempOut -Recurse -Force -ErrorAction SilentlyContinue
        Fail "Unity $TimeoutMinutes dakikada bitmedi (surec $processIdR sonlandirildi); mevcut summary.md degismedi." 2
    }
    if ($processR.ExitCode -ne 0) {
        Remove-Item -LiteralPath $tempOut -Recurse -Force -ErrorAction SilentlyContinue
        Fail "Unity cikis kodu $($processR.ExitCode); mevcut summary.md degismedi." 2
    }
    $okR = (Test-Path -LiteralPath $tempSummary) -and ((Get-Item -LiteralPath $tempSummary).Length -gt 0) -and ((Get-Item -LiteralPath $tempSummary).LastWriteTime -ge $startedR)
    $doneR = $null
    if (Test-Path -LiteralPath $LogFile) { $doneR = Select-String -LiteralPath $LogFile -Pattern 'SIM-RAPOR-BITTI' | Select-Object -Last 1 }
    if (-not $okR -or $null -eq $doneR) {
        Remove-Item -LiteralPath $tempOut -Recurse -Force -ErrorAction SilentlyContinue
        Fail "summary.md uretilmedi ya da gunlukte SIM-RAPOR-BITTI yok; mevcut summary.md degismedi." 1
    }
    New-Item -ItemType Directory -Force -Path $reportOut | Out-Null
    Move-Item -LiteralPath $tempSummary -Destination $summaryPath -Force
    Remove-Item -LiteralPath $tempOut -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host $doneR.Line
    if ($warning -ne '') {
        Write-Host "GECTI (UYARI VAR): summary.md yeniden uretildi, records.csv degismedi. $warning" -ForegroundColor Yellow
    } else {
        Write-Host "GECTI: summary.md yeniden uretildi (records.csv degismedi)." -ForegroundColor Green
    }
    exit 0
}

if ($Config -eq '') { Fail "-Config ya da -ReportFrom verilmeli." 2 }
$configPath = Resolve-Under $Project $Config
if (-not (Test-Path -LiteralPath $configPath)) { Fail "Yapilandirma dosyasi yok: $configPath" 2 }

# Cikti klasoru: -Out > yapilandirmadaki `out:` > TestResults\sim
$outDir = $Out
if ($outDir -eq '') {
    foreach ($line in (Get-Content -LiteralPath $configPath -Encoding UTF8)) {
        $t = $line.Split('#')[0].Trim()
        if ($t -match '^(?i)out\s*:\s*(.+)$') { $outDir = $Matches[1].Trim(); break }
    }
}
if ($outDir -eq '') { $outDir = 'TestResults\sim' }
$outDir = Resolve-Under $Project $outDir
$records = Join-Path $outDir 'records.csv'
$summary = Join-Path $outDir 'summary.md'

New-Item -ItemType Directory -Force -Path (Split-Path -Parent $LogFile) | Out-Null
foreach ($stale in @($records, $summary)) { if (Test-Path -LiteralPath $stale) { Remove-Item -LiteralPath $stale -Force } }
if (Test-Path -LiteralPath $LogFile) { Remove-Item -LiteralPath $LogFile -Force }

$argv = @('-batchmode', '-nographics', '-projectPath', "`"$Project`"",
          '-executeMethod', 'SweetSpot.SimEditor.SimCli.Run', '-quit',
          '-logFile', "`"$LogFile`"", '-simConfig', "`"$configPath`"")
if ($Levels -ne '') { $argv += @('-simLevels', "`"$(Resolve-Under $Project $Levels)`"") }
$argv += @('-simOut', "`"$outDir`"")

Write-Host "Unity baslatiliyor (sim)..."
$started = Get-Date
$process = Start-Process -FilePath $Unity -ArgumentList $argv -PassThru
$processId = $process.Id
if (-not $process.WaitForExit($TimeoutMinutes * 60 * 1000)) {
    # Yalnizca kendi baslattigimiz sureci sonlandiririz.
    Stop-Process -Id $processId -Force -ErrorAction SilentlyContinue
    Fail "Unity $TimeoutMinutes dakikada bitmedi (surec $processId sonlandirildi)." 2
}
$exitCode = $process.ExitCode
$elapsed = (Get-Date) - $started
Write-Host ("Unity cikis kodu: {0}, sure: {1:N0} sn" -f $exitCode, $elapsed.TotalSeconds)

if ($exitCode -ne 0) {
    $hint = ''
    if (Test-Path -LiteralPath $LogFile) {
        $errs = Select-String -LiteralPath $LogFile -Pattern 'SIM-HATA|error CS\d+' | Select-Object -First 5
        if ($errs) { $hint = "`n" + (($errs | ForEach-Object { $_.Line }) -join "`n") }
    }
    Fail "Unity cikis kodu $exitCode.$hint" 2
}

$problems = New-Object System.Collections.Generic.List[string]
foreach ($file in @($records, $summary)) {
    if (-not (Test-Path -LiteralPath $file)) { $problems.Add("cikti yok: $file"); continue }
    $info = Get-Item -LiteralPath $file
    if ($info.Length -le 0) { $problems.Add("cikti bos: $file") }
    if ($info.LastWriteTime -lt $started) { $problems.Add("cikti bu kosuda uretilmemis: $file") }
}

$expectedHeader = 'level,bot,preview,seed,won,movesUsed,movesLeft,remainingUnits,totalUnits,minExtraMovesToWin,remainingByExtra,maxCascadeDepth,boostersActivated,maxCascadeDepthByExtra,boostersActivatedByExtra'
if (Test-Path -LiteralPath $records) {
    $first = Get-Content -LiteralPath $records -TotalCount 1 -Encoding UTF8
    if ($first -ne $expectedHeader) { $problems.Add("CSV basligi sozlesmeyle ayni degil: $first") }
    $rows = (Get-Content -LiteralPath $records -Encoding UTF8 | Measure-Object -Line).Lines - 1
    Write-Host "CSV: $rows kayit ($records)"
}
$done = $null
if (Test-Path -LiteralPath $LogFile) { $done = Select-String -LiteralPath $LogFile -Pattern 'SIM-BITTI' | Select-Object -Last 1 }
if ($null -eq $done) { $problems.Add("gunlukte SIM-BITTI satiri yok: $LogFile") } else { Write-Host $done.Line }

if ($problems.Count -gt 0) {
    foreach ($p in $problems) { Write-Host "  - $p" -ForegroundColor Red }
    Fail "cikti sartlari saglanmadi ($($problems.Count) sorun)." 1
}

Write-Host "GECTI: records.csv ve summary.md uretildi." -ForegroundColor Green
exit 0
