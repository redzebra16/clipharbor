# ClipHarbor

[Linux, macOS and Windows ARM64 · Portable beta downloads](https://github.com/redzebra16/clipharbor/releases/tag/portable-beta2) · [Requirements and platform differences](portable/README.md)

Batch video conversion for Windows with drag and drop, six output profiles and a live time estimate.

[Download ClipHarbor 1.5.0](https://github.com/redzebra16/clipharbor/releases/download/v1.5.0/ClipHarbor.exe) · [SHA-256](release/ClipHarbor.exe.sha256) · [Releases](https://github.com/redzebra16/clipharbor/releases)

![ClipHarbor in dark mode with drop zones, output profile, progress and activity log](docs/dark.png)

<details>
<summary>Light mode</summary>

![ClipHarbor in light mode](docs/light.png)

</details>

## Get started

1. ClipHarbor requires Windows and .NET Framework 4.8. On startup it checks for FFmpeg and ffprobe. If missing, it automatically installs Gyan.FFmpeg for your Windows user via WinGet. This requires internet and Windows App Installer. Existing working tools are reused. For offline use, place both executables from a full [FFmpeg build](https://ffmpeg.org/download.html) in ffmpeg/bin next to ClipHarbor.exe before launching. The download does not bundle FFmpeg.
2. Save ClipHarbor.exe in a writable folder and run it. Pick your language on first launch. The gear button changes the language later. The sun or moon switches themes.
3. Drop videos or one folder into Source. Folder scans cover only the top level. Click the drop zone to browse folders.
4. Choose a format. Drop a destination folder onto Output folder or leave the automatic subfolder selected.
5. Optionally select Estimate size. ClipHarbor encodes three temporary three-second samples per video or the whole clip for videos up to nine seconds. The log shows each estimate and the progress panel shows the combined estimate. Scene changes and keyframes can affect accuracy. Temporary clips are deleted after sampling.
6. Select Convert. Existing output files are skipped. Cancelling leaves completed files intact.

## Live estimates and media tags

Move the slider from Auto to 0.1–100 Mbit/s to set a target video bitrate. After probing durations, ClipHarbor updates the size per file and the batch total using duration, video rate, 128 kbit/s if audio is present, and 0.5% estimated overhead. Actual sizes vary, especially for short clips. Select a quality preset to return to Auto.

Media tags can apply to all files or individual files in the Windows desktop edition. Use {file} for the original stem. Blank fields inherit the batch value or source metadata where supported. Use MP4 for Plex. Enable [Prefer local metadata](https://support.plex.tv/articles/advanced-settings-plex-movie-agent/) and refresh metadata. Display depends on the library agent. Existing files are skipped.

Windows desktop shows system CPU and RAM usage, NVIDIA GPU 0 load and power via nvidia-smi and available CPU Package and DRAM power sensors via LibreHardwareMonitor or OpenHardwareMonitor. A dash means unavailable. Expand the log to see earlier events.

## Output profiles

| Container | Video | Audio |
| --- | --- | --- |
| MP4 | H.264 or HEVC | AAC |
| MKV or MOV | H.264 | AAC |
| WebM | VP9 | Opus |
| AVI | MPEG-4 Part 2 | MP3 |

Choose High quality, Balanced or High compression for each profile. Set a resolution limit from 360p to 2160p or keep the original. Portrait videos use the rotated limit. The log shows actual input and output sizes and the percentage change for each video and for the batch. Use a new destination when comparing settings.

By default, conversion keeps the source resolution with padding for odd dimensions, uses a constant frame rate and converts HLG or PQ to SDR. Only the first audio track is included. Subtitles are omitted. Output size can increase. Videos are processed locally.

## Languages

Deutsch · English · Español · Français · Italiano · Português · Nederlands · Polski · Türkçe · Русский · 简体中文 · 日本語

## Updates

Install [Git for Windows](https://git-scm.com/download/win) for optional updates. Select Updates to check stable Git tags. After confirmation the app downloads the tagged project, compares the executable's version and SHA-256 with the release files, backs up the previous executable as a versioned .bak file and restarts. The checksum comes from the same repository and is not an independent digital signature. To roll back, close the app and restore the backup as ClipHarbor.exe.

## Build

Run `./Build.ps1` from Windows PowerShell. For a new release, change both version attributes in App.cs, rebuild, commit the source with the release directory and tag the commit as vX.Y.Z. Attach the matching executable and checksum to the GitHub release.





For optional Authenticode signing, set CLIPHARBOR_CERT to the thumbprint of your trusted code signing certificate in CurrentUser/My before building. Unsigned downloads may trigger Windows SmartScreen.

