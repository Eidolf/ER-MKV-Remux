---
title: "ER-MKV-Remux: Architektur"
schema_version: "1.0"
version: "0.3.0"
last_updated: "2026-11-29T10:33:48Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Architekturentwurf

## 1. Ziele und Anforderungen

Eine Anwendung soll den Hauptfilm einer bereits entschlüsselten Blu-ray-ISO,
eines BDMV-Verzeichnisses oder eines physischen Laufwerks erkennen und
ausgewählte Originalspuren und Kapitel ohne Transcoding in MKV übertragen.
Mehrere Audio- und Untertitelspuren, Fortschritt und Fehlerprotokollierung
sind vorgesehen. VLC und MPC-HC sind Zielplayer. Bitidentität ist nur soweit
technisch möglich anzustreben: Container-Framing und für MKV notwendige
Bitstream-Anpassungen sind getrennt von einer Neukodierung zu bewerten.

Nichtziele V1: Encoding jeglicher Art, MP4/AVI, Streaming, Menüexport, BD-J,
Batch, UHD-Spezialfunktionen, Kopierschutzumgehung, AACS-/BD+-Entschlüsselung.

## 2. Randbedingungen und Kontext

.NET 10 ist die aktuelle unterstützte LTS-Version; .NET 9 ist seit 10.11.2026
außerhalb des Supports. Stabile SDKs der 10.0-Reihe werden über `global.json`
verwendet; Preview-SDKs sind ausgeschlossen.
Quellen müssen für V1 bereits entschlüsselt sein. Die Anwendung darf keine
Annahme treffen, dass dies für zukünftige Quellen dauerhaft gilt. Das Projekt
steht unter MIT. Zielplattformen, GUI-Framework und Remux-Backend sind offen; Nutzungsrechte,
Sicherheitsstand, Wartbarkeit und Lizenz kompatibler Abhängigkeiten sind vor
deren Wahl zu prüfen.

## 3. Lösungsstrategie und Bausteine

- **Domain:** Quelltyp und Ergebnis der Strukturprüfung.
- **Application:** Analysevertrag sowie vorbereitende Verträge für
  Inhaltszugriff und MKV-Ausgabe; keine Muxerimplementierung.
- **Infrastructure:** dateibasierte BDMV-Strukturerkennung.
- **CLI:** vorläufiger Einstieg, Diagnose über Microsoft.Extensions.Logging.
  Ein physisches Laufwerk muss vom OS gemountet sein.
- **Tests:** eigenständig ausführbare, synthetische Struktur- und Fehlerfälle.

Die aktuelle Prüfung verlangt `index.bdmv`, `MovieObject.bdmv` sowie die
Verzeichnisse `PLAYLIST`, `STREAM` und `CLIPINF`, ohne Groß-/Kleinschreibung
zu unterscheiden. Mehrdeutige Struktureinträge werden abgelehnt. Die CLI
listet MPLS-Dateinamen deterministisch als Kandidaten, ohne die Dateien zu
öffnen oder deren Gültigkeit zu behaupten. Leere Verzeichnisse werden gemeldet,
nicht als abspielbare Disc bestätigt. Es gibt keine Parser- oder
Konsistenzprüfung der Dateien.

## Einordnung und nächste Iteration

Der Stand ist ein Struktur-Prototyp in der Findungs- und Konzeptphase, kein
Remuxer. Die aktuelle Ausbaustufe behebt das nicht mehr unterstützte
Frameworkziel und macht vorhandene Playlist-Kandidaten sichtbar. Sie benötigt
keine neue Medienbibliothek und wählt keinen Hauptfilm anhand von Dateinamen.

Als nächster fachlicher Schritt ist unter Windows ein begrenzter
Machbarkeitsnachweis zur Playlist-/Clipanalyse mit realen, rechtmäßig
nutzbaren und bereits entschlüsselten Testmedien vorgesehen. Er muss Dauer,
Clipreihenfolge, Spuren, Kapitel und Fehlermeldungen
gegen bekannte Erwartungswerte prüfen, insbesondere bei Mehrfachversionen und
Seamless Branching. Erst die Ergebnisse sollen die Entscheidung zwischen
einer Bibliothek, einem externen Werkzeug und eigener Analyse ermöglichen.
Ohne reale Testmedien ist eine Auswahl oder belastbare Hauptfilmheuristik
verfrüht. Die konkreten Übergabeschritte stehen im [Übergabedokument](../../HANDOFF.md).

[libbluray](https://www.videolan.org/developers/libbluray.html) nennt
Playlist-Parsing und LGPL als Eigenschaften; [mkvmerge](https://mkvtoolnix.download/doc/mkvmerge.html)
beschreibt das Muxen ausgewählter Spuren und das Lesen von Kapiteln aus
unverschlüsselten Blu-ray-Playlists. Das sind Untersuchungskandidaten, keine
getestete Lösung oder Abhängigkeitsentscheidung. Eignung für Clip-Zusammenbau,
alle benötigten Formate, Fortschritt, Verteilung, Lizenzen und unveränderte
Streams muss gesondert nachgewiesen werden.

## 4. Laufzeit und Erweiterungspunkt

Heute: CLI → `ISourceAnalyzer` → Dateisystemprüfung → Strukturübersicht oder
expliziter Fehler. ISO-Direktzugriff wird als nicht unterstützt gemeldet.

Geplant: Quelle öffnen → Playlist-/Clip-Metadaten analysieren → Hauptfilm
vorschlagen → Benutzer wählt Spuren → Kapitel und gewählte Streams kopieren
→ MKV fertigstellen. Abbruch, Fehler, Teiloutput und Fortschritt müssen vor
Implementierung spezifiziert werden; fehlgeschlagene Läufe dürfen keinen
erfolgreichen Abschluss vortäuschen.

`ISourceContentProvider` öffnet künftig eine explizit freizugebende
`ISourceContentSession`, deren `OpenReadAsync` Inhaltsstreams liefert und
deren Lebensdauer über `IAsyncDisposable` begrenzt ist. Provider können später
auch anders geschützte Inhalte bereitstellen; Schlüssel oder
Entschlüsselungslogik gehören nicht in den Remux-Kern. Der Vertrag ist
vorbereitend und wird derzeit nicht aufgerufen. Vor Verwendung müssen
Pfadvalidierung, Schutzstatus, Fehler, Berechtigungen und tatsächliche
Backend-Anforderungen festgelegt und getestet werden. V1 darf geschützte oder
nicht lesbare Inhalte nicht als erfolgreich verarbeitet ausgeben.

`IMkvRemuxer` und `RemuxRequest` sind Platzhalter für die künftige
Orchestrierung, kein zugesagtes vollständiges Medienmodell. Die konkrete
Backend-Schnittstelle muss Streamidentität, Playlists/Seamless Branching,
Zeitstempel, Kapitel, Mehrfachspuren und Containerkompatibilität abdecken.
Kein Transcoding-Fallback.

## 5. Verteilung und Querschnitt

Aktuell lokales .NET-Konsolenprogramm; Installationspakete, unterstützte
Betriebssysteme und persistente Logs sind offen. Keine Netzwerkkommunikation
oder externe Medienwerkzeuge implementiert. Die CLI schreibt Fehler nach
stderr und vermeidet die Ausgabe von Pfaden im Fehlerlog; erfolgreiche Analyse
zeigt den gewählten BDMV-Pfad.

Eine spätere GUI muss den [Theme-Engine-Vertrag](https://github.com/Eidolf/ER-DesignSystem/blob/main/THEME_ENGINE.md)
erfüllen: mehrere Themes, Light/Dark, Systemmodus, vollständige semantische
Tokens, zugängliche Auswahl und Laufzeitwechsel. Es gibt derzeit keine UI oder
implementierte Theme-Engine.

## 6. Entscheidungen und Releases

Schichten und Content-Provider sind ein Entwurf, kein Beweis der Eignung für
jedes Medium. Nach dem ER-Release-Standard ist CalVer `YYYY.M.PATCH` das
Default; Git-Tags `v<VERSION>`, Nightlies mit UTC-Zeitstempel und nur Stable
als Grundlage für die nächste Version. Kein Tag und kein Release erstellt.
Die öffentliche Repositoryveröffentlichung unter MIT ist freigegeben;
eine Produktreleasefreigabe steht aus.

## 7. Qualität, Risiken und Abnahme

Die Tests verwenden synthetische Dateinamen, keine echten Blu-rays. Vor V1:
echte, rechtmäßig nutzbare und bereits entschlüsselte Quellen aller drei Typen
prüfen; Playlist-/Hauptfilmheuristik gegen Mehrfachversionen und
Seamless Branching testen; Kapitel und Auswahl aller Spuren überprüfen.
Elementare Medienstreams vor und nach dem Remux mit geeigneten
formatbewussten Verfahren vergleichen und notwendige Framingänderungen
ausweisen; keine Qualitätsverluste durch Neukodierung. Ergebnisse in VLC und
MPC-HC auf geeigneten Plattformen öffnen und abspielen. Geschützte,
beschädigte, unvollständige und nicht lesbare Quellen sowie Abbruch und
Outputfehler explizit testen. Ohne diese Nachweise sind V1-Akzeptanzkriterien
nicht erfüllt.

## 8. Begriffe und offene Punkte

BDMV: Blu-ray-Verzeichnisstruktur; MPLS: Playlist; CLPI: Clip-Information;
M2TS: Transportstream; Remux: Übernahme in einen anderen Container ohne
Neukodierung. Offen: Zielbetriebssysteme, ISO-Mounting, Laufwerkserkennung,
Parser und Muxer, Hauptfilmheuristik, Theme-Implementierung, Testmedien,
künftige KI-Freigaben.
