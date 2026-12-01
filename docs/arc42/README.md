---
title: "ER-MKV-Remux: Architektur"
schema_version: "1.0"
version: "0.9.0"
last_updated: "2026-11-30T23:45:00Z"
tier: 5
ai_usage: "allowed"
status: "draft"
---

# Architekturentwurf

## 1. Ziele und Anforderungen

Langfristiges Ziel ist, aus bereits entschlüsselten Blu-ray-Quellen
ausgewählte Originalspuren und Kapitel ohne Transcoding in MKV zu übertragen.
Der aktuelle Windows-Stand analysiert UDF-ISOs und BDMV-Verzeichnisse,
zeigt Playlist-Empfehlungen und verlangt eine manuelle Titelauswahl. Eine
Hauptfilmauswahl oder direkte Geräteerkennung existiert nicht. Bitidentität
ist nur soweit technisch möglich anzustreben: Container-Framing und für MKV
notwendige Bitstream-Anpassungen sind getrennt von einer Neukodierung zu
bewerten.

Nichtziele V1: Encoding jeglicher Art, MP4/AVI, Streaming, Menüexport, BD-J,
Batch, UHD-Spezialfunktionen, Kopierschutzumgehung, AACS-/BD+-Entschlüsselung.

## 2. Randbedingungen und Kontext

.NET 10 ist die aktuelle unterstützte LTS-Version; .NET 9 ist seit 10.11.2026
außerhalb des Supports. Stabile SDKs der 10.0-Reihe werden über `global.json`
verwendet; Preview-SDKs sind ausgeschlossen.
Quellen müssen für V1 bereits entschlüsselt sein. Die Anwendung darf keine
Annahme treffen, dass dies für zukünftige Quellen dauerhaft gilt. Das Projekt
steht unter MIT. Die GUI verwendet Windows Forms unter Windows und
startet mkvmerge als externes Remux-Backend; weitere Zielplattformen sind offen. Nutzungsrechte,
Sicherheitsstand, Wartbarkeit und Lizenz kompatibler Abhängigkeiten sind vor
deren Wahl zu prüfen.

## 3. Lösungsstrategie und Bausteine

- **Domain:** Quelltyp und Ergebnis der Strukturprüfung.
- **Application:** Analysevertrag sowie vorbereitende Verträge für
  Inhaltszugriff und MKV-Ausgabe; keine Muxerimplementierung.
- **Infrastructure:** BDMV-Strukturerkennung, lesender UDF-ISO-Zugriff,
  begrenzte MPLS-/M2TS-Metadatenanalyse, mkvmerge-Erkennung und -Remux.
- **CLI:** vorläufiger Einstieg, Diagnose über Microsoft.Extensions.Logging.
  Ein physisches Laufwerk muss vom OS gemountet sein.
- **GUI:** lokale Windows-Forms-Oberfläche für Analyse, manuelle Playlist- und
  Spurauswahl, Zielpfad, mkvmerge-Erkennung sowie Remux mit Fortschritt und Abbruch.
- **Tests:** eigenständig ausführbare, synthetische Struktur-, Playlist- und Fehlerfälle.

Die aktuelle Prüfung verlangt `index.bdmv`, `MovieObject.bdmv` sowie die
Verzeichnisse `PLAYLIST`, `STREAM` und `CLIPINF`, ohne Groß-/Kleinschreibung
zu unterscheiden. Mehrdeutige Struktureinträge werden abgelehnt. Die CLI
listet MPLS-Dateinamen deterministisch als Kandidaten. Bei Verzeichnisquellen
werden deren Inhalte durch die CLI nicht geöffnet; leere Verzeichnisse werden gemeldet,
nicht als abspielbare Disc bestätigt. UDF-ISO-Dateien werden ohne Mounting über einen
lesenden Stream untersucht. Der Bericht im benachbarten
`ER-MKV-Remux-Work` nennt Quelle, untersuchte Verzeichnisse und erzeugte
Berichtsdatei, Kandidaten und Fehler. Standardmäßig überprüft ein Vergleich
von Größe, Änderungsdatum und Attributen die Unverändertheit; zwei
vollständige SHA-256-Läufe sind optional (`--verify-hash` bzw. GUI-Checkbox)
und werden im Feld `IntegrityCheck` ausgewiesen. Während der Analyse ist die
ISO mit `FileShare.Read` geöffnet.
MPLS-Dateien innerhalb der ISO werden für die begrenzte Auswertung einzeln
lesend geöffnet und im Bericht aufgeführt. Pro PlayItem werden Clipreferenzen,
Winkel und Audio-/Untertitelmetadaten, pro Playlist nominale Laufzeit und
Kapiteleintrittsmarken ausgegeben. Die Zeitbasis beträgt 45 kHz; die Summe
von OUT minus IN berücksichtigt weder Stillstände noch wiederholte oder
zufällige Wiedergabe.

Referenzierte M2TS-Dateien werden aus PlayItems und alternativen Winkeln je
Playlist aufgelöst und ohne Extraktion mit 192-Byte-Paketlayout gelesen.
PAT/PMT liefern Programme, PIDs, Streamtypen/Codecs und gegebenenfalls
Sprachdeskriptoren. MPEG-2-Header sowie H.264-/H.265-SPS werden nach
Auflösung ausgewertet; Framerate stammt aus MPEG-2-Headern bzw. H.264-VUI.
Playlist-Referenzen stehen je PlayItem im Bericht; eindeutige M2TS-Dateien
werden einmal analysiert und über ihren Pfad mit den Referenzen verknüpft.
Die SPS-Suche ist auf 64 MiB je Datei und 2 MiB Probenmaterial je Video-PID
begrenzt. Gelesen wird in Blöcken von etwa 1 MiB. Liegen PAT, alle PMTs,
volle Videoproben, Auflösung und Framerate vor, endet der Scan früher
(Standardprüfung); sonst wird bis 64 MiB gelesen. Fehlende Werte und nicht interpretierte Varianten werden als Hinweise
ausgewiesen, nicht durch Annahmen ergänzt. MPLS- und Transportstream-Metadaten
bleiben getrennt und werden nicht heuristisch vereinheitlicht. Ein begrenzter
Scan bestätigt weder die vollständige Streamintegrität noch Abspielbarkeit
oder Schutzstatus. Es findet keine Entschlüsselung statt.

SubPaths, MPLS-Erweiterungen, Streamreferenzen außer Typ 1 und unbekannte
MPLS-Audio-/Untertitelcodecs sind nicht unterstützt. Fehlende oder mehrdeutige
M2TS-Dateireferenzen und ungültige Paketstrukturen werden pro Playlist
protokolliert. Betroffene Playlists werden mit Fehler ausgewiesen und andere
weiter analysiert; eine solche Teilauswertung ist kein erfolgreicher Gesamtlauf.

Für ISO-Berichte bewertet `PlaylistCandidateAnalyzer` alle erkannten
Playlists. Eine Playlist wird als Langform-Kandidat geführt, wenn ihre
nominale MPLS-Laufzeit mindestens 30 Minuten beträgt und mindestens ein
Video-Stream in den analysierten, referenzierten M2TS-Dateien erkannt wurde.
Kandidaten werden ausschließlich nach nominaler Laufzeit geordnet; es gibt
keinen gewichteten Score und keine automatische Einzelauswahl. Der Bericht
enthält je Playlist Status, Rang (nur für Kandidaten), Laufzeit, PlayItems,
eindeutige Clips/M2TS-Dateien, Kapitel, Audio-/Untertitelmerkmale,
Videocodec/-eigenschaften und Caveats. Kürzere Video-Playlists, nicht
erkannte Videos und unvollständige Referenzen behalten eigene Statuswerte.
Wiederholte Referenzen werden als Hinweis ausgegeben und nicht als zusätzliche
Filmlänge gewertet. Die 30-Minuten-Schwelle ist ein breit angelegter
Langform-Screen, kein Disc-spezifisch kalibrierter Nachweis; kurze Hauptfilme
bleiben möglich. Die Kandidatenliste ist eine menschlich zu prüfende
Vorsortierung, keine Hauptfilmentscheidung.

## Einordnung und nächste Iteration

Der Stand ist ein Stable-Kandidat (Bewertung „Fast Stable“, siehe
[STABLE-READINESS](../STABLE-READINESS.md)), noch kein Stable-Release. Die ISO-Analyse verwendet DiscUtils.Udf 0.16.13 (MIT, .NET Standard
2.0); die veröffentlichte Version stammt von 2021. Wartung und Sicherheit
dieser Abhängigkeit sowie die Eignung für weitere Medien bleiben vor einer
Produktfreigabe gesondert zu prüfen. Es wird kein Hauptfilm anhand von
Dateinamen gewählt.

Die begrenzte Playlist-/Clipanalyse ist ein Machbarkeitsnachweis, keine
vollständige Blu-ray-Implementierung. Weitere rechtmäßig nutzbare,
bereits entschlüsselte Quellen müssen insbesondere für Mehrfachversionen und
Seamless Branching unabhängig geprüft werden. Die Kandidaten-Vorsortierung
muss auf weiteren Discs und Varianten geprüft werden; die endgültige
Hauptfilmauswahl bleibt offen. Die konkreten Übergabeschritte stehen
im [Übergabedokument](../../HANDOFF.md).

Die Anwendung verwendet [mkvmerge](https://mkvtoolnix.download/doc/mkvmerge.html)
als separat gestartetes Werkzeug statt eines eigenen Muxers. Es liest
unverschlüsselte MPLS-Playlists und Kapitel, übernimmt ausgewählte Streams
ohne Neukodierung und kann das Ergebnis identifizieren. MKVToolNix ist GPL
Version 2 und wird nicht verteilt; `MkvMergeLocator` sucht eine vorhandene
Installation, prüft sie mit `--version` und `UserSettings` speichert einen
gewählten Pfad. Die Abhängigkeit ist keine Aussage über beliebige Medienformate.
Ein formatbewusster Streamvergleich bleibt offen.
Ein realer Backend-Remux wurde mit einer kurzen Playlist der Test-ISO
erzeugt und von MKVToolNix erkannt; ein Benutzer hat den GUI-Gesamtablauf
mit dem Nightly erfolgreich durchgeführt. Abbruch- und Aufräumverhalten
sowie die Grenzen der mkvmerge-Erkennung sind im
[Stable-Readiness-Review](../STABLE-READINESS.md#8-review-abbruchpfad)
beschrieben. Details:
[Übergabedokument](../../HANDOFF.md#stable-vorbereitung-2026-11-30).

## 4. Laufzeit und Erweiterungspunkt

Heute: CLI → Verzeichnisanalyse oder UDF-ISO-Analyse → Strukturübersicht
beziehungsweise Bericht mit explizitem Fehler. GUI → ISO- oder BDMV-Analyse →
Tabelle, Details und vollständige Analysedaten → manuelle Auswahl und Zielpfad.
Die BDMV-Inhaltsanalyse verwendet dieselben MPLS-/M2TS-Parser und dieselbe
Kandidatenbewertung wie die ISO-Analyse und öffnet Quelldateien nur lesend.
Sie schreibt keinen Bericht und führt keinen vollständigen Prüfsummenvergleich
durch. Fehlerhafte Playlists bleiben neben erfolgreichen sichtbar; ein
unvollständiger Lauf wird nicht als erfolgreich dargestellt. ISO-Berichte enthalten
zusätzlich Playlist-Kandidatenbewertungen; bei der Analyse erfolgen keine
Extraktionen und vorhandene Berichte werden nicht überschrieben.

Remux: Benutzer wählt Playlist und Spuren → freier Speicherplatz wird geprüft
(2 × Kopiergröße + 256 MiB) → referenzierte Dateien werden lesend
in ein temporäres Verzeichnis neben dem Ziel kopiert → mkvmerge identifiziert
Spuren anhand ihrer PIDs und muxt → mkvmerge prüft Spurzahlen, Kapitelzahl und
Laufzeit → die MKV wird ohne Überschreiben an den Zielpfad verschoben.
Fehler und mkvmerge-Warnungen brechen den Lauf ab. Leere Playlists,
Stillstände, alternative Winkel, andere Clips als M2TS sowie über PlayItems
wechselnde ausgewählte Spuren werden abgelehnt. Ein `CancellationToken`
bricht Kopieren und mkvmerge (Prozessbaum) ab; der temporäre Ordner wird
in jedem Fall entfernt.
Quell- und Zielverzeichnis dürfen keine Verweise enthalten; das Ziel darf
nicht innerhalb einer Verzeichnisquelle liegen.

`ISourceContentProvider` ist ein vorbereitender Vertrag und wird im aktuellen
GUI-/Remuxpfad nicht verwendet. Er öffnet künftig eine explizit freizugebende
`ISourceContentSession`, deren `OpenReadAsync` Inhaltsstreams liefert und
deren Lebensdauer über `IAsyncDisposable` begrenzt ist. Provider können später
auch anders geschützte Inhalte bereitstellen; Schlüssel oder
Entschlüsselungslogik gehören nicht in den Remux-Kern. Der Vertrag ist
vorbereitend und wird derzeit nicht aufgerufen. Vor Verwendung müssen
Pfadvalidierung, Schutzstatus, Fehler, Berechtigungen und tatsächliche
Backend-Anforderungen festgelegt und getestet werden. V1 darf geschützte oder
nicht lesbare Inhalte nicht als erfolgreich verarbeitet ausgeben.

Der aktuelle `MkvMergeRemuxer` implementiert den Remux direkt im
Infrastructure-Projekt und wird von der GUI aufgerufen. `IMkvRemuxer` und
`RemuxRequest` sind weiterhin vorbereitende Verträge, nicht der ausführende
Pfad. Er kopiert Playlist, Index, CLPI und referenzierte M2TS-Dateien
lesend in einen Scratch-Ordner neben dem Ziel und startet separat
bereitgestelltes `mkvmerge.exe` ohne Shell. Gewählte Streams werden über PIDs
zugeordnet, Kapitel und ausgewählte Audio-/Untertitelspuren ohne Neukodierung
übernommen. Nicht unterstützte Playlists oder mkvmerge-Warnungen brechen ab;
Spuren, Kapitelzahl und Laufzeit werden vor dem nicht überschreibenden
Verschieben zum Ziel geprüft. Ein Transcoding-Fallback existiert nicht.

Die Windows-Forms-`MainForm` verbindet ISO-/BDMV-Auswahl, Analysefortschritt,
Playlisttabelle mit Empfehlung und Caveats, Detail-/JSON-Ansicht,
Audio-/Untertitelauswahl, Zielpfad und Remuxaktionen. Während Analyse oder
Remux werden betroffene Bedienelemente gesperrt; Fehler erscheinen im Status
und Dialog. Beim Start zeigt eine Statuszeile das erkannte mkvmerge oder einen
Downloadlink. Der Analysefortschritt zeigt optionale SHA-256-Läufe mit
Prozentwert. Der Remux zeigt Prozentfortschritt für Kopieren und Mux und
lässt sich abbrechen; Schließen während des Remux wird verhindert.

## 5. Verteilung und Querschnitt

Aktuell lokale .NET-CLI und Windows-Forms-GUI; weitere unterstützte
Betriebssysteme sind offen. Für den Remux wird ein externes mkvmerge benötigt;
eigene Netzwerkprotokolle sind nicht implementiert; Netzwerkpfade werden über das Betriebssystem
gelesen. Die CLI schreibt Fehler nach stderr; ISO-Berichte können Pfade und
Fehlerdetails enthalten und liegen ausschließlich im Arbeitsordner.

Eine spätere produktive GUI muss den [Theme-Engine-Vertrag](https://github.com/Eidolf/ER-DesignSystem/blob/main/THEME_ENGINE.md)
erfüllen: mehrere Themes, Light/Dark, Systemmodus, vollständige semantische
Tokens, zugängliche Auswahl und Laufzeitwechsel. Die minimalistische
Windows-Forms-Oberfläche implementiert ausdrücklich keine Theme-Engine.

## 6. Entscheidungen und Releases

Schichten und Content-Provider sind ein Entwurf, kein Beweis der Eignung für
jedes Medium. Nach dem ER-Release-Standard ist CalVer `YYYY.M.PATCH` das
Default; Git-Tags `v<VERSION>`, Nightlies mit UTC-Zeitstempel und nur Stable
als Grundlage für die nächste Version. Nightly-Pre-Releases sind
veröffentlicht; ein Stable-Release steht aus. Nach Integration der Änderung
entfällt der Zeitplan; Releases werden manuell gestartet. Pull Requests
führen CI aus, veröffentlichen aber kein Nightly.
Die öffentliche Repositoryveröffentlichung unter MIT ist freigegeben;
eine Produktreleasefreigabe steht aus. Der Windows-Releaseprozess,
die Abgrenzung von Nightly und Stable sowie die Paketstruktur sind im
[Release-Prozess](../RELEASE.md) beschrieben. Die Workflows sind integriert; CI und Nightly-Läufe auf GitHub waren
erfolgreich.

## 7. Qualität, Risiken und Abnahme

Das automatisierte Testprogramm verwendet synthetische Struktur-, MPLS- und
M2TS-Daten. Ein manueller Windows-Lauf mit einer UDF-ISO erkannte zwölf
Playlists, zwölf Streams und zwölf Clip-Infos. Die MPLS-Ergebnisse wurden
für alle zwölf Playlists unabhängig auf Clipreihenfolge, Zeitwerte, Kapitel,
PIDs, Codecs und Sprachen verglichen; beide vollständigen SHA-256-Werte und
die überprüften Quellmetadaten stimmten überein. Daraus folgen keine Aussagen
über Schutzstatus oder Abspielbarkeit. Die M2TS-Auswertung ist durch
synthetische MPEG-2-, H.264- und H.265-Testdaten abgedeckt. Zusätzlich wurde
sie mit der Test-ISO durchgeführt: 12 Playlists, 111 Referenzen, 12 eindeutige
M2TS-Dateien und keine Analysefehler. Erkannt wurden 12 H.264/AVC-
Videoeinträge in 1920×1080, davon 8 mit 24000/1001 fps; 15 Audioeinträge
(Dolby Digital und DTS-HD Master Audio) sowie 12 Presentation-Graphics-
Untertiteleinträge. Der Scan begrenzt die Sequenzsuche auf 64 MiB je Datei;
bei 4 Videoeinträgen blieb die Framerate offen. Die M2TS-Ergebnisse wurden
nicht mit einem zweiten Parser verglichen. SHA-256, Größe, Änderungsdatum
und Attribute der ISO stimmten vor und nach diesem Lauf überein; Details und
Playlist-Laufzeiten stehen im
[Übergabedokument](../../HANDOFF.md#M2TS-Validierung-mit-der-Test-ISO).
Der echte Remuxpfad wurde zusätzlich mit einer kurzen Playlist der Test-ISO
ausgeführt. Das Ergebnis enthält Video, die ausgewählten Audio-/Untertitel-
Spuren und ein Kapitel; `mkvmerge -J` und `mkvinfo` erkennen die MKV. Ein
VLC-Dummy-Ausgabetest dekodierte das erste Bild, ersetzt aber keine sichtbare
und hörbare Wiedergabe. Der GUI-Klickablauf wurde später durch einen Benutzer
bestätigt; MediaInfo, sichtbare/hörbare Hauptfilmwiedergabe und ein
formatbewusster Streamvergleich stehen weiter aus. Details:
[Übergabedokument](../../HANDOFF.md#remuxiteration-2026-11-30).
Die Kandidatenauswertung wird zusätzlich synthetisch auf Mehrfachkandidaten,
kurze Titel, fehlende Video-Streams, wiederholte Clips und unvollständige
Referenzen geprüft. Die einzelne Test-ISO dient nur dem Integrationsnachweis
und ist keine Grundlage für allgemeine Architektur- oder
Titelauswahlentscheidungen.

Die neue Empfehlungsklassifikation bewertet jede Playlist unabhängig:
`Recommended` verlangt mindestens 60 Minuten, Video mit bestimmter Auflösung
und Framerate, mindestens zwei Kapitel, aufgelöste Referenzen und keine
Wiederholung primärer PlayItem-Clips.
`Unlikely` gilt für vollständig referenzierte Titel unter 30 Minuten mit
Video oder vollständig untersuchte M2TS-Dateien ohne Video; übrige Fälle sind
`Possible`. Der Wiederholungsfaktor ist PlayItems geteilt durch eindeutige
primäre Clip-IDs. Gründe, Clip-/M2TS-Zahlen, Varianten, Mehrdeutigkeiten und
Caveats werden im Bericht ausgegeben. Audio-/Untertitelvarianten zählen
unterschiedliche MPLS-Deskriptoren einschließlich PID und formatspezifischer
Felder; PIDs können zwischen Clips variieren. Mehrere Playlists können empfohlen
werden; es gibt keinen Gesamtscore und keine automatische Titelauswahl. Die
Grenzen sind nicht anhand einer einzelnen Test-Disc kalibriert und beweisen
weder Wiedergabe noch eine nahtlose Clipkette.

Die dokumentierte Test-ISO-Auswertung ergab eine `Recommended`-, eine
`Possible`- und zehn `Unlikely`-Playlists. Das Ergebnis ist kein
automatischer Hauptfilmentscheid; Kennzahlen und Unsicherheiten stehen im
[Übergabedokument](../../HANDOFF.md#hauptfilm-empfehlungen).

Die separate Playlist-Vorsortierung lieferte `00001.mpls` (nominal
04:07:23.996) und `00003.mpls` (01:32:50.231) als Kandidaten. Bei `00001.mpls`
verweisen 100 PlayItems auf dieselbe eindeutige M2TS-Datei; die MPLS-Laufzeit
ist daher kein Beleg für einen entsprechend langen Film. `00010.mpls`
(00:27:08.961) blieb mit erkanntem Video sichtbar, aber unterhalb der
30-Minuten-Schwelle. Kandidaten werden allein nach nominaler Laufzeit sortiert,
ohne Score oder automatische Einzelauswahl. Der Bericht
`analyse-cfc1f17ce1d04a65a577f2702a3ab799.json` wurde im freigegebenen
Arbeitsordner erzeugt. Die ISO blieb unverändert: 24.547.098.624 Bytes,
SHA-256 `F953B59C24327FA32EC71EC5B584D2F4F4AC811EFE62C54C12E999CC278098BF`,
Änderungsdatum `2026-11-28T21:37:09.6978381Z`; der Lauf dauerte ungefähr
19:25.82. Weitere Discs bleiben nötig, bevor die Vorsortierung als allgemein
belastbar gelten kann.

Vor V1:
weitere echte, rechtmäßig nutzbare und bereits entschlüsselte Quellen aller drei Typen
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
vollständige Playlist-Unterstützung und produktive Backendfreigabe, verlässliche
Hauptfilmauswahl, Theme-Implementierung, Testmedien,
künftige KI-Freigaben.
