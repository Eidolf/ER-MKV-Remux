---
title: "ER-MKV-Remux"
schema_version: "1.0"
version: "0.11.0"
last_updated: "2026-12-01T01:26:28Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# ER-MKV-Remux

<p align="center">
  <img src="assets/logo.png" alt="ER-MKV-Remux Neon-Logo: Disc wird in einen Videocontainer übertragen" width="256">
</p>

ER-MKV-Remux ist ein Windows-Werkzeug zum Analysieren und Remuxen bereits
entschlüsselter Blu-ray-Quellen nach MKV. Ausgewählte Originalspuren und
Kapitel werden ohne Neukodierung übernommen.

## Funktionen

- UDF-Blu-ray-ISOs und BDMV-Verzeichnisse analysieren.
- Playlists mit Empfehlungen und Hinweisen anzeigen; Titel, Audio- und
  Untertitelspuren manuell auswählen.
- Mit separat installiertem MKVToolNix `mkvmerge` eine MKV erstellen,
  Fortschritt anzeigen und den Vorgang abbrechen.
- Analyseergebnisse in der GUI einsehen; bei ISO-Quellen zusätzlich einen
  JSON-Bericht neben der Quelle erzeugen.
- Über eine CLI ISO-Dateien analysieren oder die Struktur von BDMV-Ordnern
  und bereits gemounteten Laufwerken prüfen.

## Voraussetzungen

- Windows x64 für das veröffentlichte GUI-Paket.
- Eine rechtmäßig nutzbare, **bereits entschlüsselte** Blu-ray-ISO mit
  UDF-Dateisystem oder ein BDMV-Verzeichnis. Die Anwendung entschlüsselt
  keine Medien und umgeht keinen Kopierschutz.
- Für den Remux separat installiertes
  [MKVToolNix](https://mkvtoolnix.download/downloads.html#windows) mit
  `mkvmerge.exe`; es wird nicht mitgeliefert.
- Lesezugriff auf die Quelle und Schreibzugriff auf das Ziel. Bei ISO-Analyse
  ist zusätzlich Schreibzugriff auf `ER-MKV-Remux-Work` neben der ISO nötig.
  Für den Remux sind auf dem Ziellaufwerk mindestens die doppelte Größe der
  zu kopierenden Dateien plus 256 MiB frei zu halten.

Für lokale Builds werden ein stabiles .NET-10-SDK und ASP.NET-Core-Runtime 10
benötigt. Weitere Hinweise stehen in [Bedienung und Entwicklung](docs/BENUTZUNG.md).

## Installation

1. Auf der [Release-Seite](https://github.com/Eidolf/ER-MKV-Remux/releases)
   eine verfügbare Windows-x64-Vorabversion und ihre SHA-256-Datei herunterladen.
2. Den Download wie im [Release-Prozess](docs/RELEASE.md#paket-und-start)
   beschrieben prüfen und das ZIP vollständig außerhalb der Medienquelle
   entpacken. Das Paket ist nicht signiert und enthält die .NET-Laufzeit.
3. Für Remux MKVToolNix separat installieren und `ER.MkvRemux.Gui.exe` starten.
   Wird `mkvmerge` nicht automatisch gefunden, in der GUI „mkvmerge auswählen“
   verwenden.

## Nutzung

1. Eine ISO oder ein BDMV-Verzeichnis auswählen und „Analyse starten“.
2. Empfehlungen und Hinweise prüfen; Playlist und gewünschte Audio- und
   Untertitelspuren manuell auswählen.
3. Eine Zieldatei außerhalb der Quelle wählen und „Remux starten“.
   Vorhandene Zieldateien werden nicht überschrieben.
4. Bei Bedarf den Remux mit „Abbrechen“ beenden.

Die Quellen werden lesend geöffnet; Betriebssystem oder NAS können dennoch
Zugriffszeitstempel aktualisieren. Bei ISO vergleicht die Standardanalyse
Dateigröße, Änderungsdatum und Attribute. Ein vollständiger SHA-256-Vergleich
ist optional und liest die ISO zweimal vollständig.

Nach einem Absturz oder bei gesperrten Dateien können temporäre
`.er-mkv-remux-*`-Ordner neben dem Ziel zurückbleiben, ohne dass die GUI dies
zuverlässig meldet. Sie dürfen erst entfernt werden, wenn kein zugehöriges
`mkvmerge.exe` mehr läuft. Mehr zur [Bedienung und Bereinigung](docs/BENUTZUNG.md).

### CLI

Die CLI ist ein Analysewerkzeug; sie remuxt nicht. Mit installiertem SDK
kann beispielsweise eine ISO untersucht werden:

```powershell
dotnet run --project .\src\ER.MkvRemux.Cli -- analyze iso 'C:\Medien\quelle.iso'
```

Weitere Befehle und der isolierte Build stehen in
[Bedienung und Entwicklung](docs/BENUTZUNG.md#cli-und-lokaler-build).

## Grenzen

Die Playlistempfehlungen sind eine Vorsortierung, keine automatische
Hauptfilmauswahl oder Garantie für Abspielbarkeit. Unterstützt werden normale
Playlists mit M2TS-Clips; Stillstände, Zufallswiedergabe, alternative Winkel
und zwischen PlayItems wechselnde ausgewählte Spuren werden abgelehnt.
mkvmerge-Warnungen brechen den Remux ab. Ein vollständiger Streamvergleich
oder eine Playerprüfung wird durch die Ausgabeprüfung nicht ersetzt.

Die CLI prüft BDMV-Verzeichnisse und gemountete Laufwerke nur strukturell;
Geräteerkennung und Mounting sind nicht implementiert.

## Projektstatus

Vorabversion als Nightly verfügbar; ein Stable-Release steht noch aus.
Die Medien- und Playerkompatibilität ist noch nicht umfassend geprüft.

## Lizenz

ER-MKV-Remux steht unter der [MIT-Lizenz](LICENSE). Das separat bereitgestellte
MKVToolNix steht unter GPL Version 2.

## Weiterführende Dokumentation

- [Bedienung und Entwicklung](docs/BENUTZUNG.md) – GUI, CLI und lokaler Build.
- [Changelog](CHANGELOG.md) – Änderungen.
- [Release-Prozess](docs/RELEASE.md) – Pakete und Veröffentlichung.
- [Stable-Readiness](docs/STABLE-READINESS.md) – Bewertung und offene Prüfungen.
- [Übergabe](HANDOFF.md) – Projektstand und dokumentierte Nachweise.
- [Nightly-Testplan](docs/NIGHTLY-TESTPLAN.md) – manuelle Abnahme.
- [Architektur](docs/arc42/README.md) – Aufbau und technische Grenzen.
