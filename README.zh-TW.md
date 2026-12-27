<h1 align="center">
  <img src="https://raw.githubusercontent.com/lilun63/ClipNest-Video-Downloader/v1.3.0/assets/icons/app.png" width="44" align="middle" alt="">
  拾影 ClipNest
</h1>

<p align="center">
  <strong>Windows 版 YouTube 影片下載器</strong><br>
  一次最多貼上 <strong>30 個連結</strong>，存成 <strong>MP4 或 MKV</strong>，保留所選畫質，不重新編碼。<br>
  也支援 Bilibili（B 站）、Instagram、Facebook、X、Twitch、Dailymotion 和 Niconico。
</p>

<p align="center">
  <a href="https://github.com/lilun63/ClipNest-Video-Downloader/releases/download/v1.3.0/ClipNest.exe"><img src="https://img.shields.io/badge/%E4%B8%8B%E8%BC%89_Windows_x64_%E7%89%88-v1.3.0-744CF5?style=for-the-badge&amp;labelColor=502DC0" alt="下載拾影 ClipNest v1.3.0 Windows x64 版（EXE）"></a>
</p>

<p align="center">
  <a href="#快速開始">快速開始</a> ·
  <a href="#支援網站">支援網站</a> ·
  <a href="README.md">English</a>
</p>

<p align="center">
  <img src="docs/zh-TW.png" width="720" alt="拾影下載佇列中，Bilibili 影片與中文字幕正在下載，YouTube 已轉成 MP3，另一筆單獨下載字幕的任務正在排隊">
</p>

## 快速開始

Windows 10 或 11（x64） · .NET Framework 4.8 以上 · [版本資訊](https://github.com/lilun63/ClipNest-Video-Downloader/releases/tag/v1.3.0)

1. [下載 ClipNest.exe](https://github.com/lilun63/ClipNest-Video-Downloader/releases/download/v1.3.0/ClipNest.exe)，按兩下開啟。右上角可將「English」切換成「繁體中文」。
2. 貼上 YouTube 影片、Shorts 或其他支援網站的公開連結。
3. 選「影片 MP4」或「影片 MKV」，按 **Enter**。預設使用最佳畫質，檔案存到 `Downloads\ClipNest`。

**第一次開啟**會自動從 GitHub 下載並驗證約 190 MB 的元件。這時就能加入影片，準備好會自動開始下載。之後會沿用已驗證的元件，若網路中斷，按「重試」即可。

程式尚無數位簽章，Windows 可能會顯示警告。[查看 SHA-256 校驗值](https://github.com/lilun63/ClipNest-Video-Downloader/releases/download/v1.3.0/SHA256SUMS-1.3.0.txt)

## 支援網站

| 網站 | 可貼上的連結 |
| --- | --- |
| **YouTube** | 一般影片、Shorts、`youtu.be` 短網址 |
| **Bilibili（B 站）** | 影片、指定分 P、BV 或 av 編號 |
| **Instagram、Facebook** | 影片貼文、Reels |
| **X** | 含影片的貼文 |
| **Twitch** | 直播錄影、剪輯片段 |
| **Dailymotion、Niconico** | 影片、短網址 |

**TikTok 和 Vimeo 仍在測試中**，可能要求登入或拒絕連線。[查看連結範例](docs/sites.png)

請貼上單支影片的連結。目前不支援整份播放清單或進行中的直播。請僅下載自己擁有或已取得授權的內容。

## 音訊與字幕

- **影片搭配字幕**｜在「字幕」選擇語言，即可另存 SRT。勾選「含自動字幕」也會下載平台提供的自動辨識字幕。
- [**僅字幕 SRT**](docs/subtitles.png)｜只儲存平台提供的字幕，不下載影音。
- **原音訊**｜直接複製平台提供的音軌，不重新編碼。
- [**音訊 MP3**](docs/mp3.png)｜可選 128、192、256 或 320 kbps。轉成 MP3 會有音質損失。

---

[建置與測試](https://github.com/lilun63/ClipNest-Video-Downloader/blob/main/RELEASING.md) · [變更紀錄](CHANGELOG.md) · [圖示來源與元件](THIRD-PARTY.md) · [@lilun63](https://github.com/lilun63)
