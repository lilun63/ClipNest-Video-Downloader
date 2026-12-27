# Icons and external tools · 圖示與外部元件

The source archive includes the upstream SVG artwork and PNG renditions. [The icon manifest](assets/sources.json) lists each icon, package version and source URL. No remote image requests are needed at runtime.

| Icons | Source and notices |
| --- | --- |
| Instagram | [Instagram logo 2022, Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Instagram_logo_2022.svg), credited to Instagram |
| YouTube, Facebook, X, TikTok, Vimeo, GitHub | [SVG Logos](https://github.com/gilbarbara/logos) via Iconify 1.2.21 · [CC0](assets/licenses/SVGLogos.txt) |
| Bilibili, Twitch, Dailymotion, Niconico | [Simple Icons](https://github.com/simple-icons/simple-icons) via Iconify 1.2.107 · [CC0](assets/licenses/SimpleIcons.md) |
| App and window icon | Microsoft [Fluent System Icons](https://github.com/microsoft/fluentui-system-icons), video-48, Iconify 1.2.21 · [MIT](assets/licenses/FluentUI.txt) |
| Empty queue | Microsoft [Fluent Emoji](https://github.com/microsoft/fluentui-emoji), clapper-board, Iconify 1.2.7 · [MIT](assets/licenses/FluentEmoji.txt) |
| Controls | [Lucide](https://lucide.dev/) via Iconify 1.2.169 · [ISC and MIT](assets/licenses/Lucide.txt) |

Monochrome SVGs use the app or brand color. The geometry is from the sources above. Brand names and marks belong to their respective owners. ClipNest is independent of the platforms listed here.

## 外部元件

完整版使用以下獨立的 Windows x64 執行檔。它們透過命令列執行，未修改其內容。輕量版與原始碼包不包含這些執行檔，使用者可執行 Get-Tools.ps1 從上游取得工具。腳本會核對每個執行檔或壓縮檔的 SHA-256，授權文件位於安裝後的 licenses 目錄。

| 工具 | 用途 | 上游版本、原始碼與授權文件 |
| --- | --- | --- |
| yt-dlp | 解析網址與下載 | [2026.12.12 發行頁](https://github.com/yt-dlp/yt-dlp/releases/tag/2026.12.12) · [原始碼](https://github.com/yt-dlp/yt-dlp/tree/2026.12.12) · `licenses/yt-dlp-LICENSE`、`licenses/yt-dlp-THIRD_PARTY_LICENSES.txt` |
| Deno | yt-dlp 所用 JavaScript 執行環境 | [v2.9.10 發行頁](https://github.com/denoland/deno/releases/tag/v2.9.10) · [原始碼](https://github.com/denoland/deno/tree/v2.9.10) · `licenses/Deno.md` |
| FFmpeg、FFprobe | 合併影音、轉換封裝與檢查檔案 | [Gyan 9.1 Essentials 發行頁](https://github.com/GyanD/codexffmpeg/releases/tag/9.1) · [建置資訊](https://www.gyan.dev/ffmpeg/builds/) · [FFmpeg 原始碼](https://github.com/FFmpeg/FFmpeg/tree/74e4393595) · `licenses/FFmpeg.txt` |

上游二進位檔可能含有不同授權的第三方相依套件，特別是打包後的 yt-dlp 與 FFmpeg Essentials。如要再次散布，請依實際發行版本核對對應授權、完整原始碼及建置資料的提供方式。此專案與兩個影音平台無隸屬或背書關係。
