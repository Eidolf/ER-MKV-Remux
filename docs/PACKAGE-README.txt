ER-MKV-Remux - Windows-x64-Nightly-Prototyp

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

Analyse und Auswahl:
1. Quelle auswaehlen und "Analyse starten".
2. Ergebnisse, Empfehlungen, Hinweise und Playlistdetails pruefen.
3. Playlist manuell auswaehlen; es gibt keine automatische Titelauswahl.
4. Gewuenschte Audio- und Untertitelspuren markieren.
5. Zieldatei ausserhalb der Quelle auswaehlen.
6. Separat installiertes mkvmerge.exe aus MKVToolNix auswaehlen und
   "Remux starten".

Der Remux encodiert nicht neu. Er uebernimmt die Playlist-Kapitel und
ausgewaehlte Spuren. mkvmerge.exe wird nicht mitgeliefert (MKVToolNix:
GPL Version 2). Benoetigt werden Schreibrechte und ausreichend freier
Speicherplatz fuer eine temporaere Kopie der referenzierten Dateien neben
dem Ziel. Vorhandene Zieldateien werden nicht ueberschrieben.

Unterstuetzt werden normale Playlists mit M2TS-Clips. Stillstaende,
Zufallswiedergabe, alternative Winkel, andere Clipformate und ausgewaehlte
Spuren, die sich zwischen PlayItems aendern, werden abgelehnt. Der Remux ist
nicht abbrechbar und zeigt keinen detaillierten Prozentfortschritt. Die
Ausgabe wird auf erkannte Video-/Spurzahlen, Kapitelanzahl und Laufzeit
geprueft; dies ersetzt weder Streamvergleich noch Medienplayer-Abnahme.

Das Paket ist ein Nightly-Testprototyp, kein Produktrelease. VLC- und
MediaInfo-Pruefungen sind nach dem
Nightly-Testplan durchzufuehren. Details:
https://github.com/Eidolf/ER-MKV-Remux
