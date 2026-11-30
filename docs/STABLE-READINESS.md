---
title: "ER-MKV-Remux: Stable-Readiness-Review"
schema_version: "1.0"
version: "0.3.0"
last_updated: "2026-11-30T23:55:00Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Stable-Readiness-Review

Stand: 2026-12-01. Grundlage ist das vom Benutzer getestete Remux-Nightly
`v2026.11.1-nightly.20261130.1918.46493753178.1` (Commit `00fef99`) und die
danach umgesetzte Stable-Vorbereitung. Abschnitte 7 bis 10 enthalten das
anschließende historische Absicherungsreview, Abschnitt 11 die damalige
Release-Entscheidung. Die aktuelle Empfehlung steht in Abschnitt 6.

**Veröffentlichungsstand:** Die Stable-Vorbereitung (Erkennung, Abbruch,
Fortschritt, Speicherplatzprüfung, optionaler Hash, schnellere Analyse)
wurde in `3da291e` auf `main` committet und als
[`v2026.11.1-nightly.20261130.2254.46531555807.1`](https://github.com/Eidolf/ER-MKV-Remux/releases/tag/v2026.11.1-nightly.20261130.2254.46531555807.1)
veröffentlicht. Release-Lauf und CI waren erfolgreich; der ZIP-Hash wurde
geprüft und die GUI aus dem Paket gestartet. Der erfolgreiche Benutzertest
ist für das ältere Remux-Nightly dokumentiert; eine vollständige Abnahme des
aktualisierten Pakets ist nicht belegt. Ein Stable-Release gibt es nicht.

## Ausgangslage

Ein Benutzer hat das Nightly mit der vorhandenen Test-ISO über die GUI
erfolgreich getestet: ISO auswählen, Analyse, Playlist-, Audio- und
Untertitelauswahl, mkvmerge auswählen, Remux. Die erzeugte MKV enthielt
Video sowie die ausgewählten Audio- und Untertitelspuren. Damit ist der
Kernnutzen nachgewiesen. Diese Iteration ergänzt keine Hauptfunktionen,
sondern verbessert Benutzbarkeit, Geschwindigkeit und Stabilität.

## 1. mkvmerge: Lizenz und Verteilung

MKVToolNix, also auch `mkvmerge`, steht unter der
[GNU GPL Version 2](https://codeberg.org/mbunkus/mkvtoolnix/src/branch/main/COPYING).
Laut dem [MKVToolNix-README](https://codeberg.org/mbunkus/mkvtoolnix/src/branch/main/README.md)
benötigen alle Programme Qt 6, auch `mkvmerge`. Die geprüfte Windows-Version
104.0 bindet Qt-Core und weitere Bibliotheken wie zlib, Ogg und fmt statisch
ein: `mkvmerge.exe` allein ist 27 MB groß, das portable Gesamtpaket
260 MB.

Eine Weitergabe ist rechtlich möglich. Dazu müssten wir aber für genau
diese Binärdatei den vollständigen korrespondierenden Quelltext
bereitstellen oder schriftlich anbieten, die Lizenztexte (GPLv2, LGPL
für Qt und weitere) mitliefern und bei jedem Sicherheitsupdate von
MKVToolNix oder den eingebundenen Bibliotheken ein neues Paket
veröffentlichen. ER-MKV-Remux startet `mkvmerge` nur als separaten Prozess
und linkt es nicht. Ein Bündel würde das MIT-Paket um fremde GPL-Binärdateien
erweitern, ohne dass der Remux dadurch besser würde.

**Entscheidung:** MKVToolNix wird für Stable **nicht mitgeliefert**.
Stattdessen:

- Beim Start sucht die GUI nacheinander an diesen Orten nach `mkvmerge.exe`:
  1. gespeicherter Pfad
  2. Programmverzeichnis
  3. `PATH`
  4. `%ProgramFiles%\MKVToolNix` bzw. `%ProgramFiles(x86)%\MKVToolNix`
  5. `%LOCALAPPDATA%\Programs\MKVToolNix`
  6. Scoop (`%USERPROFILE%\scoop\apps\mkvtoolnix\current`)
  7. Windows-Uninstall-Einträge mit dem Namen „MKVToolNix…“
- Jeder Fund wird mit `mkvmerge --version` geprüft (Timeout 15 s). Eine
  Datei, die sich nicht als `mkvmerge vX` meldet, wird verworfen.
- Die Statuszeile zeigt Version und Pfad. Fehlt mkvmerge, erscheinen ein
  Hinweis und ein Link zu <https://mkvtoolnix.download/downloads.html#windows>.
  „Remux starten“ bietet dann an, die Downloadseite zu öffnen.
- Ein manuell gewählter Pfad wird geprüft und in
  `%APPDATA%\ER-MKV-Remux\settings.json` gespeichert. Ist die Datei
  beschädigt, startet die GUI trotzdem.

## 2. Analysegeschwindigkeit

Gemessen wurde mit derselben Test-ISO auf dem NAS (24.547.098.624 Bytes,
SMB) und der CLI `analyze iso`.

| Lauf | Dauer | Gelesene Daten |
| --- | --- | --- |
| Vorher (Nightly-Code) | 1284,6 s (21:24,6) | 2 × 24,5 GB SHA-256 + 12 × 64 MiB M2TS |
| Nachher, Standardprüfung | 11,1 s | MPLS/CLPI + 2,2–4,2 MiB je M2TS (bei 8 Dateien), 64 MiB bei 4 Dateien |
| Nachher, `--verify-hash` | 1300,8 s (21:40,8) | wie vorher; siehe [Messung](#messung-mit---verify-hash) |

Gefundene doppelte oder unnötige Arbeit:

- **Zwei vollständige SHA-256-Läufe** vor und nach der Analyse machten über
  99 % der Laufzeit aus. Die Analyse hält die ISO während des ganzen Laufs mit
  `FileShare.Read` geöffnet, Schreibzugriffe anderer Windows- oder
  SMB-Clients werden damit verweigert. Zusätzlich werden Größe,
  Änderungsdatum und Attribute vorher und nachher verglichen. Der Voll-Hash
  ist deshalb nur noch optional („Vollständige SHA-256-Prüfung (langsam)“ in
  der GUI, `--verify-hash` in der CLI). Der Bericht nennt das verwendete
  Verfahren in `IntegrityCheck`. Prozesse direkt auf dem NAS-Host
  unterliegen der SMB-Sperre nicht; für einen kryptografischen Nachweis
  bleibt der Voll-Hash verfügbar.
- **M2TS-Scan bis 64 MiB je Datei**, obwohl die Videoprobe auf 2 MiB
  begrenzt ist. Neu: Sind PAT und alle PMTs gelesen, alle Videoproben voll
  und Auflösung und Framerate bestimmt, endet der Scan sofort
  („Standardprüfung“). Fehlen Eigenschaften, etwa wenn die Framerate nicht
  bestimmbar ist, läuft wie bisher der tiefe Scan bis 64 MiB. Bei der Test-ISO
  war das für 4 von 12 Dateien der Fall.
- **Einzelne 192-Byte-Lesezugriffe** auf den UDF-Stream wurden durch Blöcke
  von etwa 1 MiB ersetzt.
- Die Analyse liest jede eindeutige M2TS-Datei bereits nur einmal. Die
  MPLS-Dateien werden einmal gelesen. Hier gab es keine Mehrfachanalyse.

Den neuen Bericht haben wir feldweise mit dem Bericht vor der Änderung
verglichen. Playlists, Referenzen, Streams, PIDs, Codecs, Auflösungen,
Frameraten, Empfehlungen (`00003.mpls` Recommended, `00001.mpls` Possible,
10 Unlikely), Gründe und Mehrdeutigkeiten sind identisch. Es unterscheiden
sich nur Hashfelder, Scope- und Integritätstext, `BytesScanned`,
`ScanComplete` sowie die Scanhinweise.

Restrisiko des Frühabbruchs: Ein späteres PMT-Update oder Video-PIDs, die
erst nach der Probe als verschlüsselt markiert sind, werden im
Standardpfad nicht gesehen. Die Videometadaten stammen ohnehin nur aus der
2-MiB-Probe. Spuren und Kapitel prüft vor dem Mux zusätzlich `mkvmerge -J`.

## 3. Externe Analysewerkzeuge

| Werkzeug | Nutzen | Genauigkeit | Wartbarkeit/Lizenz | Ergebnis |
| --- | --- | --- | --- | --- |
| `mkvmerge -J` (MKVToolNix) | Liest die gestagte Playlist genauso wie beim Mux: Spuren über `stream_id` (PID), Kapitel, Playlist-Flag, Laufzeit | maßgeblich, weil es derselbe Muxer ist | ohnehin Voraussetzung, GPLv2 extern | **bereits integriert** als Referenz vor und nach dem Mux |
| ffprobe (FFmpeg) | zweite Meinung zu Codecs und Frameraten | gut bei M2TS, Blu-ray-Playlists nur mit libbluray-Build; kann nicht in eine UDF-ISO schauen | zusätzliche große LGPL/GPL-Abhängigkeit mit eigener Update-Pflicht | **nicht integrieren**: ohne Staging der ganzen Clips kein Zugriff auf die ISO |
| MediaInfo | menschenlesbare Prüfung von ISO, M2TS und MKV | gut für Container- und Formatangaben, prüft keine Bitidentität | BSD-2, aber eine weitere Laufzeitabhängigkeit | **nicht integrieren**, als manuelles Abnahmewerkzeug im Testplan |
| mkvinfo / VLC | Strukturprüfung bzw. echte Wiedergabe | Wiedergabe ist der eigentliche Nutzernachweis | extern | nur manuelle Abnahme |

Entscheidung: Keine weitere Referenzanalyse integrieren. Die eigene
Analyse liefert die Auswahlgrundlage (Empfehlung, PIDs, Sprachen) direkt aus
der ISO. `mkvmerge -J` prüft vor dem Mux, ob jede gewählte PID wirklich
existiert und die Kapitelzahl stimmt. Danach prüft es Spurzahlen,
Kapitel und Laufzeit der MKV. Ein zusätzliches Werkzeug brächte nur eine
dritte Meinung auf Kosten von Abhängigkeiten und Pflegeaufwand.

## 4. Stabilitäts- und Benutzbarkeitsänderungen

- Remux abbrechbar („Abbrechen“). Das gilt für das Staging und für den
  laufenden mkvmerge-Prozess. Beim Abbruch wird der mkvmerge-Prozessbaum
  beendet und das temporäre Verzeichnis entfernt; eine Zieldatei entsteht
  nicht.
- Prozentfortschritt beim Staging (nach Bytes) und beim Mux (aus der
  mkvmerge-Ausgabe `Progress: NN%`).
- Speicherplatz wird vor dem Start geprüft. Benötigt werden doppelte
  Staginggröße (Clipkopien plus MKV) zuzüglich 256 MiB Reserve. Das
  funktioniert auch für UNC-Ziele.
- Lässt sich das temporäre Verzeichnis nicht löschen, wird bis zu fünfmal
  erneut versucht. Danach meldet das Backend einen Fortschrittshinweis
  statt eines Fehlers, der das Ergebnis überdecken würde. In der GUI ist
  dieser Hinweis allerdings nicht dauerhaft sichtbar (siehe
  [Abschnitt 8](#8-review-abbruchpfad)).
- Ist das Zielfeld leer, wird nach der Playlistwahl ein Ziel vorgeschlagen:
  `<ISO-Ordner>\<ISO-Name> - <Playlist>.mkv`.
- Der Fenstertitel lautet nur noch „ER-MKV-Remux“.

Validierung mit der Test-ISO, Playlist `00007.mpls` (Clip 905 MB, eine
Audio- und zwei Untertitelspuren, ein Kapitel), mkvmerge 104.0 portable und
Ziel auf der lokalen Festplatte:

| Fall | Ergebnis |
| --- | --- |
| Vollständiger Remux | 51,6 s, MKV 837.249.878 Bytes, mkvmerge-Prüfung bestanden, 43 Prozent-Zwischenstände |
| Abbruch beim Staging (>20 %) | nach 3,6 s beendet, kein Ziel, kein temporäres Verzeichnis |
| Abbruch während mkvmerge (>30 %) | nach 24,8 s beendet, kein Ziel, kein temporäres Verzeichnis, kein mkvmerge-Prozess |
| GUI-Start ohne mkvmerge | Statuszeile „nicht gefunden“ und Downloadlink |
| GUI-Start mit gespeichertem Pfad | „mkvmerge v104.0: <Pfad>“, kein Downloadlink |

Ergänzte automatische Tests:

- Frühabbruch des M2TS-Scans und tiefer Scan bei unvollständigen
  Metadaten
- Speicherbedarf
- Einstellungen: Roundtrip und beschädigte Datei
- Vorrang des konfigurierten Pfads
- Ablehnung einer Datei, die kein mkvmerge ist

## 5. Review

Alle Punkte sind entweder durch einen Lauf oder durch eine konkrete
Codestelle belegt; die Belege stehen in den Abschnitten 7 bis 10.

### Muss vor Stable

1. **Kandidaten nach Review integrieren und das endgültige Paket prüfen.**
   Das Nightly aus `3da291e` ist veröffentlicht. Dieser PR ändert aber den
   Release-Workflow und das Paket-README; nach Integration muss daher ein
   bewusst gestartetes Nightly des endgültigen Stands geprüft werden.
2. **Dieses Nightly durch einen Benutzer gemäß [Testplan](NIGHTLY-TESTPLAN.md)
   in der GUI abnehmen**, einschließlich Abbrechen (Schritt 9) und
   gemessener Analysedauer (Schritt 3). Bisher sind Analysebeschleunigung,
   Abbruch und Fortschritt nur technisch über Backend und CLI gemessen
   und der GUI-Start per UI Automation geprüft. Die Klickstrecke mit den
   neuen Elementen hat noch kein Benutzer bedient.
3. **Erkennung einer regulär installierten MKVToolNix-Version bestätigen**
   (Testplan Schritt 2). Code und Installer-Quelltext sprechen klar für eine
   Erkennung (Abschnitt 7), ein Lauf mit installiertem MKVToolNix fehlt aber.
   Das lässt sich im selben Benutzertest erledigen.
4. **Remux der empfohlenen Hauptfilm-Playlist `00003.mpls` mit sichtbarer
   und hörbarer Wiedergabe protokollieren** (Testplan Schritt 5 und
   Erwartungswerte in Abschnitt 9). Ob der bisherige Benutzertest diese
   Playlist verwendet hat, ist nicht dokumentiert; alle technischen Läufe
   nutzten `00007.mpls`.
5. **Stable aus genau dem abgenommenen Code starten.** Der Workflow baut
   immer den aktuellen Stand von `main` (Abschnitt 10). Zwischen
   abgenommenem Nightly und Stable-Start sind nur reine Doku-Commits
   außerhalb des Pakets    zulässig (etwa das Protokoll der Abnahme); vor dem Start alle geänderten
   Dateien mit `git diff --name-only <Nightly-Tag> origin/main` prüfen.
   Insbesondere müssen auch Paket-README, Lizenzen, Assets, Build- und
   Workflowdateien unverändert sein.
   Jede andere Änderung erfordert ein neues Nightly und eine neue Abnahme.

### Sollte vor Stable

1. **Zweite, strukturell andere Disc** (mehrere Clips pro Playlist, andere
   Sprache/Codecs oder BDMV-Ordner). Derzeit ist keine zweite Disc
   verfügbar. Ist das bis zum Stable so, die Validierung auf eine Disc in den
   Stable-Release-Notes ausdrücklich nennen. Der feste Notes-Text in
   `release.yml` nennt nun die eine Test-ISO.
2. MediaInfo-Abnahme der Hauptfilm-MKV gemäß Testplan Schritt 13.
3. Ein vollständiger Remux auf ein NAS-/UNC-Ziel. Speicherplatzprüfung und
   Staging über SMB sind bisher nur über die Codepfade abgedeckt, die
   Messungen schrieben auf eine lokale Festplatte.
4. **Hinweis auf zurückgebliebene Zwischenordner dokumentieren.** Die GUI
   meldet nach einem Abbruch immer „Temporäre Dateien wurden entfernt“, auch
   wenn das Löschen gescheitert ist (Abschnitt 8). Die Anleitung zum
   manuellen Entfernen von `.er-mkv-remux-*` steht jetzt in README und
   Paket-README; eine Codekorrektur ist nach Stable möglich.

### Kann nach Stable erfolgen

- GUI-Statusmeldung nach Abbruch bzw. Abschluss vom tatsächlichen Ergebnis
  von `DeleteScratch` abhängig machen (Abschnitt 8).
- Zurückgebliebene `.er-mkv-remux-*`-Ordner nach einem Absturz beim
  nächsten Start erkennen bzw. melden (Abschnitt 8).
- Leeren Analysebericht nach hartem Prozessende vermeiden (Abschnitt 8).
- mkvmerge-Erkennung erneut auslösen können, ohne die App neu zu starten,
  und die Startsuche nicht nach einer manuellen Auswahl überschreiben
  (Abschnitt 7).
- ISO über Windows bereitstellen oder BDMV-Clips direkt an mkvmerge
  übergeben, um die Staging-Kopie und den doppelten Platzbedarf zu
  vermeiden. Der Remux der Hauptfilmplaylist kopiert zuerst 16,2 GB.
- Vorauswahl von Spuren nach Sprache, gespeicherte Spurprofile.
- Unterstützung alternativer Winkel und Playlists mit wechselnden PIDs.
- Formatbewusster Bitvergleich der Elementarströme.
- Codesignatur des Pakets.
- Optionale H.265-VUI-Framerate.
- Theme gemäß ER-DesignSystem.

### Bekannte Einschränkungen (für Release Notes)

- Keine Entschlüsselung, kein Transcoding; mkvmerge muss separat
  installiert sein.
- Nicht unterstützt: alternative Winkel, Stillstände/Zufallswiedergabe,
  ausgewählte Spuren mit wechselnder PID.
- mkvmerge-Warnungen (Exitcode 1) brechen den Remux ab
  (`MkvMergeRemuxer.RunAsync`: jeder Exitcode ungleich 0 ist ein Fehler).
  Das ist bewusst streng; ob reale Discs dadurch abgelehnt werden, zeigt
  erst der Hauptfilm- bzw. Zweitdisc-Test.
- Platzbedarf am Ziel: doppelte Größe der Clips plus 256 MiB.
- Validiert ist bisher eine Disc.
- Paket nicht signiert.

### Bekannte technische Schulden

- `MainForm` bündelt UI-Aufbau und Ablaufsteuerung in einer Datei. Für den
  jetzigen Umfang ist das vertretbar; vor größeren GUI-Erweiterungen sollte
  das aufgeteilt werden.
- Die CLI kann nur analysieren, nicht remuxen.
- Der vorbereitete Vertrag `IMkvRemuxer` wird nicht verwendet; die GUI ruft
  `MkvMergeRemuxer` direkt auf.
- Die Tests nutzen ein eigenes Assert-Programm statt eines Test-Frameworks.
  Für Abbruch, Prozessbeendigung und GUI gibt es keine automatisierten
  Tests; sie wurden manuell bzw. per Integrationslauf geprüft.
- Die Infrastruktur zielt auf `net10.0`, nutzt für Registry und
  Speicherplatz aber Windows-APIs (abgesichert über
  `OperatingSystem.IsWindows()` bzw. Fallback).

## 6. Empfehlung

**Fast Stable.**

Der Kernnutzen ist durch einen echten Benutzertest belegt. Die
Analyse ist im Standardpfad rund 115-mal schneller, ohne dass sich die
Ergebnisse ändern. Die ergänzten Bedienelemente (Abbruch, Fortschritt,
mkvmerge-Erkennung, Speicherplatzprüfung) wurden technisch geprüft; die
GUI-Abnahme dieser Elemente am echten Medium ist nicht dokumentiert.
Das Absicherungsreview beschreibt auch eine belegte Einschränkung: Nach
fehlgeschlagener Bereinigung kann die GUI trotzdem behaupten, temporäre
Dateien seien entfernt worden. Der manuelle Umgang mit Resten ist
dokumentiert; eine Korrektur ist nicht Teil dieser Iteration.

Gegen „Stable bereit“ sprechen fehlende Nachweise: Die Abnahme des
aktualisierten Pakets, die Erkennung einer regulären Installation und die
sichtbare/hörbare Hauptfilmwiedergabe sind nicht protokolliert. Der PR und
das endgültige Paket müssen ebenfalls geprüft werden. Der frühere
Benutzertest belegt den Kernnutzen, nicht diese Einzelprüfungen.

## 7. Review: mkvmerge-Erkennung

Geprüft wurden `MkvMergeLocator.cs`, `UserSettings` und die Aufrufe in
`MainForm.cs`. Für den Abgleich diente das Installer-Skript
[`mkvtoolnix.nsi`](https://codeberg.org/mbunkus/mkvtoolnix/src/branch/main/packaging/windows/installer/mkvtoolnix.nsi)
von MKVToolNix 104.0.

**Ablauf:** Die GUI lädt die Einstellungen beim Erzeugen des Fensters
(`MainForm.cs:35`). Sie sucht einmal im `Shown`-Ereignis (`MainForm.cs:126`).
`CandidatePaths` sammelt die Kandidaten in der Reihenfolge aus Abschnitt 1. Es
behält nur absolute, existierende Pfade und entfernt Duplikate. `FindAsync`
prüft jeden Kandidaten mit `--version` und Timeout 15 s. Fehler (IO,
ungültige Ausgabe, fehlende Rechte, Win32, Timeout) führen zum nächsten
Kandidaten. Nur eine manuelle Auswahl wird gespeichert (`MainForm.cs:136`).
`UserSettings.Save` schreibt atomar über eine `.tmp`-Datei. `Load` liefert
bei fehlender oder beschädigter Datei leere Einstellungen.

**Der offizielle Installer schreibt laut `mkvtoolnix.nsi` diese Werte:**

- Installationsordner: 64-Bit-Installer `$PROGRAMFILES64\MKVToolNix`,
  32-Bit-Installer `$PROGRAMFILES\MKVToolNix`.
- Deinstallationseintrag unter `HKLM\…\Uninstall\MKVToolNix` mit
  - `DisplayName` „MKVToolNix (64-bit)“ bzw. „MKVToolNix (32-bit)“,
  - `DisplayIcon` `$INSTDIR\mkvtoolnix-gui.exe`,
  - `UninstallString` `$INSTDIR\uninst.exe`,
  - **kein** `InstallLocation`.
- Keine Änderung an `PATH`.

Ein Lauf gegen die gebaute Bibliothek bestätigt, dass `ExecutableDirectory`
diese Werte richtig auswertet. Getestet wurden auch Pfade mit Leerzeichen,
mit Anführungszeichen und Argument sowie mit Icon-Index `,0`. Ein nicht
mehr existierender gespeicherter Pfad wird verworfen, die übrigen Kandidaten
werden weiter geprüft. Der GUI-Prozess ist x64, `ProgramFiles` ergibt dort
`C:\Program Files`.

| Installation | Erkannt? | Grundlage |
| --- | --- | --- |
| Offizieller 64-Bit-Installer, Standardordner | ja | `%ProgramFiles%\MKVToolNix` und Uninstall-Eintrag |
| Offizieller Installer, eigener Zielordner | ja | `DisplayIcon`/`UninstallString` im Uninstall-Eintrag |
| Offizieller 32-Bit-Installer auf 64-Bit-Windows | ja | `%ProgramFiles(x86)%\MKVToolNix` und `WOW6432Node` |
| Scoop (`mkvtoolnix`) | ja | `%USERPROFILE%\scoop\apps\mkvtoolnix\current` |
| mkvmerge im `PATH` | ja | `PATH`-Einträge |
| `mkvmerge.exe` neben `ER.MkvRemux.Gui.exe` | ja | Programmverzeichnis |
| winget/Chocolatey | nicht geprüft | Erkennung nur, wenn das Paket den offiziellen Installer ausführt oder `PATH` setzt |
| Portable Version in beliebigem Ordner | **nein** | nur über „mkvmerge auswählen“, danach gespeichert |
| Scoop mit abweichendem `SCOOP`-Ordner bzw. globaler Scoop-Installation | **nein** | nur `%USERPROFILE%\scoop` wird geprüft |

Ein Live-Test mit installiertem MKVToolNix fehlt. Auf dem
Entwicklungsrechner gab es nur die portable Version (Muss-Punkt 3).

**Restrisiken, aus dem Code belegt, nicht beobachtet:**

- Die Suche läuft nur beim Start. Wird MKVToolNix bei geöffneter App
  installiert, hilft nur „mkvmerge auswählen“ oder ein Neustart.
- Endet die Startsuche erst nach einer manuellen Auswahl, überschreibt
  `DetectMkvMergeAsync` die Anzeige mit ihrem Ergebnis, auch mit „nicht
  gefunden“. Der gespeicherte Pfad bleibt erhalten und gilt ab dem nächsten
  Start. Das setzt voraus, dass die Suche länger dauert als die Auswahl,
  etwa bei einem hängenden Kandidaten mit 15-s-Timeout.
- Ein gespeicherter, inzwischen ungültiger Pfad bleibt in `settings.json`
  stehen. Er ist harmlos, weil die Suche dann auf die übrigen Kandidaten
  zurückfällt.

## 8. Review: Abbruchpfad

Geprüft wurden `MkvMergeRemuxer.RemuxAsync`, `StageClips`, `Stage`, `RunAsync`
und `DeleteScratch` sowie die Abbruch- und Schließlogik in `MainForm.cs`.

**Ablauf:**

- Das Zwischenverzeichnis `.er-mkv-remux-<GUID>` liegt neben dem Ziel
  (`MkvMergeRemuxer.cs:54`). Alles danach läuft in `try/finally` mit
  `DeleteScratch` (Zeile 130).
- **Staging:** `Stage` prüft den Token nach jedem gelesenen 4-MiB-Block
  (Zeile 280). Ein- und Ausgabestream werden per `using` geschlossen, bevor
  `finally` löscht.
- **mkvmerge** (Identifikation, Mux, Prüfung): `RunAsync` wartet mit Token.
  Bei Abbruch wird der Prozessbaum beendet (Zeile 360). Danach wird auf das
  Prozessende gewartet und erst dann weitergeworfen. Es läuft also kein
  mkvmerge mehr, während `DeleteScratch` löscht.
- **Ziel:** Die MKV entsteht als `output.mkv` im Zwischenverzeichnis. Nach
  der Prüfung folgt ein letzter Tokencheck (Zeile 125), dann `File.Move` ohne
  Überschreiben (Zeile 126). Das Zwischenverzeichnis liegt auf demselben
  Datenträger wie das Ziel, dadurch ist das Verschieben eine Umbenennung.
  Eine halbfertige Zieldatei kann nicht entstehen.
- **GUI:** Während des Remux verhindert `FormClosing` (`MainForm.cs:242`) das
  Schließen. „Abbrechen“ setzt nur den Token.

Gemessen (Abschnitt 4): Abbruch beim Staging nach 3,6 s und beim Mux nach
24,8 s, jeweils ohne Ziel, Zwischenordner oder mkvmerge-Prozess.

**Race Conditions:**

- **Abbruch zwischen Tokencheck und `File.Move`:** Der Abbruch wird
  übergangen, die Zieldatei entsteht vollständig und geprüft. Die GUI meldet
  „Remux abgeschlossen“ (`MainForm.cs:219`). Das Ergebnis ist konsistent;
  keine Dateileiche.
- Sonst ist keine Race belegt. Abbruch und Prozessende sind über
  `WaitForExitAsync` nach `Kill` geordnet.

**Szenarien mit zurückbleibenden Dateien:**

1. **Zwischenordner lässt sich auch nach fünf Versuchen nicht löschen**,
   etwa weil ein Virenscanner oder Indexer eine Datei offen hält. Das
   Backend meldet das nur als Fortschrittshinweis (Zeile 145). Die GUI
   verwirft Fortschrittsmeldungen nach einem Abbruch (`MainForm.cs:201`).
   Bei Erfolg überschreibt sie den Hinweis sofort mit „Remux abgeschlossen“.
   Nach einem Abbruch meldet sie fest „Temporäre Dateien wurden entfernt“
   (`MainForm.cs:224`). Der Benutzer erfährt also nichts von dem Rest. Bei
   einem Hauptfilm kann der Ordner bis zu 2 × 16,2 GB groß sein.
2. **Hartes Prozessende der App** (Absturz, Task-Manager, Abmelden): `finally`
   läuft nicht. Zurück bleibt `.er-mkv-remux-<GUID>` mit den Clipkopien und
   gegebenenfalls einer unfertigen `output.mkv`. Die Zieldatei entsteht
   nicht.
3. **Hartes Prozessende während der Analyse:** Der Bericht
   `analyse-<GUID>.json` wird schon zu Beginn angelegt
   (`IsoSourceAnalyzer.cs:27–28`) und erst am Ende geschrieben. Im
   Work-Ordner der Test-ISO liegt ein solcher 0-Byte-Bericht
   (`analyse-cc624ce5….json`, 30.11.2026 22:28), vermutlich aus einem
   abgebrochenen Messlauf.

**Szenarien mit laufenden Prozessen:**

- Bei hartem Prozessende der App beendet Windows den mkvmerge-Kindprozess
  nicht automatisch; es gibt kein Job-Objekt. mkvmerge kann dann im
  Zwischenordner zu Ende schreiben und sich selbst beenden. Belegt ist das
  nur aus dem Code, beobachtet wurde es nicht.
- Kann `Kill` den Prozessbaum nicht beenden (`Win32Exception`, etwa bei
  fehlenden Rechten), wird nur `InvalidOperationException` abgefangen. Die
  GUI zeigt dann einen Remuxfehler. Der Prozess könnte weiterlaufen, und
  `DeleteScratch` scheitert an offenen Dateien. Bei einem selbst gestarteten
  Kindprozess ist das praktisch nicht zu erwarten.

Ergebnis: Kein Muss-Punkt. Fall 1 ist als Sollte-Punkt (Dokumentation)
und als Kann-Punkt (Code) eingeordnet, die Fälle 2 und 3 als Kann-Punkte.

## 9. Hauptfilm-Validierung vorbereiten

**Ist der Testplan ausreichend?** Für den Ablauf ja. Schritt 5 verlangt einen
zusätzlichen Durchlauf mit `00003.mpls`, nennt aber für die Schritte 11 bis 13
nur die Erwartungswerte von `00007.mpls`. Die Erwartungswerte für `00003.mpls`
stehen jetzt im [Testplan](NIGHTLY-TESTPLAN.md#erwartungswerte-hauptfilm-00003mpls).
Sie stammen aus dem Analysebericht `analyse-0fc68ed8….json` vom 30.11.2026:

| Merkmal | Erwartung `00003.mpls` |
| --- | --- |
| Bewertung | `Recommended`, einzige Empfehlung der Disc |
| Struktur | 1 PlayItem, Clip `00005`, keine Winkel, normale Wiedergabe |
| Laufzeit | nominal 01:32:50.231 (5570,231 s); Prüftoleranz ±2 s |
| Kapitel | 12 |
| Quelle | `\BDMV\STREAM\00005.m2ts`, 16.245.725.184 Bytes |
| Video | H.264/AVC 1920×1080, 24000/1001 fps, PID `0x1011` |
| Audio | `0x1100` DTS-HD MA Deutsch; `0x1101` DTS-HD MA Englisch; `0x1102`, `0x1103`, `0x1104` Dolby Digital Englisch; alle als Stereo/48 kHz deklariert |
| Untertitel | `0x1200` PGS Deutsch, `0x1201` PGS Englisch |
| Platzbedarf | 2 × 16.245.725.184 + 256 MiB ≈ 32,8 GB (30,5 GiB) |

Hinweis: Bei `00003.mpls` ist PID `0x1100` die **deutsche** DTS-HD-MA-Spur,
bei `00007.mpls` die englische. Die Audio-Angaben „Stereo“ stammen aus den
MPLS-Deskriptoren; tatsächliche Kanalzahlen zeigt erst MediaInfo.

**Ist `00003.mpls` vollständig dokumentiert?** Struktur, Laufzeit, Kapitel,
Spuren und PIDs sind in HANDOFF und Analysebericht belegt. Es fehlen:

- ein Remux dieser Playlist (weder technisch noch nachweislich durch den
  Benutzer),
- `mkvmerge -J`/`mkvinfo` der Hauptfilm-MKV (Spuren, 12 Kapitel, Laufzeit),
- sichtbare und hörbare Wiedergabe (mindestens Anfang, Mitte und Ende sowie
  ein Kapitelsprung) mit Bild-Ton-Synchronität und Untertitelanzeige,
- eine MediaInfo-Abnahme,
- die gemessene Dauer von Staging und Mux für die Hauptfilmgröße,
- Größe und Änderungsdatum der ISO vor und nach dem Remux.

Für die spätere Stable-Abnahme genügt ein Durchlauf von Testplan Schritt 5
mit `00003.mpls`: eine deutsche oder englische DTS-HD-MA-Spur und ein
PGS-Untertitel, danach die Schritte 10 bis 14. Neue Testinfrastruktur ist
dafür nicht nötig.

## 10. Release-Review

Historische Prüfung vom 30.11.2026; der Zeitplan wird mit diesem PR
entfernt und der Notes-Text ergänzt. Der veröffentlichte Workflow auf
`main` bleibt bis zum Merge unverändert.

Geprüft wurden `.github/workflows/release.yml`, `.github/workflows/ci.yml`,
`scripts/release_version.py` und `scripts/build-release.ps1` sowie der
Stand auf GitHub (Releases-API und Actions-Läufe am 30.11.2026).

| Regel | Beleg | Ergebnis |
| --- | --- | --- |
| Stable-Tags sind einzige Versionsquelle | `release_version.py`: `candidate()` wertet nur Tags aus, die vollständig `v(YYYY).(M).(PATCH)` entsprechen; Nightly-Tags mit Suffix fallen heraus | bestätigt |
| Nightly erhöht keine Stable-Version | Nightly = nächster Kandidat + `-nightly.<UTC>.<RunId>.<Versuch>`; es wird kein Stable-Tag erzeugt. Drei Nightlies tragen alle `2026.11.1` | bestätigt |
| `latest` nur für Stable | `release.yml`: Nightly `--prerelease --latest=false`, Stable `--latest=true`; GitHub meldet kein `latest` (404), alle Releases sind Pre-Releases | bestätigt |
| Nur `main`, serialisiert | erster Schritt prüft `refs/heads/main`; `concurrency` ohne Abbruch | bestätigt |
| Basis vor dem Tag erneut prüfen | erneuter `release_version.py --type stable` nach `git fetch --tags`, Abbruch bei Abweichung | bestätigt |
| Release nur nach Build und Tests | `build-release.ps1` baut, führt Anwendungs- und Versionstests aus und veröffentlicht erst danach | bestätigt |
| CI | `ci.yml` bei Push auf `main` und PR: Build, Anwendungstests, Versionstests; letzter Lauf (`49a2315`) erfolgreich | bestätigt |

Anmerkungen ohne Blockerwirkung:

- Der Stable-Lauf baut den aktuellen Stand von `main` und prüft nicht, ob
  dieser Commit als Nightly abgenommen wurde. Das ist eine Prozessregel
  (Muss-Punkt 5).
- Der damalige Notes-Text in `release.yml` galt für Nightly und Stable.
  Er nannte weder den Validierungsumfang (eine Disc) noch den Abbruch bei
  mkvmerge-Warnungen; der angepasste Text ergänzt beides.
  `--generate-notes` ergänzt die Commit-Liste.
- Beginnt ein neuer UTC-Monat, heißt der erste Stable `2026.12.1`. Das ist
  regelkonform, weicht aber von den bisherigen Nightly-Namen `2026.11.1-…`
  ab.
- Der damalige Zeitplan erzeugte Nightlies auch ohne neue Commits. Nach
  Integration dieses PRs werden Releases nur bewusst manuell gestartet.

## 11. Release-Entscheidung 2026-11-30

Historische Entscheidung; das darin geforderte Nightly wurde inzwischen
veröffentlicht. Die aktuelle Entscheidung steht in Abschnitt 6.

**Entscheidung: A) Nightly veröffentlichen. Kein Stable.**

Belege:

- Build (Release) und alle Anwendungs- und Versionstests bestehen lokal
  (Abschnitt „Prüfung vor dem Commit“ unten).
- Der Code der Stable-Vorbereitung ist von keinem Benutzer bedient worden.
  Die Stable-Abnahme (Muss-Punkte 2 bis 4) setzt ein Nightly genau dieses
  Codes voraus; ohne Nightly ist sie nicht durchführbar.
- Ein Stable ohne diese Abnahme würde ungeprüfte Bedienelemente
  (Erkennung, Abbruch, Fortschritt, Speicherplatzprüfung) als Stable
  ausliefern und die eigene Regel aus [RELEASE](RELEASE.md#stable-abnahme)
  verletzen.
- Option C („zuerst validieren“) ist ohne Nightly nicht umsetzbar, weil die
  Validierung mit dem Paket durch einen Benutzer erfolgen muss. Das Nightly
  ist der Validierungsschritt.

Version: Der Workflow vergibt `<Kandidat>-nightly.<UTC-Datum>.<UTC-Zeit>.<RunId>.<Versuch>`.
Ohne Stable-Tag ist der Kandidat im November `2026.11.1`, ab dem
1. Dezember (UTC) `2026.12.1`. Danach folgt die Benutzerprüfung gemäß
[Testplan](NIGHTLY-TESTPLAN.md); bei Erfolg Stable aus demselben Code
(Muss-Punkt 5).

### Prüfung vor dem Commit

Windows, .NET SDK 10.0.404, Konfiguration Release:
`dotnet build -c Release` ohne Fehler,
`dotnet run -c Release --no-build --project tests/ER.MkvRemux.Tests` und die
Versionstests unter `tests/` bestanden. Zusätzlich lief
`scripts/build-release.ps1` vollständig durch: ZIP mit 284 Dateien, keine
PDB-Dateien, `VERSION.txt` und Informationsversion korrekt, Paket-README mit
Hinweis auf `.er-mkv-remux-*`; die GUI startete aus dem entpackten Paket mit
dem Fenstertitel „ER-MKV-Remux“. Im Repository gibt es keine
`TODO`-, `FIXME`- oder Platzhaltermarker.

## Messung mit `--verify-hash`

Ein CLI-Lauf mit `analyze iso <Test-ISO> --verify-hash` dauerte 1300,8 s
(Exitcode 0). Der Bericht meldet `Success=true`, `SourceUnchanged=true` und
`IntegrityCheck` „Vollständig: zusätzlich je ein SHA-256-Lauf über die
gesamte ISO vor und nach der Analyse.“ Beide Hashwerte entsprechen dem früher
dokumentierten Wert
`F953B59C24327FA32EC71EC5B584D2F4F4AC811EFE62C54C12E999CC278098BF`.
Der optionale Pfad funktioniert also unverändert. Er kostet fast die gesamte
Laufzeit des alten Standardpfads, deshalb ist er nicht mehr Standard.
