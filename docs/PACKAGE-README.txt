ER-MKV-Remux - Windows x64

ZIP vollstaendig in einen Ordner ausserhalb der Medienquelle entpacken und
ER.MkvRemux.Gui.exe starten. Das Paket ist self-contained; .NET-SDK und
.NET-Runtime muessen nicht separat installiert werden.

Unterstuetzte GUI-Quellen:
- UDF-ISO-Datei
- BDMV-Ordner oder Disc-Wurzel mit direktem BDMV-Unterordner

Nur bereits entschluesselte Quellen verwenden. ISO-/BDMV-Dateien werden
lesend geoeffnet. Bei ISO wird ein neuer Analysebericht in
ER-MKV-Remux-Work neben der ISO gespeichert; dafuer muss dort Schreibzugriff
bestehen. BDMV-Analysen schreiben nicht in die Quelle. Betriebssystem oder
NAS koennen Zugriffszeitstempel aktualisieren.

mkvmerge:
Beim Start sucht das Programm mkvmerge.exe aus MKVToolNix (gespeicherter
Pfad, Programmordner, PATH, Program Files, %LOCALAPPDATA%\Programs, Scoop,
Windows-Installationseintraege) und zeigt Version und Pfad an. Wird nichts
gefunden, MKVToolNix ueber den Link "MKVToolNix herunterladen"
(https://mkvtoolnix.download/downloads.html#windows) installieren oder
"mkvmerge auswaehlen" verwenden. Der Pfad wird in
%APPDATA%\ER-MKV-Remux\settings.json gespeichert.

Analyse und Auswahl:
1. Quelle auswaehlen und "Analyse starten". Die vollstaendige
   SHA-256-Pruefung der ISO ist optional und dauert bei grossen ISOs lange.
2. Ergebnisse, Empfehlungen, Hinweise und Playlistdetails pruefen.
3. Playlist manuell auswaehlen; es gibt keine automatische Titelauswahl.
4. Gewuenschte Audio- und Untertitelspuren markieren.
5. Vorgeschlagene Zieldatei pruefen oder eine andere ausserhalb der Quelle
   auswaehlen.
6. "Remux starten". "Abbrechen" beendet den Vorgang und entfernt
   temporaere Dateien.

Der Remux encodiert nicht neu. Er uebernimmt die Playlist-Kapitel und
ausgewaehlte Spuren. mkvmerge.exe wird nicht mitgeliefert (MKVToolNix:
GPL Version 2). Benoetigt werden Schreibrechte und freier Speicherplatz
fuer eine temporaere Kopie der referenzierten Dateien neben dem Ziel; vor
dem Start wird die doppelte Kopiergroesse plus 256 MiB verlangt. Vorhandene
Zieldateien werden nicht ueberschrieben.

Zwischenordner: Die temporaere Kopie liegt in einem Ordner
".er-mkv-remux-<Kennung>" neben der Zieldatei und wird nach Abschluss,
Fehler oder Abbruch entfernt. Wurde das Programm hart beendet (Absturz,
Task-Manager) oder hielt ein anderes Programm eine Datei offen, kann der
Ordner zurueckbleiben. Er ist dann gefahrlos von Hand zu loeschen, sobald
kein mkvmerge.exe mehr laeuft. mkvmerge-Warnungen brechen den Remux ab.

Unterstuetzt werden normale Playlists mit M2TS-Clips. Stillstaende,
Zufallswiedergabe, alternative Winkel, andere Clipformate und ausgewaehlte
Spuren, die sich zwischen PlayItems aendern, werden abgelehnt. Der
Fortschritt wird beim Kopieren und Muxen in Prozent angezeigt. Die
Ausgabe wird auf erkannte Video-/Spurzahlen, Kapitelanzahl und Laufzeit
geprueft; dies ersetzt weder Streamvergleich noch Medienplayer-Abnahme.

Bekannte Einschraenkungen und Teststand:
Der GUI-Gesamtablauf wurde mit einer Test-ISO im frueheren Remux-Nightly
v2026.11.1-nightly.20261130.1918.46493753178.1 erfolgreich erprobt.
Eine vollstaendige Benutzerabnahme spaeterer Pakete ist nicht dokumentiert.
Weitere Medien und sichtbare/hoerbare Hauptfilm-Wiedergabe sind offen.
https://github.com/Eidolf/ER-MKV-Remux/blob/main/docs/STABLE-READINESS.md
Details:
https://github.com/Eidolf/ER-MKV-Remux
