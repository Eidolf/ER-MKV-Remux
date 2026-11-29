---
title: "ER-MKV-Remux"
schema_version: "1.0"
version: "0.3.1"
last_updated: "2026-11-29T10:36:35Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# ER-MKV-Remux

<p align="center">
  <img src="assets/logo.png" alt="ER-MKV-Remux Neon-Logo: Disc wird in einen Videocontainer übertragen" width="256">
</p>

Geplant ist ein verlustfreier Blu-ray-Remuxer für bereits entschlüsselte
Quellen: ISO, BDMV und physisches Laufwerk sollen nach MKV übertragen werden,
ohne Video, Audio oder Untertitel zu konvertieren.

## Konzeptstand

Eine CLI prüft ausschließlich die Verzeichnisstruktur eines BDMV-Ordners oder
einer gemounteten Disc. Sie listet Playlist-Dateinamen und zählt Playlist-,
Stream- und Clip-Info-Dateien; deren Inhalt wird nicht gelesen. Die Liste
enthält Kandidaten, keine geprüften oder abspielbaren Titel. Das Ergebnis
beweist weder, dass die Dateien
gültig oder entschlüsselt sind, noch dass ein Film remuxt werden kann.

ISO-Dateien können angegeben, aber noch nicht direkt analysiert werden.
Ein bereits durch das Betriebssystem gemountetes Image kann als Verzeichnis
übergeben werden. `drive` erwartet den Mountpunkt eines bereits gemounteten
Laufwerks; Geräteerkennung und Mounting sind nicht implementiert.

```sh
dotnet build ER-MKV-Remux.sln
dotnet run --project src/ER.MkvRemux.Cli -- analyze bdmv /pfad/zur/disc
dotnet run --project src/ER.MkvRemux.Cli -- analyze drive /pfad/zum/mountpunkt
dotnet run --project src/ER.MkvRemux.Cli -- analyze iso /pfad/zur/disc.iso
dotnet run --project tests/ER.MkvRemux.Tests
```

Benötigt werden ein stabiles .NET-10-SDK und ASP.NET-Core-Runtime 10 für das
`Microsoft.Extensions.Logging`-Konsolenlogging. `global.json` wählt ein
stabiles 10.0-SDK und erlaubt neuere 10.0-Feature-Bands; Preview-SDKs sind
ausgeschlossen. [.NET 10 ist die aktuelle unterstützte LTS-Version](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).

## Noch nicht implementiert

Hauptfilmerkennung, Analyse und Auswahl von Spuren, Kapitelübernahme,
MKV-Erzeugung, Fortschrittsanzeige, GUI und Theme-Engine fehlen. Daher sind
Verlustfreiheit, Bitidentität und Kompatibilität mit VLC/MPC-HC noch nicht
nachgewiesen. Es gibt keine Entschlüsselung oder Kopierschutzumgehung.
Der Lieferumfang und die weiteren Prüfungen stehen in der
[Architektur](docs/arc42/README.md); der [Übergabestand](HANDOFF.md)
beschreibt die nächste Windows-Iteration und die GitHub-Vorbereitung.

## Projektstatus

Findungs- und Konzeptphase, kein Produktrelease. Die Veröffentlichung des
Projektstands als öffentliches GitHub-Repository unter der [MIT-Lizenz](LICENSE)
wurde am 2026-11-29 freigegeben. Das private Projektwissen bleibt getrennt.
Das Neon-Logo liegt als PNG und Windows-Programmsymbol unter `assets/`.
Die CLI stellt das PNG im Ausgabeverzeichnis bereit und verwendet das ICO
als Anwendungssymbol; eine grafische Oberfläche ist noch nicht implementiert.
