---
title: "ER-MKV-Remux: Übergabe Linux zu Windows"
schema_version: "1.0"
version: "0.12.0"
last_updated: "2026-12-01T01:26:28Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Übergabe Linux zu Windows

## README-Neuordnung

Der vollständige [vorherige README-Stand](https://github.com/Eidolf/ER-MKV-Remux/blob/d582d6532e440a92caa02a24571fed0f558372d8/README.md)
ist historisch und bleibt für den Informationsabgleich erhalten. Die
folgenden Zuordnungen betreffen seine ursprünglichen Abschnitte und
Themenblöcke; aktuelle Bedienung steht in [Bedienung und Entwicklung](docs/BENUTZUNG.md).

| Ursprünglicher Abschnitt / Themenblock | Entscheidung und Begründung | Fachquelle |
| --- | --- | --- |
| Einleitung: Ziel und Funktionsbeschreibung | Kurz in der README belassen: vermittelt den Produktnutzen. | README |
| Einleitung: Benutzerabnahme, Stable-Bewertung und Nightly | Durch Status und Links ersetzen: historische Abnahme und Freigabe sind keine Einstiegsschritte. | [Stable-Vorbereitung](#stable-vorbereitung-2026-11-30), [Release](docs/RELEASE.md) |
| Funktionsstand: GUI und Releaseablauf | GUI kurz belassen; Releasehistorie und CI auslagern, weil sie den Einstieg überfrachten. | [Release](docs/RELEASE.md), [Changelog](CHANGELOG.md) |
| Funktionsstand: CLI, ISO-Bericht, Integrität und Prüfungsfortschritt | Kernunterschied und Schreib-/Integritätsgrenzen kurz belassen; Bedienungsdetails auslagern. | [Bedienung](docs/BENUTZUNG.md#cli-und-lokaler-build), [Architektur](docs/arc42/README.md) |
| Funktionsstand: Benchmark | Nur Link: Messwerte und Vergleichsbedingungen sind ein Nachweis, keine Produktanleitung. | [Analysegeschwindigkeit](docs/STABLE-READINESS.md#2-analysegeschwindigkeit) |
| Funktionsstand: MPLS-/M2TS-Parser, Grenzwerte und Fehler | Fähigkeiten und wesentliche Grenzen zusammenfassen; Parsermechanik auslagern. | [Architektur](docs/arc42/README.md#3-lösungsstrategie-und-bausteine) |
| Funktionsstand: Kandidatenauswertung und Empfehlungen | Manuelle Auswahl kurz belassen; Regeln, Schwellen und Testdisc-Ergebnisse auslagern. | [Kandidaten](#kandidaten-vorsortierung), [Empfehlungen](#hauptfilm-empfehlungen) |
| Funktionsstand: M2TS- und Remux-Testläufe | Durch Links ersetzen: konkrete Ergebnisse und Abnahmen gehören in Berichte. | [M2TS-Validierung](#m2ts-validierung-mit-der-test-iso), [Remuxiteration](#remuxiteration-2026-11-30), [Testplan](docs/NIGHTLY-TESTPLAN.md) |
| Funktionsstand: Remux, Einschränkungen und mkvmerge | Für sichere Nutzung kurz belassen; Suchreihenfolge und Prüfdetails auslagern. | [Bedienung](docs/BENUTZUNG.md#gui-remux), [Lizenzentscheidung](docs/STABLE-READINESS.md#1-mkvmerge-lizenz-und-verteilung) |
| Funktionsstand: Befehle und isolierter PowerShell-Build | Kürzesten Einstieg belassen, vollständige Befehle und das unveränderte Beispiel auslagern: Entwickleranleitung statt Produktübersicht. | [Bedienung](docs/BENUTZUNG.md#isolierter-build-und-iso-lauf) |
| Funktionsstand: GUI-Ablauf, Platzbedarf, Abbruch und Restdateien | Ablauf und wichtige Sicherheitshinweise belassen; ausführliche Bedienung auslagern. | [Bedienung](docs/BENUTZUNG.md#gui-remux), [Abbruchreview](docs/STABLE-READINESS.md#8-review-abbruchpfad) |
| Funktionsstand: Laufzeitvoraussetzungen und JSON-Ansicht | Voraussetzungen und Ergebniszugriff knapp belassen; technische Einzelheiten auslagern. | [Bedienung](docs/BENUTZUNG.md), [Architektur](docs/arc42/README.md) |
| Grenzen und offene Validierung | Nutzerrelevante Grenzen kurz belassen; offene Nachweise und Maßnahmen verlinken. | [Stable-Readiness](docs/STABLE-READINESS.md), [Testplan](docs/NIGHTLY-TESTPLAN.md) |
| Projektstatus und Lizenz | Aktuellen Status und MIT-Lizenz belassen; Veröffentlichungshistorie und Assetdetails auslagern. | [Release](docs/RELEASE.md), [historischer README-Stand](https://github.com/Eidolf/ER-MKV-Remux/blob/d582d6532e440a92caa02a24571fed0f558372d8/README.md) |

## Stable-Vorbereitung 2026-11-30

Ein echter Benutzer hat das Remux-Nightly erfolgreich in der GUI getestet:
ISO auswählen, analysieren, Playlist, Audio und Untertitel wählen,
mkvmerge wählen, Remux starten. Die erzeugte MKV enthielt Video sowie die
gewählten Audio- und Untertitelspuren. Welche Playlist verwendet wurde, ist
nicht dokumentiert.

Diese Iteration hat keine Hauptfunktionen ergänzt, sondern Benutzbarkeit,
Geschwindigkeit und Stabilität verbessert. Vollständige Begründungen,
Lizenzprüfung, Werkzeugbewertung und Muss-/Sollte-/Kann-Liste stehen in
[STABLE-READINESS](docs/STABLE-READINESS.md). Kurzfassung:

- **mkvmerge:** MKVToolNix (GPLv2, statisch gebundenes Qt 6) wird nicht
  mitgeliefert. Die GUI erkennt mkvmerge beim Start, prüft es mit
  `--version`, speichert einen gewählten Pfad in
  `%APPDATA%\ER-MKV-Remux\settings.json` und zeigt sonst einen Downloadlink.
- **Analyse:** Die beiden vollständigen SHA-256-Läufe sind optional
  (Checkbox bzw. `--verify-hash`); Größe, Änderungsdatum und Attribute werden
  weiter verglichen. Der M2TS-Scan liest Blöcke und endet früh, wenn alle
  Pflichtangaben vorliegen. Test-ISO über SMB: 1284,6 s → 11,1 s; der
  Bericht ist bis auf Hash-, Scope- und Scanfelder identisch (gleiche
  Streams, PIDs, Codecs, Empfehlungen).
- **Externe Werkzeuge:** `mkvmerge -J` prüft bereits vor und nach dem Mux.
  ffprobe und MediaInfo werden nicht integriert; MediaInfo/VLC bleiben
  manuelle Abnahmewerkzeuge.
- **Remux:** Abbrechen (auch des mkvmerge-Prozessbaums), Prozentfortschritt,
  Speicherplatzprüfung (2 × Kopiergröße + 256 MiB), Zielvorschlag,
  wiederholtes Löschen des Zwischenordners.

Realmedienprüfung am 2026-11-30 mit dem Backend und portablem mkvmerge
104.0, Playlist `00007.mpls`, Ziel auf lokalem Datenträger:

| Fall | Ergebnis |
| --- | --- |
| Vollständig | 51,6 s, MKV 837.249.878 Bytes, 43 Prozentmeldungen |
| Abbruch beim Kopieren | nach 3,6 s beendet |
| Abbruch beim Mux | nach 24,8 s beendet |

In allen Fällen blieben weder Zieldatei noch Zwischenordner noch
mkvmerge-Prozess zurück. Ein automatisierter GUI-Start zeigte die
mkvmerge-Statuszeile mit und ohne gespeicherte Einstellung korrekt.

**Empfehlung: Fast Stable.** Das Nightly der Stable-Vorbereitung ist
veröffentlicht; dessen vollständige Benutzerabnahme ist nicht belegt.
Nach Review und Integration dieses PRs das endgültige Paket bewusst als
Nightly veröffentlichen und die offenen Prüfungen einschließlich Abbruch,
regulärer MKVToolNix-Installation und Hauptfilmwiedergabe dokumentieren.
Die Muss-Punkte stehen in
[STABLE-READINESS](docs/STABLE-READINESS.md#muss-vor-stable).

### Absicherungsreview 2026-11-30

Historischer Stand vor Veröffentlichung des Nightlys `…2254…`. Nur Prüfung
und Dokumentation, keine Codeänderung. Ergebnisse in
[STABLE-READINESS](docs/STABLE-READINESS.md), Abschnitte 7 bis 10:

- **Veröffentlichungsstand:** Das Remux-Nightly stammt aus `00fef99`. Die
  Stable-Vorbereitung wurde mit der Release-Entscheidung vom 2026-11-30
  (**A: Nightly**, siehe
  [STABLE-READINESS](docs/STABLE-READINESS.md#11-release-entscheidung-2026-11-30))
  committet und wurde danach als Nightly `…2254…` veröffentlicht. Damals
  gab es kein `latest`-Release.
- **mkvmerge-Erkennung:** Der offizielle Installer (64- und 32-Bit) wird
  über Program Files und den Uninstall-Eintrag erkannt (Installer-Quelltext
  und Parser-Probe). Nicht erkannt werden portable Versionen in beliebigen
  Ordnern und Scoop außerhalb des Standardordners; dafür gibt es die
  manuelle Auswahl. Ein Lauf mit installiertem MKVToolNix fehlt.
- **Abbruchpfad:** Im normalen Betrieb bleiben weder Zieldatei noch
  Zwischenordner noch mkvmerge zurück. Restrisiken: harter Programmabbruch
  oder gesperrte Dateien hinterlassen `.er-mkv-remux-*`, die GUI meldet das
  nicht. Der Benutzerhinweis steht in README und Paket-README.
- **Hauptfilm:** Erwartungswerte für `00003.mpls` stehen im
  [Testplan](docs/NIGHTLY-TESTPLAN.md#erwartungswerte-hauptfilm-00003mpls).
- **Release-Regeln:** Stable-Tags bleiben die einzige Versionsquelle,
  Nightlies erhöhen keine Stable-Version, `latest` setzt nur Stable.

## Remuxiteration 2026-11-30

Historischer Stand dieser Iteration (der GUI-Ablauf wurde inzwischen durch
einen Benutzer bestätigt, siehe oben): Der nachfolgende Übergabestand
beschreibt die Analysephase. In dieser Iteration kam der Remuxpfad mit
externem mkvmerge und manueller Spurauswahl hinzu. Build und synthetische
Tests bestanden; die GUI startete mit einem Fenster. Der vollständige
interaktive GUI-Ablauf wurde damals nicht geprüft.

Mit der vorhandenen Test-ISO wurde über einen Integrationstest des echten
Backends die Playlist `00007.mpls` manuell ausgewählt; sie ist nicht die
empfohlene Hauptfilmkandidatin. Die MKV liegt im freigegebenen
`ER-MKV-Remux-Work`-Ordner und enthält:

| Merkmal | Ergebnis |
| --- | --- |
| Größe | 835.951.380 Bytes |
| Laufzeit | 00:11:30,699; MPLS nominal 00:11:30,690 |
| Video | H.264/AVC, 1920×1080, 24000/1001 fps, Quell-PID `0x1011` |
| Audio | ausgewählt: DTS-HD Master Audio, Englisch, Stereo, 48 kHz, PID `0x1100` |
| Untertitel | ausgewählt: HDMV PGS, Deutsch, PID `0x1200` |
| Kapitel | 1, ab 00:00:00 |

`mkvmerge -J` und `mkvinfo` aus MKVToolNix 104.0 erkannten die erzeugte
Datei; beim Muxen gab es keine mkvmerge-Warnung. Ein 12-Sekunden-Test mit
VLC 3.0.24 und Dummy-Video-/Audioausgabe endete mit Exitcode 0; das Protokoll
belegt MKV-Demuxing, H.264- und PGS-Dekoder sowie das erste dekodierte Bild.
Die Hardwaredekodierung fiel auf Software zurück, verspätete Bilder wurden
verworfen. Sichtbare und hörbare Wiedergabe sowie Audio-Dekodierung sind
damit nicht nachgewiesen. Ein formatbewusster Vergleich der elementaren
Streams steht ebenfalls aus. Ein künstlich gekürzter Clip wurde wegen
abweichender Laufzeit abgelehnt und das Teilergebnis entfernt.

Nach dem letzten ISO-Quelllesen, während mkvmerge noch die MKV erzeugte,
begann ein vollständiger SHA-256-Lauf. Sein Ergebnis entspricht dem früher
dokumentierten SHA-256 der ISO:
`F953B59C24327FA32EC71EC5B584D2F4F4AC811EFE62C54C12E999CC278098BF`.
Die Größe betrug vor dem Remux und vor sowie nach diesem Hashlauf
24.547.098.624 Bytes, das Änderungsdatum `2026-11-28T21:37:09.6978381Z`
und das Attribut `Archive`. Ein unmittelbar vor dem Remux abgeschlossener
vollständiger Hashlauf wurde nicht durchgeführt; als Vergleich dient der
früher dokumentierte Analysewert.

Die Bedienung über die GUI ist inzwischen durch den Benutzertest belegt;
sichtbare/hörbare Wiedergabe des Hauptfilms steht weiter aus. Die weiteren Einschränkungen stehen im [README](README.md).

## Releasebereitschaft und offene Punkte

Der Release-Workflow erzeugt unter Windows x64 ein self-contained GUI-ZIP
mit Versionsdatei, Paket-README, Projekt- und Abhängigkeitslizenzen sowie
SHA-256-Datei. Der Workflow baut, führt das Anwendungstestprogramm und
Versionsberechnungstests aus und bricht bei Fehlern ab. Nightlies beziehen
ihre Basis ausschließlich aus Stable-Tags, sind Pre-Releases und dürfen
GitHub-`latest` nicht setzen; nur Stable darf `latest` setzen. Nach
Integration dieses PRs entfällt der Zeitplan. Pull Requests starten CI,
keine Veröffentlichung; ein Nightly wird bei Bedarf manuell gestartet.

Das Remux-Nightly
[`v2026.11.1-nightly.20261130.1918.46493753178.1`](https://github.com/Eidolf/ER-MKV-Remux/releases/tag/v2026.11.1-nightly.20261130.1918.46493753178.1)
wurde am 2026-11-30 aus Commit
[`00fef99`](https://github.com/Eidolf/ER-MKV-Remux/commit/00fef9992e6a498bd25f7a3eafd9da6f81dc60de)
veröffentlicht. Der [GitHub-Workflow](https://github.com/Eidolf/ER-MKV-Remux/actions/runs/46493753178)
war erfolgreich. Das Windows-x64-Artefakt
`ER-MKV-Remux-2026.11.1-nightly.20261130.1918.46493753178.1-win-x64.zip`
ist 51.896.371 Bytes groß (284 Dateien, keine PDBs); SHA-256:
`DDE8368DDA7C5D576A6A6BB5DB5CB7392EE398423979DCEE6128A95AE80C0C6F`.
Der heruntergeladene Hash stimmte mit dem Release-Asset überein und die
entpackte GUI startete. Es wurde kein Stable-Release erstellt; `latest` blieb
unverändert.

Das spätere Nightly
[`v2026.11.1-nightly.20261130.2254.46531555807.1`](https://github.com/Eidolf/ER-MKV-Remux/releases/tag/v2026.11.1-nightly.20261130.2254.46531555807.1)
enthält die Stable-Vorbereitung aus `3da291e`; CI und Release-Lauf waren
erfolgreich, ZIP-Hash und GUI-Start wurden geprüft. Der dokumentierte
Benutzertest oben betrifft das frühere Remux-Nightly.

Der vollständige GUI-Klickablauf vom ISO-Auswählen bis zum MKV-Ergebnis
wurde mit dem Remux-Nightly durch einen Benutzer erfolgreich durchgeführt
(siehe [Stable-Vorbereitung](#stable-vorbereitung-2026-11-30)). Offen sind
die Abnahme des seitdem geänderten Stands, sichtbare/hörbare Wiedergabe der
Hauptfilmplaylist, MediaInfo-Prüfung, ein formatbewusster Vergleich der
elementaren Streams, weitere reale Discs/Playlistvarianten und die
vollständige Streamintegritätsprüfung. MKVToolNix muss separat
bereitgestellt werden; die GUI erkennt es und bietet sonst den Download an.

Release-Abnahme: die Muss-Punkte aus [STABLE-READINESS](docs/STABLE-READINESS.md#muss-vor-stable)
und den [Release-Prozess](docs/RELEASE.md#stable-abnahme) erfüllen,
Ergebnisse und bekannte Einschränkungen dokumentieren und `latest`/Stable-Tags
kontrollieren.

## Historischer Stand vor der Remuxiteration

Dieser Abschnitt beschreibt den damaligen Stand und ist überholt.
Findungs- und Konzeptphase, kein Stable-Produktrelease. Die GUI analysierte ISO-
und BDMV-Quellen und bot eine unverbindliche Playlist- und Spurauswahl;
Remux war damals noch nicht implementiert. Die Windows-Workflows und der
erste Realmedien-Testplan stehen in [Release-Prozess](docs/RELEASE.md) und
[Nightly-Testplan](docs/NIGHTLY-TESTPLAN.md); CI und erstes Nightly waren
erfolgreich, der GUI-Test mit der realen ISO stand damals aus. Die .NET-10-CLI
erkennt grundlegende BDMV-Verzeichnisstrukturen und listet Playlist-Dateinamen als ungeprüfte
Kandidaten. Nur bei UDF-ISO-Quellen werden MPLS-Metadaten zusätzlich lesend
ausgewertet: nominale Dauer, Clipkette und Winkel, Kapitelmarken sowie Audio-
und Untertitelangaben je PlayItem. Referenzierte M2TS-Dateien werden je
Playlist aufgelöst; PAT/PMT liefern Video-, Audio- und Untertitel-PIDs,
Codec-Typen und Sprachdeskriptoren. Auflösung und Framerate werden aus den
unterstützten MPEG-2-/H.264-/H.265-Sequenzdaten gelesen, soweit die begrenzte
Anfangsprobe sie enthält. Der Bericht wird neben der Quelle im Arbeitsordner
erzeugt. SubPaths, Erweiterungen und andere Streamreferenztypen als Typ 1
sind nicht unterstützt; Details und weitere Grenzen stehen im
[README](README.md). `drive` benötigt einen bereits gemounteten Pfad. Hauptfilm-
und wirksame Remux-Spurauswahl, vollständige Medienprüfung, MKV-Erzeugung,
detaillierter Fortschritt und Themes waren damals nicht implementiert. Die ISO-Analyse enthält inzwischen eine nachvollziehbare
Langform-Kandidatenauswertung, wählt jedoch keinen Hauptfilm automatisch aus.
Der Inhaltsprovider ist nur eine vorbereitende Schnittstelle; Entschlüsselung
und Schlüsselverwaltung fehlen bewusst.

Am 2026-11-29 bestanden unter Windows Build und Testprogramm mit SDK 10.0.404.
Die automatisierten Tests verwenden synthetische Dateien. Ein zusätzlicher
manueller UDF-ISO-Lauf erkannte zwölf Playlist-Kandidaten, zwölf Streams und
zwölf Clip-Infos; beide vollständigen SHA-256-Werte, Größe, Änderungsdatum und
Attribute der Quelle stimmten überein. Dieser ursprüngliche Lauf prüfte keine
Playlist-Inhalte. Ein nachfolgender Lauf wertete alle zwölf MPLS-Dateien aus;
Clipreihenfolge, Zeitwerte, Kapitel, PIDs, Codecs und Sprachen wurden mit
einem unabhängigen Parser verglichen. Auch dabei stimmten die vollständigen
SHA-256-Werte und die Quellmetadaten überein. Abspielbarkeit, Schutzstatus,
Verlustfreiheit und VLC-/MPC-HC-Wiedergabe sind nicht geprüft. Die folgende
M2TS-Validierung ergänzt den Integrationsnachweis; sie wurde nicht unabhängig
mit einem zweiten M2TS-Parser verglichen.

## M2TS-Validierung mit der Test-ISO

Am 2026-11-29 wurde die Test-ISO ausschließlich lesend analysiert. Der
erfolgreiche Bericht liegt als
`analyse-6ed539b7ab4746aea8cb142f4c547f73.json` im freigegebenen
`ER-MKV-Remux-Work`-Ordner. Alle 12 Playlists, 111 M2TS-Referenzen und 12
eindeutigen referenzierten M2TS-Dateien wurden aufgelöst; Playlist- und
M2TS-Fehler: 0.

| Playlist | Referenzierte M2TS-Datei | Nominale Laufzeit |
| --- | --- | ---: |
| `00001.mpls` | `00001.m2ts` (100 PlayItems) | 04:07:23.996 |
| `00002.mpls` | `00003.m2ts` | 00:00:26.818 |
| `00003.mpls` | `00005.m2ts` | 01:32:50.231 |
| `00004.mpls` | `00007.m2ts` | 00:01:58.493 |
| `00005.mpls` | `00009.m2ts` | 00:01:58.493 |
| `00006.mpls` | `00011.m2ts` | 00:01:45.230 |
| `00007.mpls` | `00013.m2ts` | 00:11:30.690 |
| `00008.mpls` | `00015.m2ts` | 00:12:31.417 |
| `00009.mpls` | `00017.m2ts` | 00:11:24.851 |
| `00010.mpls` | `00019.m2ts` | 00:27:08.961 |
| `00011.mpls` | `00021.m2ts` | 00:11:41.409 |
| `00012.mpls` | `00023.m2ts` | 00:04:22.888 |

Die M2TS-Auswertung fand 12 Video-, 15 Audio- und 12 Untertitel-Stream-
Einträge. Alle Video-PIDs sind `0x1011`, Codec H.264/AVC und Auflösung
1920×1080. Für 8 der 12 Videoeinträge wurde 24000/1001 (≈23,976) fps
ermittelt; bei 4 Einträgen blieb die Framerate unbekannt. Die Auflösung wurde
für alle 12 Videoeinträge ermittelt. Die 15 Audioeinträge bestehen aus
7 Dolby-Digital- und 8 DTS-HD-Master-Audio-Einträgen. Ihre PIDs sind
`0x1100` bis `0x1104`. Alle 12 Untertiteleinträge sind Presentation Graphics
(PGS) auf `0x1200` und `0x1201`. Die M2TS-Sprachdeskriptoren enthielten keine
Sprachangaben; Playlist-Metadaten sind davon getrennt und nicht heuristisch
zugeordnet.

Der Parser meldete 15 Hinweise, aber keine Fehler: 11 Dateien erreichten die
begrenzte Videosequenzsuche von 64 MiB; bei 4 Videoeinträgen konnten in der
Anfangsprobe nicht alle Videoeigenschaften bestimmt werden. Ein Hinweis ist
keine Aussage über die tatsächliche Abwesenheit einer Framerate im vollständigen
Stream. Die M2TS-Dateien wurden nicht vollständig auf Streamintegrität geprüft.

Die Analyse lief ungefähr 24 Minuten (Prozessstart 15:55:51 bis Erstellung
des Berichts 16:19:59, Ortszeit); eine interne Laufzeitmessung ist nicht im
JSON-Bericht enthalten. Die nominalen Playlist-Laufzeiten in der Tabelle sind
MPLS-Angaben, keine gemessenen Wiedergabezeiten. Die ISO blieb unverändert:
24.547.098.624 Bytes; SHA-256 vor und nachher
`F953B59C24327FA32EC71EC5B584D2F4F4AC811EFE62C54C12E999CC278098BF`;
Änderungsdatum vor und nachher `2026-11-28T21:37:09.6978381Z`;
Attribute jeweils `Archive`. Laut Bericht wurde nur der JSON-Bericht als
Analyseausgabe erzeugt, und zwar im freigegebenen Arbeitsordner. SDK,
Paketcache, Buildartefakte und Laufzeitprotokolle dieser Validierung lagen
ebenfalls unter diesem Arbeitsordner. Vorhandene Berichte blieben erhalten.

## Kandidaten-Vorsortierung

Ein Playlist-Bericht führt jede Playlist mit Status und Belegen auf. Als
Langform-Kandidat gilt eine Playlist ab 30 Minuten nominaler MPLS-Laufzeit,
wenn mindestens ein Videostream in einer referenzierten M2TS-Probe erkannt
wurde. Kandidaten werden nur nach Laufzeit geordnet. Kapitel, Clipvielfalt
und Streamzahlen sind sichtbare Kontextmerkmale, keine verborgenen Scores;
mehrere Kandidaten bleiben erhalten. Die allgemeine 30-Minuten-Schwelle ist
eine Vorsortierung, keine aus der einzelnen Testdisc gelernte Regel und kein
Ausschluss kurzer möglicher Hauptfilme. Nicht aufgelöste Referenzen,
unvollständige Videoproben und wiederholte Clips werden als Caveats gezeigt.
Die endgültige Titelauswahl bleibt beim Menschen.

### Validierung mit der Test-ISO

Der Lauf am 2026-11-29 ergab zwei Langform-Kandidaten:

| Sichtungsrang | Playlist | Nominale Laufzeit | Erkannte Streams | Weitere Merkmale |
| ---: | --- | ---: | --- | --- |
| 1 | `00001.mpls` | 04:07:23.996 | 1 Video, 1 Audio, 0 Untertitel | 100 PlayItems, 1 eindeutiger Clip/M2TS, 1 Kapitel |
| 2 | `00003.mpls` | 01:32:50.231 | 1 Video, 5 Audio, 2 Untertitel | 1 PlayItem/Clip/M2TS, 12 Kapitel |

Die Videostreams wurden als H.264/AVC erkannt. Bei `00003.mpls` wurden zudem
PGS-Untertitel erkannt. `00001.mpls` verweist in allen 100 PlayItems auf
dieselbe M2TS-Datei; Wiederholungen werden nicht als zusätzliche Filmlänge
interpretiert. Daher ist auch die nominale Laufzeit dieses Kandidaten
mehrdeutig. `00010.mpls` enthält Video, liegt mit 00:27:08.961 jedoch unter
der allgemeinen 30-Minuten-Vorsortierung und bleibt im Bericht sichtbar.
Der Rang ist nur eine Sichtungsreihenfolge, keine Wahrscheinlichkeit; eine
Hauptfilmauswahl wird nicht vorgenommen.

Der erfolgreiche Analysebericht
`analyse-cfc1f17ce1d04a65a577f2702a3ab799.json` liegt im freigegebenen
`ER-MKV-Remux-Work`-Ordner. Die ISO blieb unverändert: 24.547.098.624 Bytes,
SHA-256 vor und nachher
`F953B59C24327FA32EC71EC5B584D2F4F4AC811EFE62C54C12E999CC278098BF`,
Änderungsdatum vor und nachher `2026-11-28T21:37:09.6978381Z`,
Attribute `Archive`. Die Laufzeit betrug ungefähr 19:25.82. Der Bericht
weist nur sich selbst als Analyseausgabe aus; Build-, Cache- und
Laufzeitdateien wurden ebenfalls ausschließlich im Arbeitsordner abgelegt.

## Hauptfilm-Empfehlungen

Die Empfehlung wird für jede Playlist unabhängig ermittelt. Es gibt keinen
Gesamtscore, keine Wahrscheinlichkeitsangabe und keine automatische Auswahl;
mehrere Playlists können `Recommended` sein. Der bestehende Rang bleibt
ausschließlich eine Laufzeit-Sortierung innerhalb der Langform-
Vorsortierung und beeinflusst die Empfehlung nicht.

- **Recommended:** mindestens 60 Minuten nominale Laufzeit, erkannter
  Videostream mit bestimmter Auflösung und Framerate, mindestens zwei
  Kapitelmarken, alle referenzierten M2TS-Dateien aufgelöst und kein
  wiederholter primärer PlayItem-Clip.
- **Unlikely:** unter 30 Minuten bei erkanntem Video und vollständig
  aufgelösten Referenzen; oder kein Videostream in vollständig untersuchten
  referenzierten M2TS-Dateien.
- **Possible:** alle übrigen Fälle, insbesondere mittlere Laufzeiten,
  wiederholte Clips, nicht aufgelöste Referenzen oder unvollständige
  Streamproben.

Für jede Playlist sind Laufzeit, PlayItem-Anzahl, Zahl eindeutiger primärer
PlayItem-Clips, Zahl eindeutiger aufgelöster M2TS-Dateien, Kapitelanzahl,
Audio-/Untertitelvarianten, Wiederholungsfaktor, Gründe,
Mehrdeutigkeiten und Caveats im JSON-Bericht enthalten. Der
Wiederholungsfaktor ist `PlayItems / eindeutige primäre Clip-IDs`; alternative
Winkel werden nicht als zusätzliche PlayItems gezählt, ihre aufgelösten
M2TS-Dateien aber in der M2TS-Anzahl. Audio-/Untertitelvarianten sind
unterschiedliche MPLS-Deskriptoren (Rolle, PID, Codec, Sprache und
formatspezifische Felder) über alle PlayItems, keine Garantie für durchgehend
vorhandene oder abspielbare Spuren. PIDs können clipabhängig sein.

Die Schwellwerte sind generische Vorsortierung, keine aus der einzelnen
Test-Disc abgeleitete Regel. Nominale Laufzeit beweist keine tatsächliche
Länge; eine vollständig aufgelöste Kette beweist keine nahtlose Wiedergabe
oder Hauptfilmfassung. Kurze Filme können als `Unlikely` erscheinen, und
lange Playlists können wegen Wiederholungen oder fehlender Belege `Possible`
bleiben. Unsicherheit wird ausgewiesen statt durch eine dauerhafte
Einzeldisc-Heuristik verborgen.

### Empfehlungsergebnis auf der Test-ISO

Der Lauf ergab eine `Recommended`-, eine `Possible`- und zehn `Unlikely`-
Playlists. Die Tabelle zeigt die Kennzahlen jeder Playlist; jede Einstufung
hat im JSON-Bericht eigene Gründe, Mehrdeutigkeiten und Caveats.

| Playlist | Empfehlung | Laufzeit | PlayItems | eindeutige Clips/M2TS | Kapitel | Audio/Untertitel-Varianten | Wiederholungsfaktor |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `00001.mpls` | Possible | 04:07:23.996 | 100 | 1/1 | 1 | 1/0 | 100 |
| `00002.mpls` | Unlikely | 00:00:26.818 | 1 | 1/1 | 1 | 1/0 | 1 |
| `00003.mpls` | Recommended | 01:32:50.231 | 1 | 1/1 | 12 | 5/2 | 1 |
| `00004.mpls` | Unlikely | 00:01:58.493 | 1 | 1/1 | 1 | 1/0 | 1 |
| `00005.mpls` | Unlikely | 00:01:58.493 | 1 | 1/1 | 1 | 1/0 | 1 |
| `00006.mpls` | Unlikely | 00:01:45.230 | 1 | 1/1 | 1 | 1/0 | 1 |
| `00007.mpls` | Unlikely | 00:11:30.690 | 1 | 1/1 | 1 | 1/2 | 1 |
| `00008.mpls` | Unlikely | 00:12:31.417 | 1 | 1/1 | 1 | 1/2 | 1 |
| `00009.mpls` | Unlikely | 00:11:24.851 | 1 | 1/1 | 1 | 1/2 | 1 |
| `00010.mpls` | Unlikely | 00:27:08.961 | 1 | 1/1 | 1 | 1/2 | 1 |
| `00011.mpls` | Unlikely | 00:11:41.409 | 1 | 1/1 | 1 | 1/2 | 1 |
| `00012.mpls` | Unlikely | 00:04:22.888 | 1 | 1/1 | 1 | 0/0 | 1 |

`00003.mpls` erfüllt die allgemeinen Kriterien durch Laufzeit über 60 Minuten,
vollständig bestimmte Videoeigenschaften, zwölf Kapitel, aufgelöste Referenz
und fehlende primäre Clipwiederholungen. `00001.mpls` bleibt wegen 100
Wiederholungen desselben primären Clips, nur eines Kapitels und damit
mehrdeutiger nominaler Laufzeit `Possible`. Die übrigen Playlists liegen
unter 30 Minuten; das macht Trailer-/Extra-Material plausibler, schließt
kurze Filme aber nicht aus. Keine Playlist wird automatisch ausgewählt.

Die abschließende lesende Analyse lief am 2026-11-29 von 18:34:54 bis
18:56:11 UTC (21:16.791), mit 12 Playlists sowie 0 MPLS- und 0 M2TS-Fehlern.
Der Bericht `analyse-55d894665c514c61b397dbf486544c8a.json` enthält alle
Empfehlungen und Gründe. Für `00003.mpls` sind fünf Audio-Varianten auf
`0x1100` bis `0x1104` und zwei Untertitelvarianten auf `0x1200` und `0x1201`
ausgewiesen. Die ISO blieb unverändert: 24.547.098.624 Bytes, SHA-256
`F953B59C24327FA32EC71EC5B584D2F4F4AC811EFE62C54C12E999CC278098BF`,
Änderungsdatum `2026-11-28T21:37:09.6978381Z` und Attribute `Archive`, jeweils
vor und nach dem Lauf. Der Bericht weist nur sich selbst als Analyseausgabe
aus; Build-, Cache-, Test- und Protokolldateien lagen ebenfalls im
freigegebenen Arbeitsordner.

## Offene Entscheidungen und Risiken

- Muxer: externes `mkvmerge` aus MKVToolNix, nicht mitgeliefert (siehe
  [STABLE-READINESS](docs/STABLE-READINESS.md)). GUI-Technologie: Windows
  Forms. Offen bleiben Unterstützung von Winkeln und Zufallswiedergabe,
  verlässliche Einzelauswahl des Hauptfilms und die Stable-Freigabe.
  Öffentliches Hosting und MIT-Lizenz
  wurden am 2026-11-29 freigegeben.
- Playlists können alternative Fassungen und verzweigte Clips enthalten;
  Dateinamen oder Länge allein belegen keinen Hauptfilm. Die vorhandene
  Strukturerkennung beweist keine Gültigkeit oder Entschlüsselung.
- Zeitstempel, Kapitel, Mehrfachspuren, Container-Framing und Codecunterstützung
  können Qualität und Playerkompatibilität beeinflussen. Die Verträge für
  Quellen und Remux sind nicht anhand eines Backends validiert. Die M2TS-
  Ergebnisse dieser einzelnen Test-ISO wurden nicht unabhängig gegen einen
  zweiten Parser verglichen; weitere Medien sind nötig, bevor daraus
  allgemeine Annahmen abgeleitet werden.
- Abhängigkeiten erst nach Prüfung von Eignung, Lizenzen, Wartung,
  Verteilung und Sicherheit auswählen. Keine Entschlüsselung, Schlüssel oder
  Umgehung von Kopierschutz implementieren.

## Empfohlene nächste Iteration unter Windows

Vorrangig den PR prüfen, nach Integration das endgültige Paket manuell als
Nightly bereitstellen und die Muss-Punkte aus
[STABLE-READINESS](docs/STABLE-READINESS.md#muss-vor-stable) nach
[Testplan](docs/NIGHTLY-TESTPLAN.md) abarbeiten. Der Stable-Workflow ist
erst nach bewusster Freigabe zu starten. Zwischen abgenommenem Nightly und
Stable sind nur reine Doku-Commits außerhalb des Pakets zulässig. Die folgenden Schritte
beschreiben die allgemeine Entwicklungsumgebung:

1. Stabiles .NET-10-SDK installieren, anschließend in PowerShell im
   Projektverzeichnis ausführen:

   ```powershell
   dotnet --version
   dotnet build .\ER-MKV-Remux.sln
   dotnet run --project .\tests\ER.MkvRemux.Tests
   ```

2. Mit weiteren realen, rechtmäßig nutzbaren und **bereits entschlüsselten**
   Medien den begrenzten Playlist-/Clipanalyse-Machbarkeitsnachweis erweitern.
   BDMV-Verzeichnis und, soweit bereits verfügbar, vom Betriebssystem
   gemountetes ISO bzw. Laufwerk prüfen; keine Umgehung oder Entschlüsselung
   vornehmen. Die bestehende CLI prüft dabei lediglich die Struktur:

   ```powershell
   dotnet run --project .\src\ER.MkvRemux.Cli -- analyze bdmv 'X:\BDMV'
   ```

   Den Beispielpfad durch einen eigenen, lesbaren Pfad ersetzen. Für einen
   gemounteten Datenträger kann `drive` mit dessen Mountpunkt verwendet
   werden. UDF-ISO-Dateien können mit `analyze iso` direkt untersucht werden;
   nur dabei werden auch Playlist- und referenzierte M2TS-Metadaten
   ausgewertet. Geräteerkennung existiert noch nicht.
3. Unabhängig bekannte Erwartungen für Dauer, Clipreihenfolge, Spuren und
   Kapitel festhalten; Mehrfachfassungen, Seamless Branching sowie fehlerhafte
   und nicht lesbare Quellen berücksichtigen. Ein Vergleichskonzept und
   Eignung möglicher Werkzeuge dokumentieren, bevor eine Auswahl getroffen
   wird. Testmedien und persönliche Pfade nicht ins Repository übernehmen.

Weitere Details und Releasevorgaben: [Architektur](docs/arc42/README.md).

## Git- und Veröffentlichungsstand

Der initiale Projektcommit ist `758fcd5`. Der Projektstand wird mit Freigabe
vom 2026-11-29 öffentlich unter [MIT](LICENSE) bereitgestellt. Die private
KnowledgeBase gehört nicht zu diesem Repository und wird separat gepflegt.
Es gibt Nightly-Pre-Releases, aber noch kein Stable-Produktrelease.

Vor einem Commit oder Upload den aktuellen Status mit
`git status --short --untracked-files=all` prüfen.
`bin/`, `obj/`, ISO-, MKV- und M2TS-Dateien werden ignoriert; dies ersetzt
keine Prüfung auf andere Medien, Geheimnisse, Rechte oder private Inhalte.
Nur ausdrücklich freigegebene Projektinhalte veröffentlichen; Medien,
Schlüssel und private KnowledgeBase-Inhalte bleiben ausgeschlossen.
