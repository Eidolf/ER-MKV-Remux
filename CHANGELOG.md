---
title: "Changelog: ER-MKV-Remux"
schema_version: "1.0"
version: "0.11.0"
last_updated: "2026-12-01T01:26:28Z"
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
- Automatische mkvmerge-Erkennung beim GUI-Start (gespeicherter Pfad,
  Programmverzeichnis, `PATH`, Standardpfade, Scoop, Windows-Uninstall-Einträge)
  mit Versionsprüfung, Statuszeile, Downloadlink und gespeicherter
  Einstellung in `%APPDATA%\ER-MKV-Remux\settings.json`.
- Abbrechen des Remux (Kopieren und mkvmerge inklusive Prozessbaum) mit
  Aufräumen der Zwischen- und Zieldatei.
- Prozentfortschritt für Kopieren und Mux; Speicherplatzprüfung vor dem
  Kopieren (doppelte Kopiergröße plus 256 MiB).
- Zielvorschlag `<ISO-Ordner>\<ISO-Name> - <Playlist>.mkv`.
- Optionale vollständige SHA-256-Prüfung der ISO (GUI-Checkbox, CLI
  `--verify-hash`) und Feld `IntegrityCheck` im Bericht.
- [Stable-Readiness-Review](docs/STABLE-READINESS.md) mit Lizenzentscheidung,
  Werkzeugbewertung, Messwerten und Muss-/Sollte-/Kann-Liste.
- Absicherungsreview für Stable dokumentiert (mkvmerge-Erkennung,
  Abbruchpfad, Release-Regeln), Erwartungswerte für `00003.mpls` im
  Testplan und Hinweis auf zurückgebliebene `.er-mkv-remux-*`-Ordner.
- Release-Entscheidung vom 2026-11-30 dokumentiert: Nightly zur
  Benutzerabnahme, kein Stable. Das Nightly der Stable-Vorbereitung wurde
  anschließend veröffentlicht. Lokale Paketierung erfordert PowerShell 7.

### Geändert

- README als Produkteinstieg neu gegliedert; ausführliche Bedienung und
  isolierter Build stehen in [Bedienung und Entwicklung](docs/BENUTZUNG.md).
  Die [Übergabe](HANDOFF.md#readme-neuordnung) dokumentiert die
  Inhaltszuordnung und verlinkt den ursprünglichen Stand.
- Alle Projekte auf .NET 10 LTS umgestellt; SDK-Previewversionen ausgeschlossen.
- Typische ISO-, MKV- und M2TS-Mediendateien werden von Git ignoriert.
- ISO-Analyse liest standardmäßig nicht mehr die gesamte ISO zweimal für
  SHA-256; Größe, Änderungsdatum und Attribute werden weiterhin verglichen.
- M2TS-Scan liest in 1-MiB-Blöcken und endet früh, sobald PAT/PMT,
  Videoproben, Auflösung und Framerate vorliegen; sonst wie bisher bis
  64 MiB. Test-ISO: 1284,6 s → 11,1 s bei identischen Analyseergebnissen.
- mkvmerge wird mit `--output-charset UTF-8` aufgerufen.
- Fenstertitel „ER-MKV-Remux“.
- Zeitgesteuerte Nightly-Veröffentlichung entfernt; Release-Läufe werden
  bewusst manuell gestartet, Pull Requests prüfen Build und Tests ohne Release.
- Release-Dokumentation und bekannte Einschränkungen auf den veröffentlichten
  Kandidaten und den noch offenen Abnahmestand synchronisiert.

Nightly-Pre-Releases wurden veröffentlicht; ein Stable-Release steht aus.
