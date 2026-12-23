# ClipHarbor

Windows desktop video converter powered by FFmpeg. German interface, light and dark themes, folder drag and drop, batch conversion, progress and an estimated completion time.

## Installation

Download [ClipHarbor.exe](release/ClipHarbor.exe) into a writable folder. Windows needs .NET Framework 4.8 and FFmpeg with ffprobe on PATH. Updates require Git for Windows with access to this private repository.

## Bedienung

Quellordner hineinziehen und Ausgabe wählen. Standardmäßig legt ClipHarbor einen Unterordner für das Zielformat an. Ein eigener Zielordner kann über „Auswählen“ oder per Drag-and-drop festgelegt werden. „Konvertieren“ verarbeitet die Dateien direkt im Quellordner. Vorhandene Zieldateien bleiben erhalten.

MP4 mit H.264 oder HEVC, MKV, MOV, WebM und AVI stehen zur Auswahl. Die Konvertierung übernimmt die erste Tonspur, wandelt HDR in SDR um und erzeugt eine konstante Bildrate. Untertitel und weitere Tonspuren werden nicht übernommen.

## Updates

„Updates prüfen“ liest stabile Git-Tags im Format vX.Y.Z. Erst nach Bestätigung lädt ClipHarbor die Version aus dem privaten Repository, vergleicht SHA-256 und Versionsnummer und startet neu. Die bisherige EXE bleibt als versionsbezogene .bak-Datei erhalten. Bei Bedarf die Anwendung schließen und die Sicherung wieder in ClipHarbor.exe umbenennen. Nur vertrauenswürdigen Personen Schreibzugriff erteilen. Die Prüfsumme kommt aus demselben Repository und ist keine unabhängige Signatur.

## Build

In Windows PowerShell im Projektverzeichnis Build.ps1 ausführen. Für eine neue Ausgabe beide Versionsattribute in App.cs ändern, neu bauen, Quellcode und release zusammen committen und mit der passenden Versionsnummer taggen. Keine Zugangsdaten einchecken.

## Version 1.0.0

Erste Git-Version mit sechs Ausgabeprofilen, umschaltbarem Design, Versionsanzeige und manueller Updateprüfung.
