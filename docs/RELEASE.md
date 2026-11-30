---
title: "ER-MKV-Remux: Release-Prozess"
schema_version: "1.0"
version: "0.6.0"
last_updated: "2026-11-30T23:55:00Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Release-Prozess

Grundlage sind die [ER-Release-Standards](https://github.com/Eidolf/Knowledge-Platform/blob/main/Standards/RELEASE_STANDARDS.md)
und das [Release-ADR](https://github.com/Eidolf/Knowledge-Platform/blob/main/ADR-Release-Versioning-Strategy.md).
Derzeit existieren keine Stable-Tags; der erste Kandidat des jeweiligen
UTC-Monats ist `YYYY.M.1`. Die Versionsquelle sind ausschließlich gültige
Stable-Git-Tags `vYYYY.M.PATCH`, nicht Dateistand, Nightly oder Release-Datum.
Weitere Stable-Releases im selben UTC-Monat erhöhen den höchsten PATCH um 1;
ein neuer UTC-Monat beginnt bei 1. Ein Stable-Tag aus einem zukünftigen Monat
führt zum Fehler statt zu einer rückwärts laufenden Version.

## Ablauf

- CI baut bei Push auf `main` und Pull Requests unter Windows die gesamte
  Solution und führt die Anwendungstests und Versionstests aus.
- Nach Integration dieser Änderung hat der Release-Workflow keinen Zeitplan.
  Er wird unter **Actions → Nightly und Stable Release → Run workflow** mit
  `nightly` oder `stable` bewusst manuell gestartet. Nur `main` ist zulässig;
  `main` muss der Default-Branch sein. Ein Pull Request startet CI, erstellt
  aber weder ein Nightly noch einen Tag oder ein Release. Nach Review und
  Integration kann ein Nightly bei Bedarf manuell veröffentlicht werden.
  Bis zur Integration gilt der Zeitplan auf `main` weiterhin.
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

## Stable-Abnahme

Der erste Stable wird erst gestartet, wenn die Muss-Punkte im
[Stable-Readiness-Review](STABLE-READINESS.md#muss-vor-stable) erfüllt und
im Übergabedokument festgehalten sind:

1. Der aktuelle Stand ist committet, auf `main` integriert und als Nightly
   veröffentlicht.
2. Dieses Nightly wurde gemäß [Testplan](NIGHTLY-TESTPLAN.md) von einem
   Benutzer in der GUI durchlaufen, einschließlich Abbrechen und gemessener
   Analysedauer.
3. Die automatische Erkennung einer regulär installierten MKVToolNix-Version
   ist bestätigt.
4. Ein Remux der empfohlenen Hauptfilm-Playlist `00003.mpls` wurde mit
   sichtbarer und hörbarer Wiedergabe protokolliert.
5. Seit dem abgenommenen Nightly gibt es auf `main` nur reine
   Doku-Commits außerhalb des Pakets. Der Stable-Workflow baut den aktuellen `main`-Stand und ist
   nicht an ein bestimmtes Nightly gebunden; vor dem Start mit
   `git diff --name-only <Nightly-Tag> origin/main` alle Änderungen prüfen;
   insbesondere müssen Paket-README, Lizenzen, Assets, Build- und
   Workflowdateien unverändert sein.

Die Release Notes des Stable nennen die bekannten Einschränkungen aus dem
[Review](STABLE-READINESS.md#bekannte-einschränkungen-für-release-notes)
(keine Winkel, keine Zufallswiedergabe oder wechselnden PIDs, keine
Entschlüsselung, mkvmerge separat, mkvmerge-Warnungen brechen ab, bisher
eine validierte Disc). Der feste Notes-Text in `release.yml` nennt diese
Punkte; die übrigen Einschränkungen sind vor der Freigabe zu prüfen.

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

Windows x64, stabiles .NET-10-SDK, Python 3, Git und PowerShell 7 (`pwsh`,
wie im Workflow) sind erforderlich. Unter Windows PowerShell 5.1 bricht das
Skript ab, weil es die normale stderr-Ausgabe von `unittest` als Fehler
wertet. Das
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
auf dem damaligen reinen Analysestand, der noch keinen Remux enthielt; `latest` blieb
unverändert.

Das Remux-Nightly
[`v2026.11.1-nightly.20261130.1918.46493753178.1`](https://github.com/Eidolf/ER-MKV-Remux/releases/tag/v2026.11.1-nightly.20261130.1918.46493753178.1)
wurde am 2026-11-30 aus Commit
[`00fef99`](https://github.com/Eidolf/ER-MKV-Remux/commit/00fef9992e6a498bd25f7a3eafd9da6f81dc60de)
als Pre-Release veröffentlicht. Der zugehörige
[Workflow-Lauf](https://github.com/Eidolf/ER-MKV-Remux/actions/runs/46493753178)
baute, testete, paketierte und veröffentlichte erfolgreich. Das Windows-x64-
ZIP `ER-MKV-Remux-2026.11.1-nightly.20261130.1918.46493753178.1-win-x64.zip`
ist 51.896.371 Bytes groß und enthält 284 Dateien ohne PDB-Symbole.
SHA-256:
`DDE8368DDA7C5D576A6A6BB5DB5CB7392EE398423979DCEE6128A95AE80C0C6F`.
Der veröffentlichte Download stimmte mit der SHA-256-Datei überein; die
entpackte GUI startete. Es wurde kein Stable-Release erstellt und `latest`
blieb unverändert. Laut Rückmeldung vom 2026-11-30 hat ein Benutzer das
damals aktuelle Remux-Nightly in der GUI erfolgreich vom ISO-Auswählen bis
zur fertigen MKV mit Video, gewählten Audio- und Untertitelspuren getestet.
Der danach geänderte Stand (Erkennung, Abbruch, Fortschritt, schnellere
Analyse) wurde danach veröffentlicht:
[`v2026.11.1-nightly.20261130.2254.46531555807.1`](https://github.com/Eidolf/ER-MKV-Remux/releases/tag/v2026.11.1-nightly.20261130.2254.46531555807.1)
aus `3da291e`. Der [Release-Lauf](https://github.com/Eidolf/ER-MKV-Remux/actions/runs/46531555807)
und die [CI](https://github.com/Eidolf/ER-MKV-Remux/actions/runs/46531520481)
waren erfolgreich; laut dokumentierter Paketprüfung stimmte der ZIP-Hash
mit dem Asset überein und die GUI startete. Der frühere Benutzertest
betraf das Remux-Nightly, nicht nachweislich dieses aktualisierte Paket.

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
