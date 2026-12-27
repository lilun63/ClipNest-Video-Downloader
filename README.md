# ClipNest

A Windows video downloader for YouTube, Bilibili and six other sites. Save videos, audio or subtitles in a few clicks.

**[Download for Windows x64](https://github.com/lilun63/ClipNest/releases/latest/download/ClipNest-1.2.0-lite.zip)** · [繁體中文](README.zh-TW.md) · [Release notes](https://github.com/lilun63/ClipNest/releases/latest)

## Get started

1. Extract the ZIP. Open PowerShell in the extracted folder.
2. Run `.\Get-Tools.ps1` once to download and verify the required tools.
3. Open `ClipNest.exe`, paste a link, choose a format and press **Enter**.

Requires Windows 10 or 11 x64 and .NET Framework 4.8 or later. The app and setup script are unsigned. Switch between English and Traditional Chinese in the top right.

![ClipNest with sample downloads](docs/queue.png)

## Supported sites

**YouTube · Bilibili · Instagram · Facebook · X · Twitch · Dailymotion · Niconico**

TikTok and Vimeo are experimental and may block requests. Open the [link guide](docs/sites.png) for examples. Use public video links and download only material you own or have permission to save.

## Choose a format

| Choose | Save |
| --- | --- |
| MP4 or MKV | Video without re-encoding |
| MP3 | Compressed audio at 128–320 kbps |
| Original audio | The site's audio track without re-encoding |
| Subtitles only | SRT files in the selected languages, when available |

Paste up to 30 links at once. To save subtitles alongside media, pick a language under **Subtitles**. Files go to `Downloads\ClipNest` unless you select **Change**.

[Build and test](RELEASING.md) · [Icon sources and credits](THIRD-PARTY.md) · [@lilun63](https://github.com/lilun63)
