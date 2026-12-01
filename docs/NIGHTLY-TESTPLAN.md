---
title: "ER-MKV-Remux: Nightly- und Stable-Abnahmetestplan"
schema_version: "1.0"
version: "0.5.0"
last_updated: "2026-11-30T23:55:00Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Testplan: Nightly-/Stable-Abnahme mit der vorhandenen Test-ISO

## Voraussetzungen

- Veröffentlichtes Nightly mit erfolgreichem Windows-Workflow; Releaseversion,
  Commit, Run-ID und Laufdatum notieren. Es ist ein Pre-Release, kein Stable.
  Für die Stable-Abnahme muss es die Stable-Vorbereitung enthalten, also nach
  dem Remux-Nightly `…20261130.1918…` gebaut sein; im Paket erkennbar an der
  Checkbox "Vollständige SHA-256-Prüfung (langsam)" und der mkvmerge-Statuszeile.
- Windows x64, ausreichend Speicher und eine rechtmäßig nutzbare, bereits
  entschlüsselte Test-ISO. Ihre Größe und ihren SHA-256-Wert vorab erfassen.
- Schreibberechtigter Ordner `ER-MKV-Remux-Work` **neben** der ISO; neue
  JSON-Berichte dürfen dort angelegt werden. Quelle selbst nicht beschreiben.
  Paket und Zielpfad außerhalb der Quelle wählen. Die Standardanalyse dauert
  bei der vorhandenen ISO über SMB etwa 11 Sekunden; die optionale
  vollständige SHA-256-Prüfung liest die ISO zweimal und dauert etwa
  20 Minuten.
- MKVToolNix regulär mit dem Windows-Installer installieren (nicht portabel),
  damit die automatische Erkennung geprüft wird. Eine eventuell vorhandene
  `%APPDATA%\ER-MKV-Remux\settings.json` vorher umbenennen.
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
   Fenster "ER-MKV-Remux" erscheint ohne .NET-Installation. Nach kurzer Zeit
   zeigt die Statuszeile "mkvmerge v<Version>: <Pfad>" der installierten
   MKVToolNix-Version, ohne dass etwas ausgewählt wurde. Erscheint "mkvmerge
   nicht gefunden" mit dem Link "MKVToolNix herunterladen", den
   Installationspfad und fehlgeschlagene Erkennung notieren und mkvmerge
   über "mkvmerge auswählen" setzen. Nach einem Neustart muss der Pfad
   erhalten bleiben.
3. ISO-Auswahl und Analyse: ISO auswählen, Checkbox "Vollständige
   SHA-256-Prüfung (langsam)" nicht setzen und Analyse starten. Die GUI zeigt
   den aktuellen Schritt; die Analyse endet nach Sekunden bis wenigen Minuten.
   Dauer mit einer Uhr messen und notieren; technisch gemessen wurden bei
   dieser ISO über SMB etwa 11 Sekunden (vorher etwa 21 Minuten).
   Fehler werden nicht als Erfolg dargestellt. Optional einen zweiten Lauf
   mit gesetzter Checkbox durchführen: Dann zeigen beide SHA-256-Läufe Byte-
   und Prozentfortschritt, und der Bericht enthält beide Hashwerte.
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
   Fuer die Stable-Abnahme zusaetzlich einen Durchlauf mit der empfohlenen
   Hauptfilmplaylist `00003.mpls` (01:32:50.231, 12 Kapitel) ausfuehren und
   deren Ergebnis in den Schritten 11-13 mit den
   [Erwartungswerten fuer 00003](#erwartungswerte-hauptfilm-00003mpls)
   pruefen; dafuer rund 33 GB freien Platz auf dem Ziellaufwerk vorsehen.
6. Audio-Auswahl: die englische DTS-HD-MA-Spur mit PID `0x1100` markieren;
   nicht benoetigte Spuren abwaehlen. Auswahl wechselt beim Playlistwechsel
   zurueck und bleibt nicht persistent.
7. Untertitel-Auswahl: den deutschen HDMV-PGS-Stream mit PID `0x1200`
   markieren. Die ausgewaehlten Deskriptoren im GUI-Status/Details pruefen.
8. Zielpfad-Auswahl: Das Feld "Zieldatei" enthaelt bereits den Vorschlag
   `<ISO-Ordner>\<ISO-Name> - 00007.mkv`. Bei Bedarf ueber "Ziel auswaehlen"
   eine neue `.mkv` in einem beschreibbaren Ordner ausserhalb der
   ISO-/BDMV-Quelle festlegen. Bestehende Zieldatei darf nicht
   ueberschrieben werden. Bei zu wenig Speicherplatz (doppelte Kopiergroesse
   plus 256 MiB) muss vor dem Kopieren eine Fehlermeldung erscheinen.
9. Abbruch: "Remux starten" waehlen und waehrend des Kopierens "Abbrechen"
   druecken. Erwartet: Meldung "Remux abgebrochen ...", keine Zieldatei, kein
   temporaerer Ordner `.er-mkv-remux-*` neben dem Ziel und kein laufendes `mkvmerge.exe`
   (Task-Manager). Den Test einmal waehrend der Phase "MKV verlustfrei
   muxen" wiederholen. Schliessen des Fensters waehrend des Remux wird mit
   einem Hinweis verhindert.
10. MKV-Erzeugung: "Remux starten" erneut waehlen und abschliessen lassen.
    Der Fortschrittsbalken zeigt beim Kopieren und Muxen Prozentwerte, die
    Auswahl ist gesperrt, Fehler werden explizit gemeldet. Bei Erfolg
    entsteht die MKV; Scratchdaten werden entfernt.
11. MKVToolNix: `mkvmerge -J <datei.mkv>` und `mkvinfo <datei.mkv>` ausfuehren.
    Erwartet: erkannter Matroska-Container, eine H.264-Videospur, genau eine
    DTS-HD-MA-Audiospur, eine PGS-Untertitelspur und ein Kapitel ab 00:00:00.
    Laufzeit circa 00:11:30.699. Muxerwarnungen sind nicht akzeptabel.
12. VLC: Datei in VLC oeffnen, Video sichtbar abspielen und Bild/Synchronitaet
    pruefen. Audio ausgeben und hoeren; Untertitelspur aktivieren und Anzeige
    pruefen. Erwartet: 1080p-H.264-Bild, englisches DTS-HD-MA-Audio und
    deutscher PGS-Untertitel. Dummy-Ausgabe oder blosses Oeffnen reicht nicht
    als Wiedergabenachweis.
13. MediaInfo: MKV in MediaInfo GUI oder `mediainfo --Full <datei.mkv>`
    untersuchen. Erwartet: Matroska, H.264/AVC 1920x1080 bei 24000/1001 fps,
    DTS-HD Master Audio Englisch 2.0/48 kHz, PGS Deutsch, ein Kapitel und
    Laufzeit circa 11:30.7. Abweichungen notieren; MediaInfo prueft nicht die
    Bitidentitaet der Streams.
14. Quelle: Groesse und Änderungsdatum nach dem Durchlauf erneut
    aufnehmen und mit dem direkt vor Schritt 3 erfassten Wert vergleichen;
    SHA-256 nur, wenn der optionale Hashlauf genutzt wurde.
    Erwartet: gleiche Groesse/Änderungszeit und bei Hashlauf gleicher Hash. Im Analysebericht
    ausserdem `Success=true`, `SourceUnchanged=true`, 111 Referenzen und
    12 eindeutige M2TS-Dateien pruefen.
15. Optional Fehlerpfad: mit einer absichtlich ungueltigen kleinen ISO
    ausserhalb der Testquelle analysieren und ein vorhandenes Ziel angeben.
    Erwartet: explizite Fehlermeldung, keine Ueberschreibung und keine
    Erfolgsmeldung.

Abweichungen mit Version, Commit, Lauf-ID, erwarteten/tatsaechlichen Werten
und Fehlermeldung festhalten; private Pfade und Medien nicht veroeffentlichen.
Ein einzelner Test beweist keine allgemeine Playlistkompatibilitaet,
vollstaendige Streamintegritaet oder Bitidentitaet. Status des Tests getrennt
fuer GUI-Ablauf, Quelle, mkvmerge, VLC und MediaInfo dokumentieren.

## Erwartungswerte Hauptfilm `00003.mpls`

Quelle: Analysebericht der Test-ISO vom 30.11.2026; Herleitung im
[Stable-Readiness-Review](STABLE-READINESS.md#9-hauptfilm-validierung-vorbereiten).

| Merkmal | Erwartung |
| --- | --- |
| Bewertung | `Recommended` |
| Struktur | 1 PlayItem, Clip `00005` (`00005.m2ts`, 16.245.725.184 Bytes) |
| Laufzeit | 01:32:50.231, Toleranz ±2 s |
| Kapitel | 12 |
| Video | H.264/AVC 1920×1080, 24000/1001 fps |
| Audio (Auswahl) | `0x1100` DTS-HD MA **Deutsch**, `0x1101` DTS-HD MA Englisch, `0x1102`–`0x1104` Dolby Digital Englisch |
| Untertitel (Auswahl) | `0x1200` PGS Deutsch, `0x1201` PGS Englisch |
| Platzbedarf Ziel | etwa 32,8 GB (doppelte Clipgröße plus 256 MiB) |

Achtung: Bei `00003.mpls` ist `0x1100` die deutsche Spur, bei `00007.mpls`
die englische. In der MKV müssen genau die gewählten Audio- und
Untertitelspuren, eine Videospur und 12 Kapitel enthalten sein. Für die
Wiedergabe in VLC Anfang, Mitte und Ende ansehen, einmal per Kapitel
springen, Ton hören und Untertitel einblenden. Dauer von Kopieren und Mux
notieren.
