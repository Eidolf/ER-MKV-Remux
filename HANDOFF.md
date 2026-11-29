---
title: "ER-MKV-Remux: Übergabe Linux zu Windows"
schema_version: "1.0"
version: "0.2.0"
last_updated: "2026-11-29T10:33:48Z"
tier: 5
ai_usage: "allowed"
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

- Parser, Muxer, GUI-Technologie, Hauptfilmheuristik, Zielplattformen
  und Produktreleasefreigabe sind offen. Öffentliches Hosting und MIT-Lizenz
  wurden am 2026-11-29 freigegeben.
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

## Git- und Veröffentlichungsstand

Der initiale Projektcommit ist `758fcd5`. Der Projektstand wird mit Freigabe
vom 2026-11-29 öffentlich unter [MIT](LICENSE) bereitgestellt. Die private
KnowledgeBase gehört nicht zu diesem Repository und wird separat gepflegt.
Es gibt keine Produktreleases oder Release-Tags.

Vor einem Commit oder Upload den aktuellen Status mit
`git status --short --untracked-files=all` prüfen.
`bin/`, `obj/`, ISO-, MKV- und M2TS-Dateien werden ignoriert; dies ersetzt
keine Prüfung auf andere Medien, Geheimnisse, Rechte oder private Inhalte.
Nur ausdrücklich freigegebene Projektinhalte veröffentlichen; Medien,
Schlüssel und private KnowledgeBase-Inhalte bleiben ausgeschlossen.
