# Build and release ClipNest

For users, [download ClipNest.exe](https://github.com/lilun63/ClipNest-Video-Downloader/releases/download/v1.3.0/ClipNest.exe). The steps below are for maintainers.

## Build on Windows x64

Use .NET Framework 4.8, PowerShell 5.1 or 7 and Python 3.10+ for the media test. Run from the project root.

```powershell
.\Build.ps1
.\Build.ps1 -Check
.\Build.ps1 -Media -Pack
Get-Content .\dist\SHA256SUMS-1.3.0.txt
```

- The first command compiles `dist\ClipNest.exe`. All UI resources, translations and icon notices are embedded.
- `-Check` prepares a separate set of verified test tools in `build\test-tools` using the same installer as the app. It checks corrupt downloads, recovery, cancellation, concurrent starts, offline reuse, the queue and both UI languages.
- `-Media` serves synthetic clips on loopback and checks encoded packets, MP3 bitrate, SRT timing and cancellation. `-Online` optionally probes public YouTube and Bilibili metadata. Inspect `build\checks` for UI previews.
- Run `-Pack` last. Each build recompiles the EXE. The pack step produces a source ZIP and SHA-256 list alongside the EXE. Keep the original files of each public release.

## Maintenance

Edit `src/Window.xaml` for layout, `src/Strings.tsv` for translations and `src/Sites.cs` for site descriptions. The PNG files in `assets/icons` are embedded during compilation. The corresponding SVG files and `assets/sources.json` identify the upstream artwork. To refresh an icon, obtain the same asset at the listed version, keep the SVG and PNG names in sync and retain its license. Use resvg 2.6.2 to export PNGs. The app icon is 512 px wide, the empty state is 384 px, Instagram is 144 px, other brands are 96 px and controls are 72 px.

`src/ToolSetup.cs` pins the HTTPS URLs, archive sizes, exact ZIP entries and SHA-256 digests for each executable. To update a tool, confirm its provenance and release checksum, compute extracted hashes, update the pins and tool folder version, review THIRD-PARTY.md, then test with an empty cache. The app stores separate executables in `%LOCALAPPDATA%\ClipNest\tools\2026.12.12-2.9.10-9.1`. Settings remain in `%LOCALAPPDATA%\ClipNest\settings-v1.2.json`.

## 發布與驗證

1. 更新組件版本、視窗說明、manifest、README、更新紀錄、Build.ps1 與 Windows 工作流程中的版本。核對原始碼 ZIP 包含可重建的檔案，排除本機設定、帳號、金鑰及第三方執行檔。
2. GitHub Actions 的 Windows 測試環境會先把一個 EXE 複製到空資料夾並啟動。確認四個工具都到位，沿用這些工具進行檢查與本機影音測試。`-FirstRun` 僅用於全新的 GitHub 託管 Windows 環境。
3. 以同一來源提交標記 `v1.3.0`。發布 `ClipNest.exe`、`ClipNest-1.3.0-source.zip` 及 `SHA256SUMS-1.3.0.txt`。在 GitHub Actions 手動執行 Windows 工作流程並填入發行 EXE 的 SHA-256，會先下載公開版、比對雜湊，再用這份檔案做首次啟動測試。
4. 從 GitHub 匿名下載三個檔案並確認雜湊。保留舊版標籤與檔案，需要修正時另發新版本。

目前未設定數位簽章。如日後採用程式碼簽署服務，請在編譯之後、計算雜湊之前簽署並加上時間戳記。保留服務設定、憑證續期與復原方式，使用受保護的金鑰儲存區，勿將私鑰或密碼放入儲存庫或壓縮檔。圖示與外部工具的授權請見 [THIRD-PARTY.md](THIRD-PARTY.md)。
