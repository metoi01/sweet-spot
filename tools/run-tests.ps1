<#
.SYNOPSIS
  Sweet Spot EditMode testlerini Unity batchmode ile kosar ve sonucu derleme basina denetler.

.DESCRIPTION
  1. Unity'yi `-runTests -testPlatform EditMode` ile baslatir (`-quit` KULLANILMAZ) ve kendi surec numarasini bekler.
  2. TestResults\editmode.xml dosyasini okur. Gercek (dogrulanmis) yapi:
       <test-run total passed failed skipped ...>
         <test-suite type="Assembly" name="SweetSpot.Core.Tests.dll" total passed failed skipped>
     `total` [Explicit] testleri de icerir (skipped olarak); `passed` icermez.
     Not: test-run `duration` ozniteligi yerel kulturle yazilir (ondalik virgul); bu betik sure okumaz.
  3. Her Assets\SweetSpot\Tests\<X>\MIN_TESTS.txt tam olarak `SweetSpot.<X>.Tests` derlemesine karsilik gelir.
     GECME SARTI: kok failed == 0 VE her MIN_TESTS dosyasi icin XML'de derleme var, total > 0, failed == 0,
     passed >= MIN_TESTS. Bir derleme 0 test verirse ya da hic gorunmezse digerlerinin fazlasi onu ortemez.

  Cikis kodu: 0 = gecti, 1 = sart saglanmadi, 2 = Unity kosusu sonuc uretemedi / zaman asimi.

.PARAMETER SkipRun
  Unity'yi baslatma; var olan XML'i denetle (kapı mantigini sinamak icin).

.PARAMETER ResultsXml
  Sonuc XML yolu (varsayilan: <proje>\TestResults\editmode.xml).

.PARAMETER TestFilter
  Istege bagli Unity -testFilter degeri (ornek: "SweetSpot.Core.Tests.Rescue.AdaptiveRescuePolicyTests"). Filtre verilirse
  MIN_TESTS denetimi yapilmaz (kismi kosu), yalnizca failed == 0 aranir.
#>
[CmdletBinding()]
param(
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe',
    [string]$Project = '',
    [string]$ResultsXml = '',
    [string]$LogFile = '',
    [int]$TimeoutMinutes = 15,
    [string]$TestFilter = '',
    [switch]$SkipRun
)

Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'
$inv = [System.Globalization.CultureInfo]::InvariantCulture

if ($Project -eq '') { $Project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path }
if ($ResultsXml -eq '') { $ResultsXml = Join-Path $Project 'TestResults\editmode.xml' }
if ($LogFile -eq '') { $LogFile = Join-Path $Project 'Logs\editmode.log' }

function Fail([string]$message, [int]$code) {
    Write-Host "BASARISIZ: $message" -ForegroundColor Red
    exit $code
}

if (-not $SkipRun) {
    if (-not (Test-Path -LiteralPath $Unity)) { Fail "Unity bulunamadi: $Unity" 2 }
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ResultsXml) | Out-Null
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $LogFile) | Out-Null
    # Eski sonuc yeni kosunun yerine gecmesin.
    if (Test-Path -LiteralPath $ResultsXml) { Remove-Item -LiteralPath $ResultsXml -Force }

    $argv = @('-batchmode', '-nographics', '-projectPath', "`"$Project`"", '-runTests', '-testPlatform', 'EditMode',
              '-testResults', "`"$ResultsXml`"", '-logFile', "`"$LogFile`"")
    if ($TestFilter -ne '') { $argv += @('-testFilter', "`"$TestFilter`"") }

    Write-Host "Unity baslatiliyor (EditMode)..."
    $process = Start-Process -FilePath $Unity -ArgumentList $argv -PassThru
    $processId = $process.Id
    if (-not $process.WaitForExit($TimeoutMinutes * 60 * 1000)) {
        # Yalnizca kendi baslattigimiz sureci sonlandiririz.
        Stop-Process -Id $processId -Force -ErrorAction SilentlyContinue
        Fail "Unity $TimeoutMinutes dakikada bitmedi (surec $processId sonlandirildi)." 2
    }
    Write-Host "Unity cikis kodu: $($process.ExitCode)"
}

if (-not (Test-Path -LiteralPath $ResultsXml)) {
    $hint = ''
    if (Test-Path -LiteralPath $LogFile) {
        $errors = Select-String -LiteralPath $LogFile -Pattern 'error CS\d+' -SimpleMatch:$false | Select-Object -First 5
        if ($errors) { $hint = "`nDerleme hatalari:`n" + (($errors | ForEach-Object { $_.Line }) -join "`n") }
    }
    Fail "Sonuc XML'i yok: $ResultsXml (derleme hatasi, kilitli proje ya da test cercevesi etkin degil).$hint" 2
}

[xml]$doc = Get-Content -LiteralPath $ResultsXml -Raw -Encoding UTF8
$run = $doc.'test-run'
if ($null -eq $run) { Fail "XML'de test-run dugumu yok." 2 }

$rootFailed = [int]::Parse($run.failed, $inv)
$rootTotal = [int]::Parse($run.total, $inv)
$rootPassed = [int]::Parse($run.passed, $inv)
Write-Host ("Kok: total={0} passed={1} failed={2}" -f $rootTotal, $rootPassed, $rootFailed)

# Derleme basina sayilar: name "SweetSpot.<X>.Tests.dll" -> "SweetSpot.<X>.Tests"
$assemblies = @{}
foreach ($suite in $doc.SelectNodes("//test-suite[@type='Assembly']")) {
    $name = [string]$suite.name
    if ($name.EndsWith('.dll', [System.StringComparison]::Ordinal)) { $name = $name.Substring(0, $name.Length - 4) }
    $name = [System.IO.Path]::GetFileName($name)
    $entry = @{
        Total  = [int]::Parse($suite.total, $inv)
        Passed = [int]::Parse($suite.passed, $inv)
        Failed = [int]::Parse($suite.failed, $inv)
    }
    if ($assemblies.ContainsKey($name)) {
        $assemblies[$name].Total += $entry.Total
        $assemblies[$name].Passed += $entry.Passed
        $assemblies[$name].Failed += $entry.Failed
    } else {
        $assemblies[$name] = $entry
    }
}
foreach ($key in ($assemblies.Keys | Sort-Object)) {
    $a = $assemblies[$key]
    Write-Host ("  {0}: total={1} passed={2} failed={3}" -f $key, $a.Total, $a.Passed, $a.Failed)
}

$problems = New-Object System.Collections.Generic.List[string]
if ($rootFailed -ne 0) { $problems.Add("kok failed = $rootFailed (0 olmali)") }
if ($rootTotal -le 0) { $problems.Add("kok total = 0") }

if ($TestFilter -eq '') {
    $testsRoot = Join-Path $Project 'Assets\SweetSpot\Tests'
    $minFiles = @()
    if (Test-Path -LiteralPath $testsRoot) { $minFiles = @(Get-ChildItem -LiteralPath $testsRoot -Filter 'MIN_TESTS.txt' -Recurse -File) }
    if ($minFiles.Count -eq 0) { $problems.Add("hicbir MIN_TESTS.txt bulunamadi: $testsRoot") }
    foreach ($file in $minFiles) {
        $x = $file.Directory.Name
        $assembly = "SweetSpot.$x.Tests"
        $minValue = $null
        foreach ($line in (Get-Content -LiteralPath $file.FullName)) {
            $t = $line.Trim()
            if ($t -eq '' -or $t.StartsWith('#')) { continue }
            $parsed = 0
            if ([int]::TryParse($t, [System.Globalization.NumberStyles]::None, $inv, [ref]$parsed)) { $minValue = $parsed }
            break
        }
        if ($null -eq $minValue) { $problems.Add("$($file.FullName): ilk anlamli satir pozitif tamsayi degil"); continue }
        if (-not $assemblies.ContainsKey($assembly)) { $problems.Add("$assembly XML'de yok (asmdef yanlis kurulmus ya da hic test yok)"); continue }
        $a = $assemblies[$assembly]
        if ($a.Total -le 0) { $problems.Add("$assembly total = 0") }
        if ($a.Failed -ne 0) { $problems.Add("$assembly failed = $($a.Failed)") }
        if ($a.Passed -lt $minValue) { $problems.Add("$assembly passed = $($a.Passed) < MIN_TESTS = $minValue") }
    }
}

if ($problems.Count -gt 0) {
    foreach ($p in $problems) { Write-Host "  - $p" -ForegroundColor Red }
    Fail "test kapisi gecilemedi ($($problems.Count) sorun)." 1
}

Write-Host "GECTI: kok failed = 0; her MIN_TESTS derlemesi total > 0 ve passed >= MIN_TESTS." -ForegroundColor Green
exit 0
