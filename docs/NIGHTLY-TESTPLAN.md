---
title: "ER-MKV-Remux: Testplan erstes Nightly"
schema_version: "1.0"
version: "0.1.0"
last_updated: "2026-11-29T23:35:00Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Testplan: erstes Nightly und vorhandene Test-ISO

## Voraussetzungen

- Veröffentlichtes Nightly mit erfolgreichem Windows-Workflow; Version, Commit,
  Run-ID und Laufdatum notieren. Es ist kein Stable-Release.
- Windows x64, ausreichend Speicher und eine rechtmäßig nutzbare, bereits
  entschlüsselte Test-ISO. Ihre Größe und ihren SHA-256-Wert vorab erfassen.
- Schreibberechtigter Ordner `ER-MKV-Remux-Work` **neben** der ISO; neue
  JSON-Berichte dürfen dort angelegt werden. Quelle selbst nicht beschreiben.
  Paket und Zielpfad außerhalb der Quelle wählen. Die zwei vollständigen
  ISO-Prüfsummenläufe können bei der vorhandenen ISO mehr als 20 Minuten dauern.
- Vorhandenen erfolgreichen Vergleichsbericht bereithalten; keine privaten
  Pfade oder Medien in öffentliche Logs, Issues oder Release-Assets kopieren.

## Durchführung und erwartetes Ergebnis

1. Release-Status: Nightly ist als Pre-Release markiert und hat `latest` nicht
   verändert. ZIP und `.sha256` herunterladen und wie im
   [Release-Prozess](RELEASE.md#paket-und-start) vergleichen. Vollständig
   entpacken und GUI ohne installiertes SDK starten. Version in `VERSION.txt`
   muss Release-Tag und Dateinamen entsprechen.
2. GUI: ISO auswählen, Analyse starten und bis zum Abschluss warten. Das
   Fenster bleibt bedienbar; der Status darf einen Fehler nicht als Erfolg
   ausgeben. Es wird kein Titel automatisch ausgewählt.
3. Tabelle mit dem Vergleichsbericht abgleichen: für die dokumentierte
   Test-ISO 12 Playlists; `00003.mpls` ist `Recommended`, nominal
   01:32:50.231 und hat 12 Kapitel; `00001.mpls` ist `Possible` und hat
   wiederholte Clips; zehn Playlists sind `Unlikely`. Videodaten, Audio und
   Untertitel mit JSON/Referenzbericht vergleichen, unbekannte Frameraten
   dürfen nicht als bekannte Werte erscheinen.
4. Beide genannten Playlists nacheinander auswählen. Begründungen,
   Mehrdeutigkeiten und Caveats prüfen; die vollständigen JSON-Daten und
   etwaige Fehler müssen sichtbar sein. Audio- und Untertitel-Deskriptoren
   anklicken, Auswahlzustand prüfen und beim Playlistwechsel den dokumentierten
   Reset überprüfen. Auswahl ist keine Garantie für durchgehende Spuren.
5. Zieldatei außerhalb der Quelle wählen. Remux-Platzhalter betätigen:
   Erklärung erscheint, keine MKV-Datei wird angelegt.
6. Neuen JSON-Bericht prüfen: `Success=true`, keine MPLS-/M2TS-Fehler,
   `SourceUnchanged=true`, gleiche SHA-256-Werte und Metadaten vor/nach der
   Analyse. Für die dokumentierte ISO werden 111 Referenzen und 12 eindeutige
   M2TS-Dateien erwartet. Den separat erfassten ISO-Hash nach dem Lauf erneut
   prüfen und mit dem Ausgangswert vergleichen.
7. Mit einer absichtlich ungültigen kleinen ISO **außerhalb** der Testquelle
   den Fehlerpfad prüfen: kein Erfolg vortäuschen, Fehler und Bericht anzeigen.

Abweichungen mit Version, Lauf-ID, erwarteten/tatsächlichen Werten und
Fehlermeldung festhalten; Pfade und sensible Daten vor Weitergabe entfernen.
Weder Wiedergabefähigkeit noch Streamintegrität, Remux oder Kopierschutzstatus
werden durch diesen Test nachgewiesen. Ein BDMV-Verzeichnis ohne
Prüfsummenvergleich separat anhand eigener Vorher-/Nachher-Hashes prüfen.
