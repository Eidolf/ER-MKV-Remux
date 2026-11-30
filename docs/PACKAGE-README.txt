ER-MKV-Remux - Windows-x64-Analyseprototyp

ZIP vollstaendig in ein beliebiges Verzeichnis entpacken und
ER.MkvRemux.Gui.exe starten. Das Paket enthaelt die benoetigte .NET-Runtime;
eine separate .NET-Installation ist nicht erforderlich.

ISO oder BDMV-Verzeichnis auswaehlen und die Analyse starten. Die Auswahl von
Playlist, Audio- und Untertitel-Deskriptoren und Ziel ist eine unverbindliche
Vorbereitung: Remuxing ist nicht implementiert.

Nur bereits entschluesselte Quellen verwenden. Die Quelle wird lesend
geoeffnet. Fuer eine ISO schreibt die Anwendung einen neuen JSON-Bericht in
ER-MKV-Remux-Work neben der ISO; dort muss Schreibzugriff bestehen.
BDMV-Verzeichnisse werden nicht beschrieben. Betriebssystem oder NAS koennen
Zugriffszeitstempel aktualisieren.

Das Paket ist ein Testprototyp, kein Produktrelease. Details und Grenzen:
https://github.com/Eidolf/ER-MKV-Remux
