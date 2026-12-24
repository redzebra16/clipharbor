# ClipHarbor Portable · Beta 2

Download the [portable builds](https://github.com/redzebra16/clipharbor/releases/tag/portable-beta2). Choose x64 for Intel/AMD or ARM64 for Apple Silicon and other 64-bit ARM systems.

Extract the archive. Run ./ClipHarbor in a terminal on Linux or macOS. On Windows ARM64 run ClipHarbor.exe. Keep the terminal open. The app opens a local browser tab. If it does not, copy the printed private URL into your browser. Use Beenden to stop the local service. Closing the tab alone does not stop it.

Install FFmpeg and ffprobe on PATH before converting. Examples are brew install ffmpeg on macOS, sudo apt install ffmpeg zenity xdg-utils on Ubuntu and Debian, or an ARM64-compatible FFmpeg distribution on Windows. The folder picker uses Zenity on Linux. Absolute paths also work.

Choose Quelle (source file or folder), Ziel (optional destination folder), output profile, maximum resolution and compression. Größe schätzen estimates the output size. Konvertieren starts the batch. Existing files are skipped. The browser only connects to loopback. Videos stay local.

This German-language beta has six profiles, compression, downscaling, HDR conversion, progress, size estimates and cancellation. The Windows desktop edition still has additional features including drag and drop, translations, automatic dependency setup and updates. These builds are unsigned and not notarized. OS security settings may block them. Conversion tests ran on Windows x64 only.

## Build from this directory

With Go 1.27 and FFmpeg installed, run go test main.go main_test.go. Build with CGO_ENABLED=0 GOOS=linux GOARCH=arm64 go build -trimpath -o ClipHarbor main.go. Supported targets are linux and darwin with amd64 or arm64, and windows with arm64.
 further features include live target bitrate estimates, shared metadata tags and a collapsible log. Hardware monitoring is specific to the Windows desktop edition.
