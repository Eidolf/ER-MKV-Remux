---
title: "ER-MKV-Remux: Release-Prozess"
schema_version: "1.0"
version: "0.2.0"
last_updated: "2026-11-30T18:48:00Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Release-Prozess

Grundlage sind die [ER-Release-Standards](https://github.com/Eidolf/Knowledge-Platform/blob/main/Standards/RELEASE_STANDARDS.md)
und das [Release-ADR](https://github.com/Eidolf/Knowledge-Platform/blob/main/ADR-Release-Versioning-Strategy.md).
Zum Cutover existieren keine Stable-Tags; der erste Kandidat des jeweiligen
UTC-Monats ist `YYYY.M.1`. Die Versionsquelle sind ausschließlich gültige
Stable-Git-Tags `vYYYY.M.PATCH`, nicht Dateistand, Nightly oder Release-Datum.
Weitere Stable-Releases im selben UTC-Monat erhöhen den höchsten PATCH um 1;
ein neuer UTC-Monat beginnt bei 1. Ein Stable-Tag aus einem zukünftigen Monat
führt zum Fehler statt zu einer rückwärts laufenden Version.

## Ablauf

- CI baut bei Push auf `main` und Pull Requests unter Windows die gesamte
  Solution und führt die Anwendungstests und Versionstests aus.
- Der Release-Workflow läuft täglich um 02:17 UTC als Nightly und kann unter
  **Actions → Nightly und Stable Release → Run workflow** mit `nightly` oder
  `stable` manuell gestartet werden. Nur `main` ist zulässig; `main` muss der
  Default-Branch sein.
- Ein Nightly nutzt den nächsten Stable-Kandidaten, UTC-Zeit und zur
  Eindeutigkeit Run-ID und Laufversuch: beispielsweise
  `v2026.11.1-nightly.20261130.0000.12345.1`. Wiederholte Nightlies erhöhen
  den Stable-PATCH nicht. Ein Stable-Release erhält `vYYYY.M.PATCH`.
- Releases werden serialisiert. Nach Build und Tests wird die Stable-Basis
  erneut geprüft. Bei zwischenzeitlich geändertem Kandidaten oder UTC-Monat
  bricht der Lauf vor dem Tag ab. Ein vorhandener Tag wird nicht überschrieben.
- Erst nach erfolgreichem vollständigem Build, Tests und Paketierung werden
  Tag und GitHub Release erstellt. Nightly ist ein **Pre-Release** mit
  `latest=false`; nur Stable ist kein Pre-Release und setzt `latest=true`.
  GitHub-generierte Release Notes und die Paketdateien gehören zum Release.
- Ein Stable-Start ist eine bewusste Freigabe. Vorher das betreffende Nightly
  und den Commit prüfen, insbesondere den [Testplan](NIGHTLY-TESTPLAN.md)
  durchführen; der Workflow führt keinen Realmedientest aus.

Der `VERSION.txt`-Wert und die .NET-Informationsversion enthalten die
vollständige Release-Version. Die numerische .NET-Assembly-/Dateiversion
verwendet den Stable-Kandidaten: Der ER-Nightly-Zeitstempel kann führende
Nullen enthalten und ist deshalb keine gültige NuGet-SemVer-Versionsangabe.
Es gibt keine durch Nightlies veränderte Versionsdatei im Repository.

## Paket und Start

Release-Assets:

```text
ER-MKV-Remux-<VERSION>-win-x64.zip
ER-MKV-Remux-<VERSION>-win-x64.zip.sha256
```

Das ZIP enthält im Wurzelverzeichnis `ER.MkvRemux.Gui.exe`,
`ER.MkvRemux.Gui.dll`, weitere Anwendungs-, DiscUtils- und .NET-Runtime-Dateien,
`VERSION.txt`, `README.txt`, `LICENSE` und Lizenzhinweise unter `licenses`.
Das Paket ist self-contained für
Windows x64; weder .NET-SDK noch Desktop-Runtime müssen separat installiert
werden. PDB-Debugsymbole, Tests und CLI-Entwicklungsartefakte sind nicht
enthalten. `mkvmerge.exe` aus MKVToolNix ist nicht enthalten und wird für den
Remux separat benötigt. Das Paket wird nicht signiert. Auf der GitHub-Seite **Releases** das
gewünschte Nightly öffnen, ZIP und SHA-256-Datei herunterladen und vergleichen:

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath 'C:\Downloads\ER-MKV-Remux-<VERSION>-win-x64.zip'
Get-Content -LiteralPath 'C:\Downloads\ER-MKV-Remux-<VERSION>-win-x64.zip.sha256'
```

Die Hashwerte müssen übereinstimmen. Das ZIP vollständig außerhalb der
Medienquelle entpacken und `ER.MkvRemux.Gui.exe` starten. Ein Hashvergleich
erkennt Übertragungsfehler, ersetzt aber keine digitale Signatur.

## Lokale Reproduktion

Windows x64, stabiles .NET-10-SDK, Python 3 und Git sind erforderlich. Das
Ausgabeverzeichnis muss noch nicht existieren und darf nicht in einer
Medienquelle liegen:

```powershell
$version = python .\scripts\release_version.py --type nightly --run-id 123 --attempt 1
.\scripts\build-release.ps1 -Version $version -OutputDirectory 'C:\Temp\er-mkv-release-test'
```

Das Skript baut die Solution, führt alle Tests aus und veröffentlicht erst
danach die GUI. Es erzeugt das ZIP, die SHA-256-Datei und das entpackte
`package`-Verzeichnis. Das lokale Paket ist kein GitHub Release und erstellt
keinen Tag. Paket-Restore benötigt Netzwerkzugriff.

Am 2026-11-30 wurde der Ablauf unter Windows mit .NET SDK 10.0.404 lokal
ausgeführt: Build und Tests bestanden; ZIP-Prüfsumme, Paketinhalt und
Versionsmetadaten stimmten. Die PDB-Debugsymbole werden beim Paketieren
entfernt und geprüft. Die GUI startete aus dem entpackten Paket ohne gesetztes
`DOTNET_ROOT`. Das war kein GitHub-Lauf und kein Realmedientest.

Die ersten beiden GitHub-Nightlies
[`v2026.11.1-nightly.20261130.0051.46331318954.1`](https://github.com/Eidolf/ER-MKV-Remux/releases/tag/v2026.11.1-nightly.20261130.0051.46331318954.1)
und
[`v2026.11.1-nightly.20261130.1137.46411065632.1`](https://github.com/Eidolf/ER-MKV-Remux/releases/tag/v2026.11.1-nightly.20261130.1137.46411065632.1)
wurden am 2026-11-30 erfolgreich als Pre-Releases erstellt. Beide basieren
auf dem damaligen Analyseprototyp ohne Remux-Implementierung; `latest` blieb
unverändert. Das vorliegende Remux-Nightly wird nach dem erfolgreichen
Build-/Testlauf separat dokumentiert.

## Fehler und Wiederherstellung

Ein Fehler vor dem Push des Tags erzeugt kein Release. Ist der Tag bereits
gepusht, die GitHub-Release-Erstellung aber fehlgeschlagen, bleibt er
unverändert bestehen. Laufprotokoll, Commit, Version und das zugehörige
Workflow-Artefakt prüfen und das Release für **denselben** Tag mit genau diesem
Paket und Hash gezielt vervollständigen. Nightly bleibt Pre-Release und darf
`latest` nicht setzen; Stable allein darf `latest` setzen. Bei einem Stable
nicht einfach den Workflow erneut starten: Der existierende Stable-Tag würde
bereits als Baseline zählen. Tags und veröffentlichte Stable-Artefakte weder
löschen noch verschieben; bei falschem Release den Fehler dokumentieren und
einen neuen Stable-Kandidaten veröffentlichen.

Eine Workflow-Datei im lokalen Arbeitsbaum ist noch keine GitHub-Action:
Sie muss überprüft und nach `main` integriert werden. Erst ein erfolgreicher
GitHub-Lauf mit sichtbarem Release und geprüftem Download bestätigt die
Veröffentlichung.
