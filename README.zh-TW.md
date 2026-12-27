# 拾影 ClipNest

Windows 影片下載器，支援 YouTube、Bilibili（B站）等八個網站。可下載影片、單獨擷取音訊或儲存字幕。

**[下載 Windows x64 版](https://github.com/lilun63/ClipNest/releases/latest/download/ClipNest-1.2.0-lite.zip)** · [English](README.md) · [版本資訊](https://github.com/lilun63/ClipNest/releases/latest)

## 開始使用

1. 解壓縮 ZIP，進入解壓後的資料夾，開啟 PowerShell。
2. 首次使用時執行 `.\Get-Tools.ps1`，下載並驗證必要元件。
3. 開啟 `ClipNest.exe`，在右上角將 English 切換成「繁體中文」。貼上連結、選擇格式，按 **Enter** 開始下載。

適用於 Windows 10／11 x64，需要 .NET Framework 4.8 以上版本。程式與安裝腳本尚未簽署數位簽章。

![拾影下載佇列示範](docs/zh-TW.png)

## 支援網站

**YouTube、Bilibili、Instagram、Facebook、X、Twitch、Dailymotion、Niconico**

TikTok 和 Vimeo 仍在測試中，網站可能拒絕連線。點「連結格式」可查看網址範例。請僅下載自己擁有或已取得授權的公開影片。

## 選擇格式

| 選項 | 儲存內容 |
| --- | --- |
| MP4 或 MKV | 平台提供的影片，不重新編碼 |
| MP3 | 128 至 320 kbps 的有損壓縮音訊 |
| 原音訊 | 直接複製平台音軌，不重新編碼 |
| 僅字幕 SRT | 平台提供的指定語言字幕，不下載影音 |

一次最多貼上 30 個連結。要連同影音儲存字幕，在「字幕」選擇語言即可。檔案預設存到 `Downloads\ClipNest`，可按「變更」指定位置。

[建置與測試](RELEASING.md) · [圖示來源與元件](THIRD-PARTY.md) · [@lilun63](https://github.com/lilun63)
