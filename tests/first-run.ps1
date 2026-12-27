# Exercise an actual distribution binary on a disposable, fresh GitHub-hosted Windows VM.
param([Parameter(Mandatory)][string]$Application)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:CLIPNEST_RUNNER -ne 'github-hosted') {
    throw 'Run this test only on a clean GitHub-hosted Windows runner.'
}
$toolRoot = Join-Path $env:LOCALAPPDATA 'ClipNest\tools'
if (Test-Path -LiteralPath $toolRoot) { throw 'This runner already has ClipNest components.' }
$folder = Join-Path $env:RUNNER_TEMP ('ClipNest clean run ' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder | Out-Null
$exe = Join-Path $folder 'ClipNest.exe'
Copy-Item -LiteralPath $Application -Destination $exe
Write-Host "Starting standalone app $((Get-FileHash -LiteralPath $exe).Hash)"
$tools = @('yt-dlp.exe','ffmpeg.exe','ffprobe.exe','deno.exe')
$clock = [Diagnostics.Stopwatch]::StartNew()
$proc = Start-Process -FilePath $exe -WorkingDirectory $folder -WindowStyle Hidden -PassThru
try {
    do {
        Start-Sleep -Seconds 2
        if ($proc.HasExited) { throw "The standalone app exited early ($($proc.ExitCode))." }
        $files = @(Get-ChildItem -LiteralPath $toolRoot -File -Recurse -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -in $tools })
        if ($clock.Elapsed.TotalMinutes -gt 5) { throw "Timed out with $($files.Count) of 4 components." }
    } until ($files.Count -eq $tools.Count)
    $testDir = Join-Path $PSScriptRoot '..\build\test-tools'
    New-Item -ItemType Directory -Force -Path $testDir | Out-Null
    foreach ($file in $files) {
        $saved = Join-Path $testDir $file.Name
        if (Test-Path -LiteralPath $saved) {
            if ((Get-FileHash -LiteralPath $saved).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash) {
                throw "Unexpected file from standalone setup ($($file.Name))"
            }
        } else {
            Copy-Item -LiteralPath $file.FullName -Destination $testDir
        }
        Write-Host "Installed $($file.Name)  $($file.Length) bytes"
    }
    if (@(Get-ChildItem -LiteralPath $folder -Force).Count -ne 1) { throw 'Unexpected files next to ClipNest.exe.' }
    Write-Host "Standalone setup finished in $([int]$clock.Elapsed.TotalSeconds)s with only ClipNest.exe in the launch folder."
} finally {
    if (!$proc.HasExited) {
        if (!$proc.CloseMainWindow() -or !$proc.WaitForExit(5000)) { $proc.Kill() }
    }
    $proc.Dispose()
}
