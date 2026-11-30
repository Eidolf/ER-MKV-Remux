---
title: "ER-MKV-Remux"
schema_version: "1.0"
version: "0.10.0"
last_updated: "2026-11-30T23:55:00Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# ER-MKV-Remux

<p align="center">
  <img src="assets/logo.png" alt="ER-MKV-Remux Neon-Logo: Disc wird in einen Videocontainer übertragen" width="256">
</p>

ER-MKV-Remux ist ein Windows-Werkzeug zur Analyse und zum Remux bereits
entschlüsselter Blu-ray-Quellen nach MKV. Der Remux übernimmt ausgewählte
Originalspuren ohne Neukodierung. Ein echter Benutzer hat den vollständigen
GUI-Ablauf (ISO wählen, analysieren, Playlist/Audio/Untertitel wählen,
mkvmerge wählen, Remux) mit dem Nightly erfolgreich durchgeführt. Der Stand
ist ein Stable-Kandidat; die Bewertung „Fast Stable“ und die verbleibenden
Muss-Punkte stehen in [STABLE-READINESS](docs/STABLE-READINESS.md). Die
Stable-Vorbereitung (mkvmerge-Erkennung, Abbruch, Fortschritt,
Speicherplatzprüfung, schnellere Analyse) wurde als Nightly veröffentlicht.
Die dokumentierte Benutzerabnahme betrifft das vorherige Remux-Nightly;
die Prüfung des aktualisierten Pakets erfolgt nach dem
[Testplan](docs/NIGHTLY-TESTPLAN.md).

## Funktionsstand

Eine Windows-Forms-Oberfläche ermöglicht die manuelle Analyse, Auswahl und
den Remux. CI sowie Nightly- und Stable-Abläufe nach ER-Standard sind
integriert; Nightly-Pre-Releases wurden veröffentlicht. Künftig erfolgt kein
zeitgesteuerter Nightly-Lauf; Veröffentlichungen werden bewusst manuell
gestartet, Pull Requests lösen ausschließlich CI aus. Details zu Paket,
Download, Versionierung und Freigabe stehen im [Release-Prozess](docs/RELEASE.md),
der konkrete Realmedienablauf im [Nightly-Testplan](docs/NIGHTLY-TESTPLAN.md).

Eine CLI prüft ausschließlich die Verzeichnisstruktur eines BDMV-Ordners oder
einer gemounteten Disc. Sie listet Playlist-Dateinamen und zählt Playlist-,
Stream- und Clip-Info-Dateien; deren Inhalt wird nicht ausgewertet. Die Liste
enthält Kandidaten, keine geprüften oder abspielbaren Titel. Das Ergebnis
beweist weder, dass die Dateien
gültig oder entschlüsselt sind, noch dass ein Film remuxt werden kann.

UDF-ISO-Dateien werden ohne Mounting unmittelbar über einen ausschließlich
lesenden Dateistream untersucht. Standardmäßig vergleicht die Analyse
Größe, Änderungsdatum und Attribute der ISO vor und nach dem Lauf; die ISO
wird dabei nicht vollständig gelesen. Optional (GUI-Checkbox „Vollständige
SHA-256-Prüfung (langsam)“, CLI `--verify-hash`) wird die ISO zusätzlich
vorher und nachher vollständig per SHA-256 gelesen. Der Bericht nennt die
gewählte Prüfung im Feld `IntegrityCheck`. Die Analyse erstellt neben der ISO den Ordner
`ER-MKV-Remux-Work` und darin pro Lauf einen neuen JSON-Bericht, ohne
vorhandene Dateien zu überschreiben. Der Bericht enthält die gelesene
Quelldatei, untersuchte Verzeichnisse, erzeugte Berichtsdatei, Kandidaten,
Prüfsummen und gegebenenfalls den Fehler. MPLS-Dateien werden einzeln
innerhalb der ISO lesend geöffnet; nur die optionalen Prüfsummenläufe lesen
darüber hinaus alle ISO-Bytes.
Bei einem Fehler ist die Unverändertheit nicht automatisch nachgewiesen.
Kann der Arbeitsordner nicht angelegt werden, wird der Fehler auf stderr
ausgegeben; ein Bericht kann dann nicht erstellt werden. Ein fehlendes
Quellverzeichnis wird nicht automatisch angelegt.
Die GUI zeigt optionale Prüfsummenläufe jeweils mit Byte- und
Prozentfortschritt und benennt die übrigen Analyseschritte. Die Prozentzahl
gilt nur für den jeweiligen Prüfsummenlauf, nicht für die Gesamtanalyse.
Mit der Test-ISO (24,5 GB, NAS) sank die Analysezeit von 1284,6 s
(zwei Hashläufe, voller 64-MiB-Scan) auf 11,1 s im Standardpfad bei
identischen Analyseergebnissen; Details in
[STABLE-READINESS](docs/STABLE-READINESS.md#2-analysegeschwindigkeit).

Für ISO-Quellen werden die MPLS-Playlists zusätzlich auf PlayItems mit
Clipreihenfolge und alternativen Winkeln, nominale Laufzeiten, Kapitelmarken
sowie Audio- und Untertitelangaben je PlayItem untersucht. Der Bericht
enthält Rohzeiten in 45-kHz-Einheiten, PIDs, Codec- und Sprachangaben.
Die nominale Laufzeit summiert OUT minus IN; Stillstände, Wiederholungen und
Zufallswiedergabe sind nicht eingerechnet. Kapitel sind Eintrittsmarken,
keine Linkmarken. Zusätzlich werden die von den PlayItems und alternativen
Winkeln referenzierten M2TS-Dateien im STREAM-Verzeichnis aufgelöst. Die
Analyse liest MPEG-Transportpakete und PAT/PMT-Tabellen, um Programme sowie
Video-, Audio- und Untertitel-PIDs, erkannte Streamtypen/Codecs und
Sprachdeskriptoren auszugeben. Für Video werden
MPEG-2-Sequenzheader sowie H.264- und H.265-SPS nach Auflösung durchsucht;
Frameraten werden aus MPEG-2-Sequenzheadern und H.264-VUI-Timing gelesen.
Der JSON-Bericht hält Referenzen je Playlist/PlayItem und analysiert jede
eindeutige M2TS-Datei einmal; `StreamPath` verknüpft die Referenz mit den
Streamdaten im Bericht.
Video-SPS werden je Datei innerhalb der ersten 64 MiB gesucht, mit höchstens
2 MiB Probenmaterial je Video-PID. Der Standardpfad beendet den Scan einer
Datei früher, sobald PAT und alle PMTs gelesen, für jede Video-PID 2 MiB
Probe gesammelt und Auflösung sowie Framerate bestimmt sind; dies wird als
Hinweis im Bericht vermerkt. Fehlt etwas davon, wird wie bisher bis 64 MiB
gelesen. Nicht verfügbare oder nicht unterstützte
Eigenschaften bleiben leer und werden als Hinweis ausgewiesen. Eine begrenzte
Probe beweist keine vollständige Streamintegrität oder Abspielbarkeit.
Bei der Analyse werden M2TS-Dateien nicht extrahiert, entschlüsselt oder verändert. MPLS- und
M2TS-Angaben bleiben getrennte Quellen; Abweichungen werden nicht durch eine
Heuristik aufgelöst. Es erfolgt keine automatische Hauptfilmauswahl.
SubPaths, MPLS-Erweiterungen und andere Streamreferenztypen als Typ 1
werden nicht ausgewertet; unbekannte Audio-/Untertitelcodecs führen ebenfalls
zu einem expliziten Fehler für die betreffende Playlist. Andere Playlists
werden weiter untersucht, der Lauf meldet jedoch insgesamt einen Fehler.
Fehlende, mehrdeutige oder nicht unterstützte M2TS-Referenzen werden explizit
pro Playlist und PlayItem protokolliert und verhindern einen erfolgreichen
Gesamtlauf. Die CLI-Verzeichnisanalyse (`bdmv` und `drive`) bleibt auf Struktur
beschränkt; die GUI untersucht auch BDMV-Verzeichnisse inhaltlich.

Für ISO-Berichte gibt es zusätzlich eine erklärbare Playlist-
Kandidatenauswertung. Playlists mit mindestens 30 Minuten nominaler MPLS-
Laufzeit und mindestens einem Video-Stream in den referenzierten M2TS-Proben
werden als Langform-Kandidaten geführt und nach Laufzeit geordnet. Alle
Playlists erhalten einen Status samt Laufzeit, Clip-/PlayItem-Zahlen,
Kapiteln, Streammerkmalen und Einschränkungen. Kürzere Video-Playlists bleiben
sichtbar; wiederholte Clips und unvollständige Proben werden als Mehrdeutigkeit
ausgewiesen. Die Schwelle ist eine allgemeine Vorsortierung, keine aus einer
Testdisc abgeleitete Gewissheit. Es wird kein einzelner Hauptfilm automatisch
ausgewählt.

Die anschließende Kandidatenbewertung ergab `00001.mpls` und `00003.mpls` als
Langform-Kandidaten. `00001.mpls` hat nominal 04:07:23.996, enthält aber 100
PlayItems, die auf nur eine eindeutige M2TS-Datei verweisen; die Laufzeit ist
daher mehrdeutig. `00003.mpls` hat nominal 01:32:50.231 und 12 Kapitel. Beide
bleiben Sichtungskandidaten; die Rangfolge ist keine Wahrscheinlichkeit oder
automatische Hauptfilmauswahl. `00010.mpls` mit
Video bleibt trotz 27:08.961 als unterhalb der Langform-Schwelle sichtbar.
Der vollständige Bericht und der Integritätsnachweis stehen im
[Übergabedokument](HANDOFF.md#kandidaten-vorsortierung).

Jede Playlist erhält zusätzlich `Recommended`, `Possible` oder `Unlikely`
mit Gründen, Laufzeit, PlayItems, eindeutigen primären Clips, eindeutigen
aufgelösten M2TS-Dateien, Kapiteln, Audio-/Untertitelvarianten,
Wiederholungsfaktor, Mehrdeutigkeiten und Caveats. `Recommended` verlangt
mindestens 60 Minuten, erkanntes Video, mindestens zwei Kapitel, aufgelöste
M2TS-Referenzen, vollständig bestimmte Videoauflösung und Framerate sowie
keine wiederholten primären PlayItem-Clips. `Unlikely`
kennzeichnet vollständig referenzierte Titel unter 30 Minuten mit Video oder
vollständig untersuchte M2TS-Dateien ohne Video; kurze Filme bleiben möglich.
Alle anderen, insbesondere unvollständige Fälle, sind `Possible`. Der
Wiederholungsfaktor ist PlayItems geteilt durch eindeutige primäre Clip-IDs;
M2TS-Zahlen umfassen auch aufgelöste alternative Winkel. Diese generischen
Grenzen sind keine anhand der Test-ISO kalibrierten Regeln. Mehrere
`Recommended` sind erlaubt; es gibt weder einen Gesamtscore noch eine
automatische Titelauswahl. Audio-/Untertitelvarianten werden anhand
unterschiedlicher MPLS-Deskriptoren einschließlich PID und Codecmerkmalen
gezählt; PIDs können zwischen Clips variieren.

Die dokumentierte Test-ISO-Auswertung ergibt eine `Recommended`-Playlist
(`00003.mpls`), eine `Possible`-Playlist (`00001.mpls`) und zehn
`Unlikely`-Playlists. Das ist eine nachvollziehbare Vorsortierung, keine
automatische Hauptfilmauswahl; der Integritätsnachweis und die Kennzahlen
stehen im [Übergabedokument](HANDOFF.md#hauptfilm-empfehlungen).

Die M2TS-Auswertung wurde am 2026-11-29 erfolgreich mit der vorhandenen
Test-ISO ausgeführt: 12 Playlists, 111 Referenzen und 12 eindeutige M2TS-
Dateien; 12 Video-, 15 Audio- und 12 Untertitel-Stream-Einträge, ohne
Analysefehler. Alle Videoeinträge wurden als H.264/AVC mit 1920×1080
erkannt; 8 von 12 Frameraten sind 24000/1001 fps, bei 4 blieb die Framerate
in der begrenzten Anfangsprobe unbekannt. Audio: Dolby Digital und DTS-HD
Master Audio; Untertitel: Presentation Graphics. Die ISO-Größe, SHA-256,
Änderungsdatum und Attribute blieben unverändert. Details, PIDs, Playlist-
Laufzeiten und Scanbegrenzungen stehen im
[Übergabedokument](HANDOFF.md#M2TS-Validierung-mit-der-Test-ISO). Dieser
Einzeldatenträger ist kein unabhängiger Parservergleich und begründet keine
allgemeine Heuristik.

Der Remux verwendet ein separat installiertes `mkvmerge.exe` aus
MKVToolNix. Er kopiert benötigte Dateien lesend in ein temporäres Verzeichnis
neben dem Ziel und lässt mkvmerge die ausgewählte Playlist, Kapitel und
gewählten Audio-/Untertitelspuren ohne Transcoding muxen. Die fertige Datei
wird auf Video-/Spurzahlen, Kapitelanzahl und Laufzeit geprüft und nicht
überschrieben. ISO und BDMV-Dateien werden nur lesend geöffnet. Unterstützt
werden normale MPLS-Playlists mit M2TS-Clips; Stillstände, Zufallswiedergabe,
alternative Winkel und wechselnde ausgewählte Spuren werden abgelehnt.
MKVToolNix wird wegen seiner GPL-Lizenz nicht mitgeliefert.

Der Prozess verändert die ISO nicht; Zugriff auf die Quelle und Schreibzugriff
auf den benachbarten Arbeitsordner sind erforderlich. Ein UDF-Dateisystem und
die grundlegende BDMV-Struktur sind Voraussetzung, andere ISO-Dateisysteme
werden nicht unterstützt. Der Zugriff auf Programmbinärdateien und
Laufzeitbibliotheken ist nicht Bestandteil der im Bericht aufgeführten
Quelldateien. Beim Betriebssystem oder NAS können Lesezugriffe gegebenenfalls
Zugriffszeitstempel aktualisieren; die Anwendung setzt keine Zeitstempel.
`drive` erwartet den Mountpunkt eines bereits gemounteten Laufwerks;
Geräteerkennung und Mounting sind nicht implementiert.

```sh
dotnet build ER-MKV-Remux.sln
dotnet run --project .\src\ER.MkvRemux.Gui
dotnet run --project src/ER.MkvRemux.Cli -- analyze bdmv /pfad/zur/disc
dotnet run --project src/ER.MkvRemux.Cli -- analyze drive /pfad/zum/mountpunkt
dotnet run --project src/ER.MkvRemux.Cli -- analyze iso /pfad/zur/disc.iso
dotnet run --project src/ER.MkvRemux.Cli -- analyze iso /pfad/zur/disc.iso --verify-hash
dotnet run --project tests/ER.MkvRemux.Tests
```

Build, Paket-Restore und Tests erzeugen selbst Dateien. Wenn lokale
Arbeitsdateien untersagt sind, müssen SDK, Build-Ausgabe, Paket- und
temporäre Verzeichnisse vorab auf den zulässigen Arbeitsordner umgeleitet
werden; `dotnet run` ohne diese Vorkehrungen erfüllt diese Vorgabe nicht.
Die eigentliche ISO-Analyse erzeugt nur den genannten Bericht.

Beispiel für einen isolierten Build und anschließenden ISO-Lauf in PowerShell
mit einem bereits verfügbaren SDK (`$iso` durch den Quellpfad ersetzen):

```powershell
$iso = '\\server\freigabe\film\quelle.iso'
$parent = Split-Path -Parent $iso
if (-not (Test-Path -LiteralPath $parent -PathType Container)) {
    throw 'Das Quellverzeichnis existiert nicht oder ist nicht zugänglich.'
}
$work = Join-Path $parent 'ER-MKV-Remux-Work'
New-Item -ItemType Directory -Force -Path $work | Out-Null
if ((Get-Item -LiteralPath $work -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw 'Das Arbeitsverzeichnis darf kein Verweis sein.'
}
$run = Join-Path $work ('build-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run | Out-Null
$env:TEMP = $run; $env:TMP = $run
$env:DOTNET_CLI_HOME = $run; $env:USERPROFILE = $run; $env:HOME = $run
$env:APPDATA = $run; $env:LOCALAPPDATA = $run
$env:NUGET_PACKAGES = Join-Path $run 'packages'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $run 'http'
$env:NUGET_SCRATCH = Join-Path $run 'scratch'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '0'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
dotnet build .\ER-MKV-Remux.sln --artifacts-path (Join-Path $run 'artifacts') --disable-build-servers -p:UseSharedCompilation=false
if ($LASTEXITCODE -eq 0) {
    dotnet (Join-Path $run 'artifacts\bin\ER.MkvRemux.Tests\debug\ER.MkvRemux.Tests.dll')
    if ($LASTEXITCODE -eq 0) {
        dotnet (Join-Path $run 'artifacts\bin\ER.MkvRemux.Cli\debug\ER.MkvRemux.Cli.dll') analyze iso $iso
    }
}
```

Diese Umgebungsvariablen gelten für die aktuelle PowerShell-Sitzung. SDK und
Arbeitsordner müssen bereits nutzbar sein; Verweise als Arbeitsordner werden
von der ISO-Analyse abgelehnt. Die Build-Verzeichnisse bleiben im Arbeitsordner.

Das veröffentlichte Windows-x64-Paket ist self-contained; eine separate
.NET-Installation ist nicht erforderlich. Für lokale Builds werden ein stabiles
.NET-10-SDK und die unten genannte Logging-Runtime benötigt. ISO oder
BDMV-Verzeichnis auswählen und die Analyse starten. Für eine ISO den Button
„ISO auswählen“ verwenden; für Verzeichnisse den BDMV-Ordner selbst oder
die Disc-Wurzel mit direktem BDMV-Unterordner wählen. Anschließend eine
Playlist und gewünschte Audio- und Untertitel-Deskriptoren ankreuzen sowie
die Zieldatei auswählen. Keine Playlist oder Spur wird automatisch gewählt.
Beim Wechsel der Playlist wird die Spurauswahl zurückgesetzt. Die Auswahl ist
nicht persistent. Als Ziel wird `<ISO-Ordner>\<ISO-Name> - <Playlist>.mkv`
vorgeschlagen; „Ziel auswählen“ ändert es.

Beim Start sucht die GUI `mkvmerge.exe` in dieser Reihenfolge: zuvor
gespeicherter Pfad (`%APPDATA%\ER-MKV-Remux\settings.json`),
Programmverzeichnis, `PATH`, `%ProgramFiles%\MKVToolNix` und
`%ProgramFiles(x86)%\MKVToolNix`, `%LOCALAPPDATA%\Programs\MKVToolNix`,
Scoop sowie MKVToolNix-Einträge der Windows-Deinstallationsliste.
Jeder Kandidat wird mit `mkvmerge --version` geprüft. Die Statuszeile zeigt
Version und Pfad oder „nicht gefunden“ mit dem Link „MKVToolNix
herunterladen“ (<https://mkvtoolnix.download/downloads.html#windows>).
„mkvmerge auswählen“ prüft die gewählte Datei ebenso und speichert sie.
„Remux starten“ ohne mkvmerge bietet die Downloadseite an. Es erfolgt keine
Neukodierung; nur ausgewählte Audio- und Untertitelspuren werden übernommen.
Der Remux kopiert Playlist, Index, Clipinfos und referenzierte M2TS-Dateien
lesend in ein temporäres Verzeichnis neben der Zieldatei. Vorher wird
geprüft, ob auf dem Ziellaufwerk mindestens die doppelte Kopiergröße plus
256 MiB frei sind. Schreibrechte sind nötig. Nach Abschluss, Fehler oder
Abbruch wird dieses Verzeichnis entfernt. Nach einem harten Programmende
(Absturz, Task-Manager) oder wenn ein anderes Programm eine Datei offen
hält, kann ein Ordner `.er-mkv-remux-<Kennung>` neben dem Ziel
zurückbleiben. Er darf von Hand gelöscht werden, sobald kein `mkvmerge.exe`
mehr läuft; die GUI meldet diesen Fall derzeit nicht. Die Zieldatei wird nicht überschrieben; sie erscheint
erst nach erfolgreichem Mux und einer Prüfung mit mkvmerge.

Für den Remux muss die Analyse vollständig erfolgreich sein. Unterstützt
werden normale Playlists ohne Stillstände oder alternative Winkel; ausgewählte
Spuren müssen in jedem PlayItem mit derselben PID und denselben Eigenschaften
vorhanden sein. Abweichungen werden abgelehnt, nicht geraten. Die Anwendung
vergleicht Spurzahlen, Kapitelzahl und Laufzeit (Toleranz zwei Sekunden) mit
dem Analyseergebnis. Fehler oder Warnungen von mkvmerge beenden den Lauf.
Das Ziel darf nicht im Quellverzeichnis liegen. Der Fortschrittsbalken zeigt
beim Kopieren und beim Mux einen Prozentwert. „Abbrechen“ beendet Kopieren
oder mkvmerge (einschließlich Prozessbaum); Zwischen- und Zieldatei werden
dann entfernt. MKVToolNix steht unter GPL Version 2 und wird nicht
mitgeliefert; die Begründung steht in
[STABLE-READINESS](docs/STABLE-READINESS.md#1-mkvmerge-lizenz-und-verteilung).

Ein realer Test mit der manuell gewählten Playlist `00007.mpls` erzeugte
eine MKV mit H.264-Video, der ausgewählten DTS-HD-MA-Audiospur, dem
ausgewählten PGS-Untertitel und einem Kapitel. MKVToolNix erkannte die Datei;
ein VLC-Test mit Dummy-Ausgabe dekodierte das erste Bild. Abbruch während
des Kopierens und während des Mux hinterließ weder Zieldatei noch
Zwischendateien oder mkvmerge-Prozesse. Ein echter Benutzer hat den
vollständigen GUI-Ablauf mit dem Nightly durchgeführt; die MKV enthielt
Video, die gewählten Audio- und Untertitelspuren. Einzelheiten stehen im
[Übergabedokument](HANDOFF.md#stable-vorbereitung-2026-11-30).

Die Tabelle zeigt Zusammenfassungen; der Reiter „Alle Analysedaten (JSON)“
enthält vollständige verfügbare Analyseergebnisse und Fehler. Eine
Teilauswertung bleibt sichtbar und wird ausdrücklich als unvollständig
gemeldet. ISO-Analysen schreiben wie bei der CLI einen Bericht neben der ISO
in `ER-MKV-Remux-Work`, nicht in die ISO selbst. BDMV-Analysen öffnen
Quelldateien nur lesend und schreiben keinen Bericht in das Quellverzeichnis;
anders als bei ISO erfolgt kein vollständiger Prüfsummenvergleich.
Zugriffszeitstempel können durch Betriebssystem oder NAS verändert werden.
Die GUI ist eine lokale Bedienoberfläche, kein Medienplayer.

Benötigt werden ein stabiles .NET-10-SDK und ASP.NET-Core-Runtime 10 für das
`Microsoft.Extensions.Logging`-Konsolenlogging. `global.json` wählt ein
stabiles 10.0-SDK und erlaubt neuere 10.0-Feature-Bands; Preview-SDKs sind
ausgeschlossen. [.NET 10 ist die aktuelle unterstützte LTS-Version](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).

## Grenzen und offene Validierung

Eine belastbare Einzelauswahl des Hauptfilms, vollständige Streamintegritäts-
prüfung und Theme-Engine fehlen. Die Kandidatenliste ist nur eine
Vorsortierung. Validiert ist bisher eine Test-ISO; ein formatbewusster
Vergleich der Originalstreams, weitere Datenträger und Player stehen aus.
Die Stable-Bewertung mit Muss-/Sollte-/Kann-Punkten steht in
[STABLE-READINESS](docs/STABLE-READINESS.md). Es gibt keine Entschlüsselung
oder Kopierschutzumgehung.
Der Lieferumfang und die weiteren Prüfungen stehen in der
[Architektur](docs/arc42/README.md); der [Übergabestand](HANDOFF.md)
beschreibt die nächste Windows-Iteration und die GitHub-Vorbereitung.

## Projektstatus

Stable-Kandidat (Bewertung: Fast Stable), bisher als Nightly-Pre-Release
veröffentlicht; ein Stable-Release ist noch nicht erfolgt. Die Veröffentlichung des
Projektstands als öffentliches GitHub-Repository unter der [MIT-Lizenz](LICENSE)
wurde am 2026-11-29 freigegeben. Das private Projektwissen bleibt getrennt.
Das Neon-Logo liegt als PNG und Windows-Programmsymbol unter `assets/`.
Die CLI stellt das PNG im Ausgabeverzeichnis bereit und verwendet das ICO
als Anwendungssymbol; die Windows-GUI verwendet ebenfalls das ICO.
