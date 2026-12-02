<#
.SYNOPSIS
  Sweet Spot README videolarini uretir: Unity'yi grafikli kosturup CaptureTests ile kare kare PNG yazar, ffmpeg ile MP4 + GIF kodlar.

.DESCRIPTION
  1. Global\SweetSpotUnity mutex'ini alir (Unity kosulari paylasimlidir; ayni surecte tekrar alinabilir).
  2. Unity'yi `-batchmode` ile (-nographics YOK: panel RenderTexture'a cizilir) `-runTests -testPlatform EditMode
     -testFilter SweetSpot.View.Tests.CaptureTests` ile baslatir (`-quit` YOK), kendi surec numarasini bekler.
     CaptureTests [Explicit] oldugu icin tools\run-tests.ps1 kapisina girmez; yalnizca bu betik adiyla kosar.
     Kareler yalnizca gecici klasore (-FramesDir; varsayilan %TEMP%\sweetspot-capture) yazilir, repoya girmez.
  3. Test sonucunu (TestResults\capture.xml) denetler: CaptureClips Passed olmali.
  4. ffmpeg ile her klip icin docs\media altina uretir:
       MP4: H.264, yuv420p, +faststart, crf 23, 30 fps, genislik 390 (<= 3 MB; asarsa crf yukseltilir)
       GIF: 15 fps, genislik 320, paletgen stats_mode=diff + paletuse dither=bayer, sonsuz dongu (<= 4 MB; asarsa
            genislik/renk/fps dusurulur)
  5. ffprobe ozetini ve kare ozetini (ilk/son kare ile tum dizi SHA256) yazar: iki kosunun ayni tohumla ayni kareleri uretip
     uretmedigini karsilastirmak icindir.
  6. Calistirmadan once temiz olan izlenen dosyalar kosu sirasinda degistiyse (ScreenshotTests'in EditorSettings.asset yan etkisi gibi)
     `git checkout -- <dosya>` ile geri alir ve soyler. Izlenmeyen yeni dosyalara dokunmaz, listeler.

  Cikis kodu: 0 = basarili, 1 = cikti sartlari saglanmadi (boyut siniri, kare yok...), 2 = Unity kosusu basarisiz / zaman asimi.

  Tekrar uretim (tek komut, proje kokunden):
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\make-videos.ps1

.PARAMETER Clips
  Uretilecek klipler (varsayilan: gameplay, rescue, tutorial, gameplay-dark).

.PARAMETER SkipCapture
  Unity'yi baslatma; -FramesDir icindeki var olan karelerden yalnizca kodla.

.PARAMETER KeepFrames
  Kodlamadan sonra gecici kare klasorunu silme.
#>
[CmdletBinding()]
param(
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe',
    [string]$Project = '',
    [string]$OutDir = '',
    [string]$FramesDir = '',
    [string]$Ffmpeg = '',
    [string]$LogFile = '',
    [string[]]$Clips = @('gameplay', 'rescue', 'tutorial', 'gameplay-dark'),
    [int]$TimeoutMinutes = 40,
    [int]$GifWidth = 320,
    [switch]$SkipCapture,
    [switch]$KeepFrames
)

Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'
$inv = [System.Globalization.CultureInfo]::InvariantCulture

if ($Project -eq '') { $Project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path }
if ($OutDir -eq '') { $OutDir = Join-Path $Project 'docs\media' }
if ($FramesDir -eq '') { $FramesDir = Join-Path ([System.IO.Path]::GetTempPath()) 'sweetspot-capture' }
if ($LogFile -eq '') { $LogFile = Join-Path $Project 'Logs\make-videos.log' }
$ResultsXml = Join-Path $Project 'TestResults\capture.xml'

# Klip adi -> cikti taban adi (docs\media\<ad>.mp4 / .gif).
$names = @{
    'gameplay'      = 'oyun-oynanis'
    'gameplay-dark' = 'oyun-oynanis-koyu'
    'rescue'        = 'kurtarma-sayfasi'
    'tutorial'      = 'ogretici'
}
$Clips = @($Clips | ForEach-Object { $_ -split ',' } | Where-Object { $_ -ne '' })
foreach ($clip in $Clips) {
    if (-not $names.ContainsKey($clip)) { throw "Bilinmeyen klip: $clip (gecerli: $($names.Keys -join ', '))" }
}

function Fail([string]$message, [int]$code) {
    $script:FailCode = $code
    throw $message
}

function Find-Ffmpeg {
    if ($Ffmpeg -ne '') { return $Ffmpeg }
    $cmd = Get-Command ffmpeg -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $winget = Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages'
    if (Test-Path -LiteralPath $winget) {
        $hit = Get-ChildItem -LiteralPath $winget -Recurse -Filter 'ffmpeg.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($hit) { return $hit.FullName }
    }
    return ''
}

# Yerel yardimci: yerli komutu calistirir; stderr hata sayilmaz (ffmpeg ilerlemeyi stderr'e yazar), cikis koduna bakilir.
function Invoke-Native([string]$exe, [string[]]$argv) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = & $exe @argv 2>&1
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previous
    }
    if ($code -ne 0) { throw "$exe cikis kodu $code`n$(($output | Select-Object -Last 15) -join "`n")" }
}

function Get-Probe([string]$ffprobe, [string]$file) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $text = & $ffprobe -v error -count_frames -select_streams v:0 `
            -show_entries stream=codec_name,pix_fmt,width,height,avg_frame_rate,nb_read_frames:format=duration `
            -of default=noprint_wrappers=1 $file 2>&1
    } finally {
        $ErrorActionPreference = $previous
    }
    return (($text | ForEach-Object { "$_" }) -join ' ')
}

function Encode-Mp4([string]$ff, [string]$frames, [string]$out, [int]$crf) {
    $argv = @('-y', '-hide_banner', '-loglevel', 'error', '-framerate', '30', '-i', (Join-Path $frames 'f%05d.png'),
              '-vf', 'scale=390:-2:flags=lanczos,format=yuv420p', '-c:v', 'libx264', '-preset', 'slow', '-crf', "$crf",
              '-pix_fmt', 'yuv420p', '-r', '30', '-movflags', '+faststart', '-an', '-map_metadata', '-1',
              '-fflags', '+bitexact', '-flags:v', '+bitexact', $out)
    Invoke-Native $ff $argv
}

function Encode-Gif([string]$ff, [string]$frames, [string]$out, [int]$width, [int]$colors, [int]$fps) {
    $graph = "fps=$fps,scale=${width}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=${colors}:stats_mode=diff[p];" +
             "[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle"
    $argv = @('-y', '-hide_banner', '-loglevel', 'error', '-framerate', '30', '-i', (Join-Path $frames 'f%05d.png'),
              '-vf', $graph, '-loop', '0', $out)
    Invoke-Native $ff $argv
}

$mutex = New-Object System.Threading.Mutex($false, 'Global\SweetSpotUnity')
$script:FailCode = 0
$gitBefore = @()
$haveMutex = $false
try {
    $ff = Find-Ffmpeg
    if ($ff -eq '' -or -not (Test-Path -LiteralPath $ff)) { Fail 'ffmpeg bulunamadi (PATH ya da -Ffmpeg).' 2 }
    $ffprobe = Join-Path (Split-Path -Parent $ff) 'ffprobe.exe'
    if (-not (Test-Path -LiteralPath $ffprobe)) { Fail "ffprobe bulunamadi: $ffprobe" 2 }

    Write-Host 'Global\SweetSpotUnity mutex bekleniyor...'
    try { [void]$mutex.WaitOne(); $haveMutex = $true } catch [System.Threading.AbandonedMutexException] { $haveMutex = $true }

    $gitBefore = @(& git -C $Project status --porcelain 2>$null)

    if (-not $SkipCapture) {
        if (-not (Test-Path -LiteralPath $Unity)) { Fail "Unity bulunamadi: $Unity" 2 }
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $LogFile) | Out-Null
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ResultsXml) | Out-Null
        if (Test-Path -LiteralPath $ResultsXml) { Remove-Item -LiteralPath $ResultsXml -Force }
        if (Test-Path -LiteralPath $FramesDir) { Remove-Item -LiteralPath $FramesDir -Recurse -Force }
        New-Item -ItemType Directory -Force -Path $FramesDir | Out-Null

        # Test ortami: kare klasoru ve klip listesi ortam degiskeniyle gecer (Start-Process ortami devralir).
        $env:SWEETSPOT_CAPTURE_DIR = $FramesDir
        $env:SWEETSPOT_CAPTURE_CLIPS = ($Clips -join ',')
        # -nographics YOK: panel GPU'ya cizilir. -quit YOK: -runTests kendisi bitirir.
        $argv = @('-batchmode', '-projectPath', "`"$Project`"", '-runTests', '-testPlatform', 'EditMode',
                  '-testFilter', '"SweetSpot.View.Tests.CaptureTests"', '-testResults', "`"$ResultsXml`"", '-logFile', "`"$LogFile`"")
        Write-Host "Unity baslatiliyor (grafikli, EditMode, CaptureTests; kareler: $FramesDir)..."
        $process = Start-Process -FilePath $Unity -ArgumentList $argv -PassThru
        $processId = $process.Id
        if (-not $process.WaitForExit($TimeoutMinutes * 60 * 1000)) {
            Stop-Process -Id $processId -Force -ErrorAction SilentlyContinue
            Fail "Unity $TimeoutMinutes dakikada bitmedi (surec $processId sonlandirildi)." 2
        }
        Write-Host "Unity cikis kodu: $($process.ExitCode)"

        if (-not (Test-Path -LiteralPath $ResultsXml)) { Fail "Sonuc XML'i yok: $ResultsXml (derleme hatasi ya da kilitli proje; gunluk: $LogFile)." 2 }
        [xml]$doc = Get-Content -LiteralPath $ResultsXml -Raw -Encoding UTF8
        $case = $doc.SelectSingleNode("//test-case[contains(@fullname,'CaptureTests.CaptureClips')]")
        if ($null -eq $case) { Fail "XML'de CaptureTests.CaptureClips yok (gunluk: $LogFile)." 2 }
        if ([string]$case.result -ne 'Passed') { Fail "CaptureClips sonucu: $($case.result) (gunluk: $LogFile)." 2 }
        Write-Host 'CaptureClips: Passed' -ForegroundColor Green
    }

    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    $summaryLines = New-Object System.Collections.Generic.List[string]
    foreach ($clip in $Clips) {
        $frames = Join-Path $FramesDir $clip
        $pngs = @(Get-ChildItem -LiteralPath $frames -Filter 'f*.png' -File -ErrorAction SilentlyContinue | Sort-Object Name)
        if ($pngs.Count -lt 30) { Fail "${clip}: yeterli kare yok ($($pngs.Count))." 1 }
        $base = Join-Path $OutDir $names[$clip]

        # MP4: <= 3 MB olana dek crf yukselir.
        $crf = 23
        while ($true) {
            Encode-Mp4 $ff $frames "$base.mp4" $crf
            $size = (Get-Item -LiteralPath "$base.mp4").Length
            if ($size -le 3MB) { break }
            if ($crf -ge 35) { Fail "$clip.mp4 3 MB'in altina inmedi ($size bayt, crf $crf)." 1 }
            $crf += 2
        }

        # GIF: <= 4 MB olana dek sirayla renk, genislik ve fps dusurulur.
        $width = $GifWidth
        $colors = 256
        $fps = 15
        $steps = @(@($GifWidth, 256, 15), @($GifWidth, 128, 15), @(270, 128, 15), @(270, 64, 12), @(240, 64, 10))
        $gifOk = $false
        foreach ($step in $steps) {
            $width = $step[0]; $colors = $step[1]; $fps = $step[2]
            Encode-Gif $ff $frames "$base.gif" $width $colors $fps
            $gifSize = (Get-Item -LiteralPath "$base.gif").Length
            if ($gifSize -le 4MB) { $gifOk = $true; break }
        }
        if (-not $gifOk) { Fail "$clip.gif 4 MB'in altina inmedi ($gifSize bayt)." 1 }

        # Kare ozeti: ilk/son kare ve tum dizinin SHA256'si (iki kosuyu karsilastirmak icin).
        $hashes = @($pngs | ForEach-Object { (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash })
        $sha = [System.Security.Cryptography.SHA256]::Create()
        $all = [System.BitConverter]::ToString($sha.ComputeHash([System.Text.Encoding]::ASCII.GetBytes(($hashes -join ',')))).Replace('-', '')
        $summaryLines.Add(("KARE-OZETI {0}: kare={1} ilk={2} son={3} tum={4}" -f $clip, $pngs.Count, $hashes[0].Substring(0, 16), $hashes[$hashes.Count - 1].Substring(0, 16), $all.Substring(0, 16)))

        $mp4Size = (Get-Item -LiteralPath "$base.mp4").Length
        Write-Host ("{0}: mp4 {1:N0} bayt (crf {2}), gif {3:N0} bayt (genislik {4}, renk {5}, {6} fps)" -f $names[$clip], $mp4Size, $crf, $gifSize, $width, $colors, $fps)
        Write-Host ("  ffprobe mp4: " + (Get-Probe $ffprobe "$base.mp4"))
        Write-Host ("  ffprobe gif: " + (Get-Probe $ffprobe "$base.gif"))
        $notesFile = Join-Path $frames 'notes.txt'
        if (Test-Path -LiteralPath $notesFile) { Get-Content -LiteralPath $notesFile | ForEach-Object { Write-Host "  not: $_" } }
    }
    $summaryLines | ForEach-Object { Write-Host $_ }
    Write-Host 'GECTI: klipler uretildi.' -ForegroundColor Green
} catch {
    if ($script:FailCode -eq 0) { $script:FailCode = 1 }
    Write-Host "BASARISIZ: $($_.Exception.Message)" -ForegroundColor Red
} finally {
    # Kosu sirasinda temiz iken degisen izlenen dosyalari (EditorSettings.asset gibi) eski haline getir; yeni izlenmeyen dosyalari listele.
    if (-not $SkipCapture -and (Test-Path -LiteralPath (Join-Path $Project '.git'))) {
        $gitAfter = @(& git -C $Project status --porcelain 2>$null)
        $beforePaths = @($gitBefore | ForEach-Object { $_.Substring(3) })
        foreach ($line in $gitAfter) {
            $path = $line.Substring(3)
            if ($beforePaths -contains $path) { continue }
            if ($line.StartsWith('??')) { Write-Host "UYARI: yeni izlenmeyen dosya: $path"; continue }
            if ($path -like 'docs/media/*' -or $path -like 'docs\media\*') { continue }
            & git -C $Project checkout -- $path 2>$null
            Write-Host "Geri alindi (kosu degistirmisti): $path"
        }
    }
    if (-not $KeepFrames -and $script:FailCode -eq 0 -and (Test-Path -LiteralPath $FramesDir)) {
        Remove-Item -LiteralPath $FramesDir -Recurse -Force -ErrorAction SilentlyContinue
    }
    if ($haveMutex) { $mutex.ReleaseMutex() }
}
exit $script:FailCode
