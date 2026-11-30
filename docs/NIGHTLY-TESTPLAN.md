---
title: "ER-MKV-Remux: Testplan erstes Nightly"
schema_version: "1.0"
version: "0.2.0"
last_updated: "2026-11-30T18:48:00Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Testplan: Nightly-Prototyp und vorhandene Test-ISO

## Voraussetzungen

- Veröffentlichtes Nightly mit erfolgreichem Windows-Workflow; Releaseversion,
  Commit, Run-ID und Laufdatum notieren. Es ist ein Pre-Release, kein Stable.
- Windows x64, ausreichend Speicher und eine rechtmäßig nutzbare, bereits
  entschlüsselte Test-ISO. Ihre Größe und ihren SHA-256-Wert vorab erfassen.
- Schreibberechtigter Ordner `ER-MKV-Remux-Work` **neben** der ISO; neue
  JSON-Berichte dürfen dort angelegt werden. Quelle selbst nicht beschreiben.
  Paket und Zielpfad außerhalb der Quelle wählen. Die zwei vollständigen
  ISO-Prüfsummenläufe können bei der vorhandenen ISO mehr als 20 Minuten dauern.
- Separat installierte MKVToolNix-Version mit `mkvmerge.exe` bereitstellen.
  Fuer die Ergebnispruefung VLC und MediaInfo installieren.
- Vorhandenen erfolgreichen Vergleichsbericht bereithalten; keine privaten
  Pfade oder Medien in öffentliche Logs, Issues oder Release-Assets kopieren.

## Durchführung und erwartetes Ergebnis

1. Release-Status: Nightly ist als Pre-Release markiert und hat `latest` nicht
   verändert. ZIP und `.sha256` herunterladen und wie im
   [Release-Prozess](RELEASE.md#paket-und-start) vergleichen. Vollständig
   entpacken und GUI ohne installiertes SDK starten. Version in `VERSION.txt`
   muss Release-Tag und Dateinamen entsprechen.
2. GUI-Start: `ER.MkvRemux.Gui.exe` aus dem entpackten Paket starten. Das
   Fenster "ER-MKV-Remux – Remuxprototyp" erscheint ohne .NET-Installation.
3. ISO-Auswahl und Analyse: ISO auswählen, Analyse starten und bis zum
   Abschluss warten. Beide SHA-256-Läufe zeigen ihren Byte- und
   Prozentfortschritt; Playlist-/M2TS-Analyse zeigt den aktuellen Schritt.
   Fehler werden nicht als Erfolg dargestellt.
4. Tabelle mit dem Vergleichsbericht abgleichen: für die dokumentierte
   Test-ISO 12 Playlists; `00003.mpls` ist `Recommended`, nominal
   01:32:50.231 und hat 12 Kapitel; `00001.mpls` ist `Possible` und hat
   wiederholte Clips; zehn Playlists sind `Unlikely`. Videodaten, Audio und
   Untertitel mit JSON/Referenzbericht vergleichen, unbekannte Frameraten
   duerfen nicht als bekannte Werte erscheinen. Keine Playlist wird
   automatisch gewaehlt; Status, Empfehlung, Caveats und JSON-Daten pruefen.
5. Playlist-Auswahl: fuer den reproduzierbaren kurzen Remuxtest `00007.mpls`
   manuell waehlen. Es ist eine kurze Unlikely-Playlist und kein
   Hauptfilmkandidat. Die Tabelle zeigt 00:11:30.690 und ein Kapitel.
6. Audio-Auswahl: die englische DTS-HD-MA-Spur mit PID `0x1100` markieren;
   nicht benoetigte Spuren abwaehlen. Auswahl wechselt beim Playlistwechsel
   zurueck und bleibt nicht persistent.
7. Untertitel-Auswahl: den deutschen HDMV-PGS-Stream mit PID `0x1200`
   markieren. Die ausgewaehlten Deskriptoren im GUI-Status/Details pruefen.
8. Zielpfad-Auswahl: eine neue `.mkv` in einem beschreibbaren Ordner
   ausserhalb der ISO-/BDMV-Quelle festlegen. Bestehende Zieldatei darf nicht
   ueberschrieben werden. Genuegend Platz fuer temporaere Clipkopien vorsehen.
9. MKV-Erzeugung: MKVToolNix-Pfad waehlen und "Remux starten". Die GUI zeigt
   aktive Verarbeitung, sperrt Auswahl und Schliessen bis zum Ende und meldet
   Fehler explizit. Bei Erfolg entsteht die MKV; Scratchdaten werden entfernt.
10. MKVToolNix: `mkvmerge -J <datei.mkv>` und `mkvinfo <datei.mkv>` ausfuehren.
    Erwartet: erkannter Matroska-Container, eine H.264-Videospur, genau eine
    DTS-HD-MA-Audiospur, eine PGS-Untertitelspur und ein Kapitel ab 00:00:00.
    Laufzeit circa 00:11:30.699. Muxerwarnungen sind nicht akzeptabel.
11. VLC: Datei in VLC oeffnen, Video sichtbar abspielen und Bild/Synchronitaet
    pruefen. Audio ausgeben und hoeren; Untertitelspur aktivieren und Anzeige
    pruefen. Erwartet: 1080p-H.264-Bild, englisches DTS-HD-MA-Audio und
    deutscher PGS-Untertitel. Dummy-Ausgabe oder blosses Oeffnen reicht nicht
    als Wiedergabenachweis.
12. MediaInfo: MKV in MediaInfo GUI oder `mediainfo --Full <datei.mkv>`
    untersuchen. Erwartet: Matroska, H.264/AVC 1920x1080 bei 24000/1001 fps,
    DTS-HD Master Audio Englisch 2.0/48 kHz, PGS Deutsch, ein Kapitel und
    Laufzeit circa 11:30.7. Abweichungen notieren; MediaInfo prueft nicht die
    Bitidentitaet der Streams.
13. Quelle: SHA-256, Groesse und Änderungsdatum nach dem Durchlauf erneut
    aufnehmen und mit dem direkt vor Schritt 3 erfassten Wert vergleichen.
    Erwartet: gleicher Hash und gleiche Groesse/Änderungszeit. Im Analysebericht
    ausserdem `Success=true`, `SourceUnchanged=true`, 111 Referenzen und
    12 eindeutige M2TS-Dateien pruefen.
14. Optional Fehlerpfad: mit einer absichtlich ungueltigen kleinen ISO
    ausserhalb der Testquelle analysieren und ein vorhandenes Ziel angeben.
    Erwartet: explizite Fehlermeldung, keine Ueberschreibung und keine
    Erfolgsmeldung.

Abweichungen mit Version, Commit, Lauf-ID, erwarteten/tatsaechlichen Werten
und Fehlermeldung festhalten; private Pfade und Medien nicht veroeffentlichen.
Ein einzelner Test beweist keine allgemeine Playlistkompatibilitaet,
vollstaendige Streamintegritaet oder Bitidentitaet. Status des Tests getrennt
fuer GUI-Ablauf, Quelle, mkvmerge, VLC und MediaInfo dokumentieren.
