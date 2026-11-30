---
title: "Changelog: ER-MKV-Remux"
schema_version: "1.0"
version: "0.7.0"
last_updated: "2026-11-30T18:48:00Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Changelog

## Unveröffentlicht

### Hinzugefügt

- Projektstruktur, Architekturentwurf und vorbereitende Schnittstellen.
- CLI zur strukturellen Analyse von BDMV-Verzeichnissen und Mountpunkten.
- Sortierte Anzeige der Playlist-Dateinamen als ungeprüfte Kandidaten.
- Fokussierte Tests für Struktur- und Fehlerfälle.
- Übergabedokumentation für die Windows-Weiterentwicklung.
- MIT-Lizenz und Freigabe zur öffentlichen Repositoryveröffentlichung.
- Neon-Logo für README und Programm, einschließlich Windows-ICO und PNG.
- Lesende UDF-ISO-Strukturanalyse mit Playlist-Kandidaten, Prüfsummenvergleich
  und neuem JSON-Bericht im benachbarten Arbeitsordner.
- Begrenzte lesende MPLS-Auswertung für ISO-Quellen: nominale Laufzeiten,
  Clipketten und Winkel, Kapitelmarken sowie Audio- und Untertitelmetadaten.
  Nicht unterstützte Strukturen werden pro Playlist als Fehler ausgewiesen.
- Lesende M2TS-Auswertung für referenzierte Clips je Playlist: PAT/PMT-Streams,
  PIDs, bekannte Streamtypen/Codecs und Sprachdeskriptoren sowie unterstützte
  Videoauflösungen und Frameraten. Begrenzte oder nicht erkannte Eigenschaften
  und ungültige Referenzen werden strukturiert protokolliert.
- M2TS-Integrationsvalidierung mit der vorhandenen Test-ISO dokumentiert:
  12 M2TS-Dateien, Streammetadaten, Playlist-Laufzeiten, Scanhinweise und
  unveränderte ISO-Prüfsumme und Dateimetadaten.
- Erklärbare Playlist-Kandidatenauswertung für lange Playlists mit erkannten
  Videostreams ergänzt; mehrere Kandidaten, Rangfolge nach Laufzeit und
  ausdrückliche Unsicherheiten statt automatischer Titelauswahl.
- Kandidatenbewertung mit der Test-ISO dokumentiert: zwei Langform-Kandidaten,
  Mehrdeutigkeit der wiederholten Clipreferenzen, ein sichtbarer Titel unter
  der Vorsortierungsschwelle und unveränderte ISO-Prüfsumme/Metadaten.
- Erklärbare Empfehlung je Playlist ergänzt (`Recommended`, `Possible`,
  `Unlikely`) mit Begründungen, Kennzahlen, Wiederholungsfaktor,
  Mehrdeutigkeiten und Caveats; keine automatische Einzelauswahl.
- Audio- und Untertitelvarianten unterscheiden jetzt auch PIDs und
  formatspezifische MPLS-Deskriptoren; PIDs können zwischen Clips variieren.
- Windows-Forms-Testoberfläche für ISO-/BDMV-Analyse, Playlistbewertungen,
  Detail- und JSON-Ansicht, manuelle Spurauswahl und Zielpfad.
- Lesende MPLS-/M2TS-Inhaltsanalyse und Kandidatenbewertung für BDMV-Verzeichnisse
  in der GUI, ohne Berichtsdatei im Quellverzeichnis.
- CI und Release-Workflow für Windows-x64-Pakete, Stable-Tag-basierte
  CalVer-Nightlies und Stable-Releases integriert; Release-Ablauf und
  Testplan für die erste Nightly-ISO-Prüfung dokumentiert.
- Externes MKVToolNix-`mkvmerge` in den GUI-Remuxablauf integriert: manuelle
  Playlist- und Spurauswahl, lesendes Staging benötigter MPLS-/CLPI-/M2TS-
  Dateien, Übernahme der Kapitel und geprüfte MKV-Ausgabe ohne Transcoding.
- Remuxgrenzen und Fehlerbehandlung ergänzt: bestehende Ziele werden nicht
  überschrieben; nicht unterstützte Playliststrukturen, fehlende oder
  wechselnde Spuren sowie Muxerfehler brechen den Lauf ab.
- Erste MKV aus der vorhandenen Test-ISO erzeugt und mit MKVToolNix
  identifiziert; Ergebnisse, ISO-Hashvergleich und eingeschränkter
  VLC-Dummy-Ausgabetest sind im Übergabedokument festgehalten.
- Windows-x64-Releasepaket, Nightly-Testplan und Paket-README auf den
  vorhandenen Remuxprototyp und dessen offene Player-/GUI-Prüfungen aktualisiert.
- PDB-Debugsymbole beim Release-Publish entfernt und vor dem ZIP-Erstellen
  auf Abwesenheit geprüft.

### Geändert

- Alle Projekte auf .NET 10 LTS umgestellt; SDK-Previewversionen ausgeschlossen.
- Typische ISO-, MKV- und M2TS-Mediendateien werden von Git ignoriert.

Nightly-Pre-Releases wurden veröffentlicht; ein Stable-Release steht aus.
