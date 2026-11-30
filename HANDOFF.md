---
title: "ER-MKV-Remux: Übergabe Linux zu Windows"
schema_version: "1.0"
version: "0.6.0"
last_updated: "2026-11-29T18:58:57Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Übergabe Linux zu Windows

## Stand

Findungs- und Konzeptphase, kein Stable-Produktrelease. Die GUI analysiert ISO-
und BDMV-Quellen und bietet eine unverbindliche Playlist- und Spurauswahl;
Remux ist nicht implementiert. Die Windows-Workflows und der
erste Realmedien-Testplan stehen in [Release-Prozess](docs/RELEASE.md) und
[Nightly-Testplan](docs/NIGHTLY-TESTPLAN.md); CI und erstes Nightly waren
erfolgreich, der GUI-Test mit der realen ISO steht aus. Die .NET-10-CLI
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
detaillierter Fortschritt und Themes sind nicht implementiert. Die ISO-Analyse enthält inzwischen eine nachvollziehbare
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

- Vollständige Playlist-Unterstützung, Muxer, GUI-Technologie, verlässliche
  Einzelauswahl des Hauptfilms, Zielplattformen
  und Produktreleasefreigabe sind offen. Öffentliches Hosting und MIT-Lizenz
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
Es gibt ein Nightly-Pre-Release, aber noch kein Stable-Produktrelease.

Vor einem Commit oder Upload den aktuellen Status mit
`git status --short --untracked-files=all` prüfen.
`bin/`, `obj/`, ISO-, MKV- und M2TS-Dateien werden ignoriert; dies ersetzt
keine Prüfung auf andere Medien, Geheimnisse, Rechte oder private Inhalte.
Nur ausdrücklich freigegebene Projektinhalte veröffentlichen; Medien,
Schlüssel und private KnowledgeBase-Inhalte bleiben ausgeschlossen.
