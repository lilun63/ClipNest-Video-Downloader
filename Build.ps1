param([switch]$Check, [switch]$Media, [switch]$Pack, [switch]$Online)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs = @('System.dll','System.Core.dll','System.Web.dll','System.Web.Extensions.dll','System.Xaml.dll','System.Xml.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll','WPF\WindowsBase.dll')
$base = @('/nologo','/platform:x64','/optimize+','/codepage:65001','/warn:4')
foreach($r in $refs) { $base += "/r:$fx\$r" }
New-Item -ItemType Directory -Force -Path 'build','dist\ClipNest-1.2.0' | Out-Null
function Invoke-Compile([string[]]$files) {
    & "$fx\csc.exe" @base @files
    if($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
}
$src = @(Get-ChildItem -Path '.\src\*.cs' | ForEach-Object { $_.FullName })
$defines = '/define:TEST,UI'
$src += '/resource:src\Window.xaml,Window.xaml'
$src += '/resource:src\Strings.tsv,Strings.tsv'
$src += '/resource:src\Mark.xaml,Mark.xaml'
Invoke-Compile @('/out:build\Icon.exe','/resource:src\Mark.xaml,Mark.xaml','build-icon.cs')
& .\build\Icon.exe
if($LASTEXITCODE -ne 0){throw 'Icon failed'}
Invoke-Compile (@('/target:winexe','/main:ClipNest.Program','/win32icon:build\ClipNest.ico','/win32manifest:src\app.manifest','/out:dist\ClipNest-1.2.0\ClipNest.exe') + $src)
if ($Check -or $Media -or $Pack -or $Online) {
    $tests = @(Get-ChildItem -Path '.\tests\*.cs' | ForEach-Object { $_.FullName })
    Invoke-Compile (@('/target:exe','/main:ClipNest.Checks',$defines,'/out:build\Checks.exe') + $src + $tests)
    if ($Online) { & .\build\Checks.exe .\build\checks online }
    else { & .\build\Checks.exe .\build\checks }
    if($LASTEXITCODE -ne 0) { throw 'Checks failed' }
}
if ($Media) {
    & python .\tests\media.py
    if($LASTEXITCODE -ne 0){ throw 'Media tests failed' }
}
if ($Pack) {
    Copy-Item -Path README.md,README.zh-TW.md,CHANGELOG.md,THIRD-PARTY.md -Destination .\dist\ClipNest-1.2.0 -Force
    New-Item -ItemType Directory -Force -Path .\dist\ClipNest-1.2.0\docs | Out-Null
    Copy-Item -Path .\docs\*.png -Destination .\dist\ClipNest-1.2.0\docs -Force
    Compress-Archive -Path .\dist\ClipNest-1.2.0 -DestinationPath .\dist\ClipNest-1.2.0-win-x64.zip -Force
    Compress-Archive -Path .\dist\ClipNest-1.2.0\ClipNest.exe,Get-Tools.ps1,README.md,README.zh-TW.md,CHANGELOG.md,THIRD-PARTY.md,docs -DestinationPath .\dist\ClipNest-1.2.0-lite.zip -Force
    Compress-Archive -Path .gitignore,.gitattributes,.github,src,tests,docs,Build.ps1,Get-Tools.ps1,build-icon.cs,README.md,README.zh-TW.md,CHANGELOG.md,THIRD-PARTY.md,RELEASING.md -DestinationPath .\dist\ClipNest-1.2.0-source.zip -Force
    Get-ChildItem -Path .\dist\ClipNest-1.2.0-*.zip | Get-FileHash | ForEach-Object { $_.Hash+'  '+[IO.Path]::GetFileName($_.Path) } | Set-Content -Path .\dist\SHA256SUMS-1.2.0.txt -Encoding ascii
    Get-Content .\dist\SHA256SUMS-1.2.0.txt | Where-Object { $_ -match '-(lite|source)\.zip$' } | Set-Content -Encoding ascii .\dist\SHA256SUMS-public.txt
}
