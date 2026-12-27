# Fetch pinned Windows x64 binaries. Run from the source tree, before Build.ps1.
$ErrorActionPreference = 'Stop'
if ((Test-Path -LiteralPath "$PSScriptRoot\ClipNest.exe") -and !(Test-Path -LiteralPath "$PSScriptRoot\src")) {
    $dest = $PSScriptRoot
    $cache = Join-Path $env:LOCALAPPDATA 'ClipNest\tool-cache'
} else {
    $cache = Join-Path $PSScriptRoot 'build\cache'
    $dest = Join-Path $PSScriptRoot 'dist\ClipNest-1.2.0'
}
$bin = Join-Path $dest 'tools'
$licenses = Join-Path $dest 'licenses'
New-Item -ItemType Directory -Force -Path $cache,$bin,$licenses | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Get-ReleaseFile([string]$url, [string]$name, [string]$digest) {
    $path = Join-Path $cache $name
    if (!(Test-Path -LiteralPath $path) -or ($digest -and (Get-FileHash -LiteralPath $path).Hash -ne $digest)) {
        Write-Host "Fetching $name"
        & curl.exe --fail --location --proto '=https' --proto-redir '=https' --connect-timeout 20 --max-time 600 --silent --show-error --retry 3 --output "$path.partial" $url
        if ($LASTEXITCODE -ne 0) { throw "Could not download $url" }
        if ($digest -and (Get-FileHash -LiteralPath "$path.partial").Hash -ne $digest) { throw "SHA256 mismatch for $name" }
        Move-Item -LiteralPath "$path.partial" -Destination $path -Force
    }
    return $path
}

function Copy-ZipMember([string]$archive,[string]$name,[string]$target) {
    $zip = [System.IO.Compression.ZipFile]::OpenRead($archive)
    try {
        $entry = $zip.GetEntry($name)
        if (!$entry) { throw "$name missing in $archive" }
        [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
    } finally { $zip.Dispose() }
}

$dlp = Get-ReleaseFile 'https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.exe' 'yt-dlp-2026.12.12.exe' '4ecf269cf8d492df9a1e5c8b52658a2b531bb18cb7739045229707fa3d8c76b6'
Copy-Item -LiteralPath $dlp -Destination "$bin\yt-dlp.exe" -Force
$deno = Get-ReleaseFile 'https://github.com/denoland/deno/releases/download/v2.9.10/deno-x86_64-pc-windows-msvc.zip' 'deno-2.9.10.zip' 'a450f28de01bcad49005eb4a1963883e871c19a0a1f642292882e5d079f3482d'
Copy-ZipMember $deno 'deno.exe' "$bin\deno.exe"
$ff = Get-ReleaseFile 'https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip' 'ffmpeg-9.1.zip' 'b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd'
foreach ($tool in 'ffmpeg','ffprobe') {
    Copy-ZipMember $ff "ffmpeg-9.1-essentials_build/bin/$tool.exe" "$bin\$tool.exe"
}
Copy-ZipMember $ff 'ffmpeg-9.1-essentials_build/LICENSE' "$licenses\FFmpeg.txt"
foreach ($file in 'LICENSE','THIRD_PARTY_LICENSES.txt') {
    $src = Get-ReleaseFile "https://raw.githubusercontent.com/yt-dlp/yt-dlp/2026.12.12/$file" "yt-dlp-2026.12.12-$file" ''
    Copy-Item -LiteralPath $src -Destination "$licenses\yt-dlp-$file" -Force
}
$src = Get-ReleaseFile 'https://raw.githubusercontent.com/denoland/deno/v2.9.10/LICENSE.md' 'deno-2.9.10-LICENSE.md' ''
Copy-Item -LiteralPath $src -Destination "$licenses\Deno.md" -Force
Get-ChildItem -LiteralPath $bin -File | Get-FileHash | Format-List
