---
title: "ER-MKV-Remux: Bedienung und Entwicklung"
schema_version: "1.0"
version: "0.1.0"
last_updated: "2026-12-01T01:26:28Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Bedienung und Entwicklung

## GUI: Quelle und Analyse

Das Windows-x64-Paket wie im [Release-Prozess](RELEASE.md#paket-und-start)
beschrieben herunterladen, prüfen, außerhalb der Medienquelle entpacken und
`ER.MkvRemux.Gui.exe` starten. Ein separates .NET ist für das Paket nicht nötig.
Es ist nicht signiert.

Mit „ISO auswählen“ eine UDF-ISO wählen oder mit „BDMV auswählen“ den
BDMV-Ordner selbst beziehungsweise die Disc-Wurzel mit direktem
BDMV-Unterordner. Die Quellen müssen bereits entschlüsselt sein. Die Analyse
öffnet Quelldateien lesend; das Betriebssystem oder NAS kann dabei
Zugriffszeitstempel aktualisieren.

Bei ISO-Quellen benötigt die Anwendung Schreibzugriff auf
`ER-MKV-Remux-Work` neben der ISO. Pro Lauf wird dort ein neuer JSON-Bericht
angelegt; vorhandene Berichte werden nicht überschrieben. Ein fehlendes
Quellverzeichnis wird nicht angelegt. Schlägt das Anlegen des Arbeitsordners
fehl, kann kein Bericht erstellt werden; die CLI gibt den Fehler auf stderr
aus. Die GUI-Analyse von BDMV-Verzeichnissen schreibt keinen Bericht in das
Quellverzeichnis und führt keinen vollständigen Prüfsummenvergleich durch.

Standardmäßig vergleicht die ISO-Analyse Größe, Änderungsdatum und Attribute
vor und nach dem Lauf. Für einen vollständigen SHA-256-Vergleich die Checkbox
„Vollständige SHA-256-Prüfung (langsam)“ setzen: Die ISO wird dann zusätzlich
zweimal vollständig gelesen. Der Bericht nennt die Prüfung in
`IntegrityCheck`; bei einem Fehler ist die Unverändertheit nicht automatisch
nachgewiesen. Die GUI zeigt bei den optionalen Hashläufen Byte- und
Prozentfortschritt; die Prozentzahl gilt jeweils nur für diesen Hashlauf,
nicht für die Gesamtanalyse.

Die Tabelle zeigt Playlists und begründete Empfehlungen. Die Auswahl bleibt
beim Benutzer; eine Empfehlung oder begrenzte Streamprobe beweist weder
Abspielbarkeit noch vollständige Streamintegrität. Der Reiter „Alle
Analysedaten (JSON)“ zeigt verfügbare Details und Fehler; unvollständige
Ergebnisse werden entsprechend gekennzeichnet. Die
[Architektur](arc42/README.md) beschreibt die Analysegrenzen.

## GUI: Remux

1. Nach vollständig erfolgreicher Analyse eine Playlist sowie gewünschte
   Audio- und Untertitel-Deskriptoren auswählen. Beim Playlistwechsel wird die
   Spurauswahl zurückgesetzt; die Auswahl ist nicht persistent.
2. `mkvmerge.exe` aus [MKVToolNix](https://mkvtoolnix.download/downloads.html#windows)
   bereitstellen. Die Statuszeile zeigt die erkannte Version und den Pfad.
   Alternativ „mkvmerge auswählen“ verwenden; die Datei wird geprüft und der
   Pfad in `%APPDATA%\ER-MKV-Remux\settings.json` gespeichert.
3. Die vorgeschlagene Zieldatei prüfen oder über „Ziel auswählen“ eine
   `.mkv` außerhalb der Quelle wählen. Für ISO-Quellen lautet der Vorschlag
   `<ISO-Ordner>\<ISO-Name> - <Playlist>.mkv`.
4. „Remux starten“ wählen. Kopieren und Mux zeigen Prozentfortschritt;
   „Abbrechen“ beendet den Vorgang einschließlich des mkvmerge-Prozessbaums.

Die GUI sucht mkvmerge beim Start in dieser Reihenfolge: gespeicherter Pfad,
Programmverzeichnis, `PATH`, `%ProgramFiles%\MKVToolNix`,
`%ProgramFiles(x86)%\MKVToolNix`, `%LOCALAPPDATA%\Programs\MKVToolNix`,
Scoop und MKVToolNix-Einträge der Windows-Deinstallationsliste. Kandidaten
werden mit `mkvmerge --version` geprüft. Ohne Fund zeigt die GUI einen
Downloadlink; eine portable Installation an einem anderen Ort kann manuell
ausgewählt werden.

Für den Remux muss auf dem Ziel ausreichend Platz für die doppelte Größe der
zu kopierenden Dateien plus 256 MiB frei sein. Die Anwendung kopiert
benötigte Dateien in einen temporären Ordner neben dem Ziel und prüft das
Ergebnis mit mkvmerge auf Spuren, Kapitelzahl und Laufzeit (Toleranz zwei
Sekunden). Vorhandene Zieldateien werden nicht überschrieben; die Ziel-MKV
erscheint erst nach erfolgreichem Mux und Prüfung.

Unterstützt werden normale MPLS-Playlists mit M2TS-Clips. Stillstände,
Zufallswiedergabe, alternative Winkel, andere Clipformate und über PlayItems
wechselnde ausgewählte Spuren werden abgelehnt. Ausgewählte Spuren müssen in
jedem PlayItem mit derselben PID und denselben Eigenschaften vorhanden sein.
Auch mkvmerge-Warnungen brechen den Remux ab. Die Prüfung ersetzt keinen
formatbewussten Streamvergleich oder eine Player-Abnahme.

Nach Abschluss, Fehler oder Abbruch wird der temporäre Ordner
`.er-mkv-remux-<Kennung>` normalerweise entfernt. Nach hartem Programmende
oder bei gesperrten Dateien kann er zurückbleiben; die GUI meldet dies nicht
zuverlässig. Erst wenn kein zugehöriges `mkvmerge.exe` mehr läuft, darf der
Ordner manuell entfernt werden. Einzelheiten und Einschränkungen stehen im
[Abbruchreview](STABLE-READINESS.md#8-review-abbruchpfad).

## CLI und lokaler Build

Für lokale Builds werden ein stabiles .NET-10-SDK und ASP.NET-Core-Runtime 10
für das Konsolenlogging benötigt. `global.json` erlaubt neuere 10.0-Feature-Bands,
aber keine Preview-SDKs. Die CLI analysiert, sie remuxt nicht. Bei `bdmv` und
`drive` prüft sie nur die Struktur und listet ungeprüfte Playlist-Dateinamen;
`drive` benötigt einen bereits vom Betriebssystem gemounteten Pfad.
Geräteerkennung und Mounting sind nicht implementiert.

Im Projektverzeichnis, unter Windows beispielsweise:

```powershell
dotnet build .\ER-MKV-Remux.sln
dotnet run --project .\src\ER.MkvRemux.Gui
dotnet run --project .\src\ER.MkvRemux.Cli -- analyze bdmv 'X:\BDMV'
dotnet run --project .\src\ER.MkvRemux.Cli -- analyze drive 'X:\'
dotnet run --project .\src\ER.MkvRemux.Cli -- analyze iso 'C:\Medien\quelle.iso'
dotnet run --project .\src\ER.MkvRemux.Cli -- analyze iso 'C:\Medien\quelle.iso' --verify-hash
dotnet run --project .\tests\ER.MkvRemux.Tests
```

Pfade durch eigene Quellen ersetzen. Für ISO wertet die CLI zusätzlich
Playlist- und M2TS-Metadaten aus und erzeugt den Bericht neben der ISO.
Die Verzeichnis-Strukturprüfung beweist weder gültige oder entschlüsselte
Inhalte noch die Eignung für einen Remux.

## Isolierter Build und ISO-Lauf

Build, Paket-Restore und Tests erzeugen selbst Dateien. Wenn lokale
Arbeitsdateien untersagt sind, müssen SDK, Build-Ausgabe, Paket- und temporäre
Verzeichnisse vorab auf den zulässigen Arbeitsordner umgeleitet werden;
`dotnet run` ohne diese Vorkehrungen erfüllt diese Vorgabe nicht.

Beispiel in PowerShell mit einem bereits verfügbaren SDK (`$iso` durch den
Quellpfad ersetzen):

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

Die Umgebungsvariablen gelten für die aktuelle PowerShell-Sitzung. SDK und
Arbeitsordner müssen bereits nutzbar sein; Verweise als Arbeitsordner werden
von der ISO-Analyse abgelehnt. Die Build-Verzeichnisse bleiben im Arbeitsordner.
