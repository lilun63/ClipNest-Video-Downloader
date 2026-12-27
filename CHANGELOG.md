# Changelog · 變更紀錄

## 1.3.0 · 2026-12-27

- Download and run one Windows x64 executable. No extraction or manual setup script is required.
- First launch fetches pinned yt-dlp, Deno, FFmpeg and FFprobe releases over HTTPS. ClipNest verifies SHA-256 digests and repairs missing or damaged tools.
- Queue videos during setup. Cancel or retry without losing queued links. Completed components are reused.
- Windows CI tests the standalone app on a clean runner and processes synthetic media with the tools it installs.
- 從 GitHub 下載單一 ClipNest.exe 後直接開啟，免解壓縮、免手動執行腳本。
- 首次啟動自動下載並驗證元件。準備期間就能加入影片，取消或重試會保留佇列，之後只需補齊遺失或損壞的元件。

## 1.2.0 · 2026-12-27

- ClipNest starts in English. Switch to Traditional Chinese without changing subtitle settings or interrupting the queue.
- Rounded window corners, an always-visible list of supported and experimental sites, and a guide to accepted URLs.
- Bundled sourced icons with per-asset references and license notices.
- Added the author's GitHub profile in the footer and English and Traditional Chinese documentation.
- 預設英文，可即時切換繁體中文並記住選擇，保留字幕設定與工作佇列。
- 新增圓角外框、常駐網站清單、連結格式指南及右下角 GitHub 個人頁連結。

## 1.1.0 · 2026-12-27

- 加入 MP3 輸出，提供 128、192、256 及 320 kbps。另增「原音訊」，以 FFmpeg 直接複製平台音軌。
- 加入獨立 SRT 模式，也能隨影音另存指定語言的字幕。可選取平台自動字幕，字幕下載失敗時保留成功取得的影音。
- 接受 TikTok、Instagram、Facebook、X、Vimeo、Dailymotion、Twitch 和 Niconico 的單支影片連結。各平台實測狀態見 README。
- 同一連結可排入不同輸出模式。成品和同批字幕使用一致的檔案編號。首次開啟時沿用 1.0 的偏好，後續分開儲存。
- 新增 GitHub Actions、本機影音資料比對、字幕時間碼檢查與不含外部工具的輕量發行包。

## 1.0.0 · 2026-12-27

- 首次發行繁體中文 Windows x64 免安裝版。
- 整合 Bilibili 與 YouTube 單支影片連結，支援多筆加入佇列。
- 新增分 P、Shorts、畫質上限、MP4／MKV、目的地和偏好保存。
- 新增即時進度、取消、錯誤提示、重試及完成後定位檔案。
- 以獨立資料夾暫存每筆下載，同名成品自動編號。
- 附帶原始碼、建置與封裝腳本、測試和第三方元件資訊。
