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

ClipNest.exe embeds the icon credits and notices from this repository. At first launch it retrieves the separate unmodified executables listed below from their upstream releases. They are not bundled in ClipNest.exe or the source archive.

首次開啟時，程式會從上游的 GitHub Releases 下載固定版本，驗證套件和執行檔的 SHA-256 後存至 `%LOCALAPPDATA%\ClipNest\tools` 下的版本資料夾。各工具以獨立程序執行。

| 工具 | 用途 | 上游版本與授權 |
| --- | --- | --- |
| yt-dlp | 解析網址與下載 | [2026.12.12 發行頁](https://github.com/yt-dlp/yt-dlp/releases/tag/2026.12.12) · [授權](https://github.com/yt-dlp/yt-dlp/blob/2026.12.12/LICENSE) · [套件內其他授權](https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/THIRD_PARTY_LICENSES.txt) |
| Deno | yt-dlp 的 JavaScript 執行環境 | [v2.9.10 發行頁](https://github.com/denoland/deno/releases/tag/v2.9.10) · [授權](https://github.com/denoland/deno/blob/v2.9.10/LICENSE.md) |
| FFmpeg、FFprobe | 合併影音、轉換封裝、檢查檔案 | [Gyan 9.1 Essentials 發行頁](https://github.com/GyanD/codexffmpeg/releases/tag/9.1) · [建置資訊](https://www.gyan.dev/ffmpeg/builds/) · [授權與原始碼](https://github.com/FFmpeg/FFmpeg/tree/74e4393595) |

上游二進位檔可能含有不同授權的第三方相依套件，特別是打包後的 yt-dlp 與 FFmpeg Essentials。如要再次散布，請依實際發行版本核對對應授權、完整原始碼及建置資料的提供方式。此專案與各影音平台無隸屬或背書關係。
