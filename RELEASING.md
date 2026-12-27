# Build, test and release

On Windows x64, use .NET Framework 4.8, PowerShell 5.1 or 7 and curl.exe. Python 3.10 or later is only needed for the local media test.

```powershell
.\Get-Tools.ps1
.\Build.ps1 -Check
.\Build.ps1 -Media -Pack
```

The optional `-Online` switch checks public Bilibili and YouTube metadata. The media test serves synthetic files on loopback and checks encoded packets, MP3 bitrate, SRT timing and cancellation. Inspect the rendered screens under `build/checks` before refreshing `docs`. Run `-Pack` last to package the final build and calculate checksums.

Edit `src/Window.xaml` for layout, `src/Strings.tsv` for translations and `src/Sites.cs` for site descriptions. The PNG files in `assets/icons` are embedded during compilation. The corresponding SVG files and `assets/sources.json` identify the upstream artwork. To refresh an icon, obtain the same asset at the listed version, keep the SVG and PNG names in sync and retain its license. Use resvg 2.6.2 to export PNGs. The app icon is 512 px wide, the empty state is 384 px, Instagram is 144 px, other brands are 96 px and controls are 72 px.

Publish the lightweight archive, source archive and `SHA256SUMS-public.txt` under the same tag as the source commit. Do not commit account credentials or signing keys. Keep signing keys in a protected certificate store and retain recovery and renewal information separately.

## GitHub 發布與維護

## 準備儲存庫

在專案根目錄或解開的 `source.zip` 內建立儲存庫。版本控制範圍如下。

- `src`、`tests`、`docs`、`.github/workflows/windows.yml`
- `Build.ps1`、`Get-Tools.ps1`、`build-icon.cs`
- `.gitattributes`、`.gitignore`、assets、兩份 README、CHANGELOG、THIRD-PARTY 和這份說明

`build` 和 `dist` 為本機建置產物。上傳前用 `git status --short --ignored` 及 `git diff --cached --stat` 確認檔案範圍。請勿上傳個人設定、Cookie、下載內容或任何金鑰。

此版本尚未指定專案本身的授權條款。第三方授權文件僅適用於各自元件。若維護者日後新增 LICENSE，請同步更新 README 與 Build.ps1。

## 建置與驗證

在乾淨的 Windows x64 環境操作。詳細需求見 README。

```powershell
.\Get-Tools.ps1
.\Build.ps1 -Media -Pack
.\build\Checks.exe .\build\checks window
Get-Content .\dist\SHA256SUMS-1.2.0.txt
```

可另外執行 `.\Build.ps1 -Online` 以公開樣本檢查 YouTube 和 Bilibili 的連線解析。此選項會重新編譯，發行前請以最終一次 `-Pack` 產生的 ZIP 及其雜湊為準。檢視 `build/checks` 的示範畫面，介面改版時同步更新 docs。

`.github/workflows/windows.yml` 對 main 推送、Pull Request 與手動觸發，在 Windows 上抓取固定版本工具並執行本機媒體測試和封裝。使用唯讀的儲存庫權限，不會上傳或發布成品。

## 發行檔案

1. 檢查版本號、CHANGELOG、相依版本及介面說明。若需要簽章，在 Build.ps1 編譯後與壓縮前整合自己的簽署程序，保留私鑰於受保護的金鑰存放區，另存憑證續期資料與時間戳記設定。
2. 建議在 GitHub Releases 以 `v1.2.0` 標記發行，提供 `ClipNest-1.2.0-lite.zip` 與原始碼。輕量版的安裝腳本從上游下載並核對元件，不把第三方執行檔納入儲存庫。
3. 若只提供輕量版與原始碼，可用下方指令產生對應的校驗清單。完整版另含 yt-dlp、FFmpeg、FFprobe、Deno，若要再次散布，請先核對 THIRD-PARTY.md 和各上游授權及對應原始碼提供要求。
4. 在空白目錄解開輕量版並測試 `.\Get-Tools.ps1` 和 `.\ClipNest.exe`。保留前版標籤、來源及雜湊供回復。

```powershell
Get-Content .\dist\SHA256SUMS-1.2.0.txt |
    Where-Object { $_ -match '-(lite|source)\.zip$' } |
    Set-Content -Encoding ascii .\dist\SHA256SUMS-public.txt
```

相關文件可參考 [GitHub Releases](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases) 和 [GitHub 大型檔案說明](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github)。
