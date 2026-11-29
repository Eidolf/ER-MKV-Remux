---
title: "ER-MKV-Remux: Übergabe Linux zu Windows"
schema_version: "1.0"
version: "0.1.1"
last_updated: "2026-11-29T10:30:50Z"
tier: 2
ai_usage: "selective"
status: "draft"
---

# Übergabe Linux zu Windows

## Stand

Findungs- und Konzeptphase, kein Release. Die .NET-10-CLI erkennt grundlegende
BDMV-Verzeichnisstrukturen und listet Playlist-Dateinamen als ungeprüfte
Kandidaten. Sie liest keine Playlist-Inhalte. ISO-Dateien werden nicht direkt
analysiert; `drive` benötigt einen bereits gemounteten Pfad. Hauptfilm,
Spuren, Kapitel, MKV-Erzeugung, Fortschritt, GUI und Themes sind nicht
implementiert. Der Inhaltsprovider ist nur eine vorbereitende Schnittstelle;
Entschlüsselung und Schlüsselverwaltung fehlen bewusst.

Am 2026-11-29 bestanden unter Linux Build und das vorhandene Testprogramm mit
dem stabilen SDK 10.0.404. Die Tests verwenden synthetische Dateien, keine
realen Medien. Die SDK-Installation dieser Sitzung liegt außerhalb des
Projekts und wird nicht mit übertragen. Windows, echte Medien, Verlustfreiheit
und VLC-/MPC-HC-Wiedergabe sind nicht geprüft.

## Offene Entscheidungen und Risiken

- Parser, Muxer, GUI-Technologie, Hauptfilmheuristik, Zielplattformen,
  Lizenz, Hosting-Sichtbarkeit und Releasefreigabe sind offen.
- Playlists können alternative Fassungen und verzweigte Clips enthalten;
  Dateinamen oder Länge allein belegen keinen Hauptfilm. Die vorhandene
  Strukturerkennung beweist keine Gültigkeit oder Entschlüsselung.
- Zeitstempel, Kapitel, Mehrfachspuren, Container-Framing und Codecunterstützung
  können Qualität und Playerkompatibilität beeinflussen. Die Verträge für
  Quellen und Remux sind nicht anhand eines Backends validiert.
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

2. Mit realen, rechtmäßig nutzbaren und **bereits entschlüsselten** Medien
   einen begrenzten Playlist-/Clipanalyse-Machbarkeitsnachweis planen.
   BDMV-Verzeichnis und, soweit bereits verfügbar, vom Betriebssystem
   gemountetes ISO bzw. Laufwerk prüfen; keine Umgehung oder Entschlüsselung
   vornehmen. Die bestehende CLI prüft dabei lediglich die Struktur:

   ```powershell
   dotnet run --project .\src\ER.MkvRemux.Cli -- analyze bdmv 'X:\BDMV'
   ```

   Den Beispielpfad durch einen eigenen, lesbaren Pfad ersetzen. Für einen
   gemounteten Datenträger kann `drive` mit dessen Mountpunkt verwendet
   werden. Direkter ISO-Zugriff und Geräteerkennung existieren noch nicht.
3. Unabhängig bekannte Erwartungen für Dauer, Clipreihenfolge, Spuren und
   Kapitel festhalten; Mehrfachfassungen, Seamless Branching sowie fehlerhafte
   und nicht lesbare Quellen berücksichtigen. Ein Vergleichskonzept und
   Eignung möglicher Werkzeuge dokumentieren, bevor eine Auswahl getroffen
   wird. Testmedien und persönliche Pfade nicht ins Repository übernehmen.

Weitere Details und Releasevorgaben: [Architektur](docs/arc42/README.md).

## Git- und Upload-Stand

Inventar vom 2026-11-29 vor dem initialen Projektcommit: Das lokale
Git-Repository hatte weder Commit noch Remote oder Release. Die folgenden
18 Projektdateien waren unversioniert und bilden den initialen Commitumfang:

```text
.gitignore
AGENTS.md
CHANGELOG.md
ER-MKV-Remux.sln
HANDOFF.md
README.md
docs/arc42/README.md
global.json
src/ER.MkvRemux.Application/ER.MkvRemux.Application.csproj
src/ER.MkvRemux.Application/SourceAnalysis.cs
src/ER.MkvRemux.Cli/ER.MkvRemux.Cli.csproj
src/ER.MkvRemux.Cli/Program.cs
src/ER.MkvRemux.Domain/DiscSource.cs
src/ER.MkvRemux.Domain/ER.MkvRemux.Domain.csproj
src/ER.MkvRemux.Infrastructure/DirectorySourceAnalyzer.cs
src/ER.MkvRemux.Infrastructure/ER.MkvRemux.Infrastructure.csproj
tests/ER.MkvRemux.Tests/ER.MkvRemux.Tests.csproj
tests/ER.MkvRemux.Tests/Program.cs
```

In der **separaten** privaten KnowledgeBase sind `AI/PROJECT_CATALOG.md`,
`Human/Portfolio.md`, `Human/Projects.md` und `README.md` geändert; die sechs
Dateien unter `Projects/ER-MKV-Remux/` sind dort unversioniert. Diese
Änderungen gehören nicht zum Projektrepository und müssen gesondert geprüft
und gesichert werden. Die KnowledgeBase und die in Projektdateien verwendeten
Geschwister-Links sind nicht Bestandteil eines Projektuploads.

Vor einem Commit oder Upload den aktuellen Status erneut mit
`git status --short --untracked-files=all` in **beiden** Repositories prüfen.
`bin/`, `obj/`, ISO-, MKV- und M2TS-Dateien werden ignoriert; dies ersetzt
keine Prüfung auf andere Medien, Geheimnisse, Rechte oder private Inhalte.
Projektdateien sind Tier 2: nur nach Prüfung von Ziel, Zugriff und Inhalt in
einen entsprechend geschützten privaten Speicher übertragen; eine öffentliche
Veröffentlichung erfordert gesonderte Freigabe. Lizenzentscheidung und
`LICENSE` fehlen. Kein Remote, Push, Tag oder Release wurde angelegt.

Vorschlag für den initialen Projektcommit nach Prüfung:

```text
feat: initialize remux concept and source inspection

Document the Windows handoff and open architecture decisions.

Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>
```
