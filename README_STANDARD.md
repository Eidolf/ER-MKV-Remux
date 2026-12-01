---
title: "README-Standard für ER-Projekte"
schema_version: "1.0"
version: "0.1.1"
last_updated: "2026-12-01T01:26:28Z"
tier: 5
ai_usage: "allowed"
status: "active"
---

# README-Standard für ER-Projekte

## Geltungsbereich und Ziel

Dieser Standard gilt für das Root-README von ER-MKV-Remux und ist als
verbindliche Richtlinie für weitere ER-Projekte vorgesehen. ER-weit wirkt er
erst, wenn er in der Knowledge-Platform übernommen und in den jeweiligen
Projekt- und Generierungsregeln referenziert wird. Bis dahin ist eine
automatische Geltung in anderen Repositories nicht belegt.

Die README ist der kurze, aktuelle Einstieg für Menschen: Was ist das Projekt,
für wen ist es nützlich und wie kann man es sicher verwenden? Sie ist eine
kuratierte Übersicht und ein Wegweiser, kein vollständiges Projektdossier.
Die Regeln gelten ebenso für von Menschen und KI erstellte Änderungen.

Dieser Standard betrifft nicht automatisch Paket-READMEs oder andere Dateien
namens README, etwa den Architekturindex. Diese haben eigene Zielgruppen und
Veröffentlichungskontexte.

## Pflichtinhalte

Die folgenden Informationen müssen vorhanden und leicht auffindbar sein.
Überschriften und Reihenfolge dürfen zum Projekt passen. Was noch nicht
zutrifft oder nicht bekannt ist, wird ausdrücklich als nicht verfügbar oder
offen bezeichnet, nicht erfunden.

1. **Projektziel und Kurzbeschreibung:** Problem, Zielgruppe und Nutzen in
   wenigen Sätzen.
2. **Hauptfunktionen:** tatsächlich verfügbare Funktionen; geplante Funktionen
   klar davon trennen.
3. **Voraussetzungen:** unterstützte Plattformen, notwendige Laufzeiten,
   externe Abhängigkeiten und Nutzungsbedingungen, soweit für den Einstieg
   erforderlich.
4. **Installation:** Bezugsquelle und die kürzesten zutreffenden Schritte
   einschließlich notwendiger Einrichtung; falls noch kein Paket existiert,
   dies benennen und gegebenenfalls den Build-Einstieg verlinken.
5. **Nutzung:** ein minimaler, überprüfter Einstieg oder typischer Ablauf,
   mit einem kurzen Beispiel, sofern sinnvoll.
6. **Projektstatus:** tatsächlicher Reife- und Veröffentlichungsstand sowie
   die wichtigsten nutzerrelevanten Einschränkungen; keine unbelegte Reife
   oder Verfügbarkeit behaupten.
7. **Weiterführende Dokumente:** erreichbare Links zu vorhandenen,
   maßgeblichen Quellen, insbesondere Anleitung, Architektur, Änderungen und
   gegebenenfalls Release-, Test- oder Übergabedokumentation.

Lizenz, Sicherheits- und Datenverlustwarnungen sowie wichtige Grenzen gehören
gut sichtbar in die README, soweit sie für Entscheidung, Installation oder
sichere Nutzung erforderlich sind. Beispielsweise darf beim Kürzen nicht
verschwinden, dass ER-MKV-Remux nur bereits entschlüsselte Quellen verarbeitet
und keine Neukodierung durchführt. Detaillierte Begründungen und Nachweise
werden verlinkt.

## Nicht-Ziele und Abgrenzung

Die README darf einen aktuellen Status und relevante Grenzen knapp nennen,
aber sie darf keine Sammelstelle für folgende Inhalte sein:

- Testpläne, Testprotokolle, Einzelergebnisse und Validierungsnachweise;
- Übergabeprotokolle, Arbeitsaufträge, Backlogs und Projektmanagementhistorie;
- ausführliche Stable-Readiness-Bewertungen, Kriterienlisten und Abnahmen;
- Nightly-Historie, Releasechronologie und Benchmark-Messprotokolle;
- ausführliche Architektur, Implementierungsdetails und Entscheidungen;
- Analyseberichte, Prüfsummen, Rohdaten und detaillierte Nachweisführung.

Ein einzelner knapper Hinweis auf einen für Nutzende relevanten Sachverhalt
ist erlaubt, etwa „Stable noch nicht veröffentlicht“ oder „nur unter Windows
verfügbar“. Er ersetzt weder die maßgebliche Quelle noch rechtfertigt er das
Kopieren eines Berichts. Keine Leistungs-, Qualitäts- oder
Validierungsaussagen ohne belastbare Quelle oder über deren Aussagekraft hinaus.

## Empfohlene Dokumentenaufteilung

| Inhalt | Maßgeblicher Ort | Rolle der README |
| --- | --- | --- |
| Einstieg und grundlegende Nutzung | `README.md` | Aktuelle, knappe Übersicht |
| Ausführliche Bedienung und Fehlerhilfe | Handbuch oder `docs/` | Einstieg und Link |
| Architektur, Schnittstellen und Entscheidungen | `docs/arc42/`, Architektur und gegebenenfalls ADRs | Höchstens kurze Einordnung und Link |
| Tests, Abnahme und einzelne Validierungen | Testplan beziehungsweise Testbericht in `docs/` | Relevante Einschränkung und Link |
| Stable-Readiness | Readiness-Dokument in `docs/` | Aktueller Veröffentlichungsstand und Link |
| Benchmarks und Analyseergebnisse | Passender Bericht in `docs/` | Falls relevant Link statt Messreihe |
| Übergabe und nächste Arbeit | Übergabedokument oder freigegebenes Projektwissen | Bei Bedarf Link statt Aufgabenliste |
| Versionen und Änderungen | Changelog, Releaseprozess und Release-Seite | Aktueller Stand und Links |

Dateinamen sind Beispiele, keine pauschale Pflichtliste. Vorhandene
maßgebliche Dokumente nutzen; neue nur bei tatsächlichem Bedarf anlegen.
Keine zweite, widersprüchliche Quelle für Planung oder Nachweise schaffen.
Links nur auf tatsächlich verfügbare und für die Zielgruppe zugängliche
Dokumente setzen.

## Beispiele guter README-Strukturen

Die Beispiele zeigen eine Gliederung, keine behaupteten Projektfunktionen
oder ausführbaren Installationsbefehle.

### Anwendung

```text
# Projektname
Kurzes Ziel und Nutzen
## Funktionen
## Voraussetzungen
## Installation
## Erste Schritte
## Status und wichtige Einschränkungen
## Dokumentation
## Lizenz
```

### Bibliothek oder Entwicklerwerkzeug

```text
# Projektname
Kurze Beschreibung und Zielgruppe
## Funktionsumfang
## Voraussetzungen
## Installation
## Beispiel
## Status und Kompatibilität
## Weitere Dokumentation
## Lizenz
```

## Erstellung und Pflege

- Vor Ergänzungen entscheiden, ob sie für den ersten sicheren Einstieg
  notwendig sind. Andernfalls in der fachlich zuständigen Quelle pflegen und
  bei Bedarf verlinken.
- Bei jeder relevanten Änderung README, tatsächliches Verhalten und verlinkte
  Quellen auf Konsistenz prüfen. Statt neue historische Absätze anzuhängen,
  den aktuellen Überblick aktualisieren.
- Keine fiktiven Befehle, Funktionen, Testergebnisse, Links oder Freigaben
  ergänzen. Unbekanntes als offen kennzeichnen.
- Klassifizierung und Freigabe vor jeder Übernahme, Verschiebung oder
  Veröffentlichung prüfen. Eine README ist nicht automatisch öffentlich;
  Verschieben und Zusammenfassen heben Schutz nicht auf.
- Prüfen, ob ein neuer Nutzer Ziel, Voraussetzungen, Installation, Nutzung,
  Status und weiterführende Quellen ohne Test- oder Übergabeprotokoll findet.
  Wesentliche Sicherheits- und Nutzungsgrenzen müssen erhalten bleiben.

Für Initial- und Änderungsaufträge ist folgende Ergänzung vorgesehen:

```text
Halte die Root-README als kurzen Einstieg nach README_STANDARD.md.
Aktualisiere dort nur nutzerrelevante Funktionen, Voraussetzungen, Nutzung,
Status und wesentliche Grenzen. Test- und Validierungsnachweise, Benchmarks,
Übergaben, Readiness-Details und Architekturentscheidungen gehören in ihre
zuständigen Dokumente; verlinke vorhandene, für die Zielgruppe zugängliche
Quellen. Erfinde keine Inhalte oder Freigaben.
```

## Auswirkungen auf bestehende Projekte

Bestehende READMEs werden bei passender Projektarbeit schrittweise geprüft,
nicht automatisch oder pauschal umgeschrieben. Inhalte zunächst ihrem
maßgeblichen Dokument zuordnen und dort auf Vollständigkeit prüfen; bei
Bedarf kontrolliert überführen. Danach die README auf einen zutreffenden
Überblick und Links reduzieren. Wichtige Bedien-, Sicherheits- und
Kompatibilitätshinweise bleiben erhalten. Links, Anker und abhängige
Dokumentation prüfen; historische Nachweise nicht stillschweigend entfernen.

Die ursprüngliche Root-README von ER-MKV-Remux enthielt Benchmarkzahlen,
Einzeltests und ausführliche Analyseergebnisse neben Bedienung und Status.
Für die Überarbeitung waren insbesondere
[Stable-Readiness](docs/STABLE-READINESS.md), [Übergabe](HANDOFF.md),
[Testplan](docs/NIGHTLY-TESTPLAN.md) und
[Architektur](docs/arc42/README.md) als mögliche Quellen zu prüfen.
Die [Zuordnung der ursprünglichen Abschnitte](HANDOFF.md#readme-neuordnung)
dokumentiert die Überarbeitung.

## Analyse der vorhandenen Regeln und Ursachen

**Prüfumfang:** das aktuelle Projektrepository einschließlich `AGENTS.md`,
Workflows und Skripten sowie die lokal vorhandenen Dokumentations-, KI-,
Architektur- und Vorlagenregeln der öffentlichen Knowledge-Platform.
Für diese ursprüngliche Analyse wurde die separat geführte private
ER-KnowledgeBase mangels dokumentierter Einzelfreigabe nicht gelesen.
Nicht sichtbare Prompts, sitzungsspezifische
Anweisungen und Regeln anderer Projekte sind nicht geprüft. Die folgende
Liste umfasst daher die identifizierten Bestandteile dieses Prüfumfangs,
nicht nachweislich alle Regeln sämtlicher ER-Projekte.

| Quelle | Befund und mögliche Wirkung |
| --- | --- |
| [Projekt-AGENTS](AGENTS.md) | Bezeichnet README und Architektur gemeinsam als Beschreibung von tatsächlichem Stand und offenen Anforderungen und verlangt aktuelle Dokumentation. Ohne Zuordnung der Detailtiefe kann das zur Anreicherung beider Dokumente verleiten; ein Auftrag für Testprotokolle in der README ist das nicht. |
| [Projektstart: Mindestartefakte](https://github.com/Eidolf/Knowledge-Platform/blob/main/Documentation/NEW_PROJECT_WORKFLOW.md#L55-L73) und [Initialprompt](https://github.com/Eidolf/Knowledge-Platform/blob/main/Documentation/NEW_PROJECT_WORKFLOW.md#L116-L141) | Fordern einen README-Einstieg und weitere Dokumente nach Bedarf, aber definieren keine Ausschlussliste oder Inhaltsgrenze. Der Prompt verlangt einen knappen Bericht über Nachweise und offene Punkte; er weist diesen Bericht nicht ausdrücklich der README zu. |
| [Dokumentationsstandards](https://github.com/Eidolf/Knowledge-Platform/blob/main/Standards/DOCUMENTATION_STANDARDS.md#L42-L56) | Verlangen sichtbare Trennung von Status, Quellen und offenen Fragen sowie Konsistenz von Zusammenfassungen. Ohne README-spezifische Abgrenzung können diese allgemeinen Regeln zu ausführlichen Wiederholungen führen; sie verlangen keine Testberichte in der README. |
| [Copilot-Regeln](https://github.com/Eidolf/Knowledge-Platform/blob/main/AI/COPILOT_RULES.md#L22-L30) und [Masterkontext](https://github.com/Eidolf/Knowledge-Platform/blob/main/AI/MASTER_CONTEXT.md) | Verlangen Tests, Aktualisierung betroffener Dokumentation und eine knappe Ergebnisdarstellung. Ein Ziel für Detailberichte in der README wird nicht festgelegt. Die Regeln gelten außerdem nicht allein aufgrund ihres Dateinamens als automatisch geladen. |
| [Wissensstruktur](https://github.com/Eidolf/Knowledge-Platform/blob/main/Documentation/KNOWLEDGE_STRUCTURE.md#L23-L25), [Projektsteckbrief-Vorlage](https://github.com/Eidolf/Knowledge-Platform/blob/main/Templates/PROJECT_TEMPLATE.md#L24-L42) und [AGENTS-Vorlage](https://github.com/Eidolf/Knowledge-Platform/blob/main/Templates/AGENTS_TEMPLATE.md#L31-L45) | Definieren README als Einstieg und trennen Architektur und Planung. Der Steckbrief betrifft die private Wissensbasis, nicht das Repository-README; diese Regeln begünstigen Trennung, enthalten aber keine konkrete Ausschlussliste für Root-READMEs. |
| [Bootstrap-Bestandsaufnahme](https://github.com/Eidolf/Knowledge-Platform/blob/main/Documentation/PROJECT_BOOTSTRAP_REVIEW.md#L38-L54) | Bevorzugt einen kleinen Einstieg und keine zusätzliche parallele Kontextdatei. Das vermeidet Doppelpflege, benennt aber nicht ausdrücklich den Ort für umfangreiche Nachweise. |
| [Architekturvorlage](https://github.com/Eidolf/Knowledge-Platform/blob/main/Architecture/PROJECT_TEMPLATE.md#L39-L47) | Ordnet Validierung der Architektur zu, nicht der Root-README; sie ist keine Ursache für eine Pflicht zu Testberichten in der README. |

**Einordnung:** Im geprüften Material wurde keine ausdrückliche Anweisung
gefunden, Test-, Übergabe- oder Benchmarkberichte in die Root-README zu
schreiben. Plausibel ist vielmehr eine Kombination aus allgemeinen
Aktualitäts- und Nachweispflichten, unklarer Zuordnung und fehlender
README-spezifischer Ausschlussregel. Dass dies die tatsächliche Ursache
einzelner früherer Copilot-Ausgaben war, lässt sich ohne deren konkrete
Prompts und Verlauf nicht beweisen.

Das beobachtete Ergebnis war im [historischen README-Stand](https://github.com/Eidolf/ER-MKV-Remux/blob/d582d6532e440a92caa02a24571fed0f558372d8/README.md)
sichtbar: Benchmark, einzelne Analyseergebnisse und Testabläufe standen dort
zusätzlich zu Verweisen auf ausführliche Dokumente. Dies belegt die damalige
Überladung dieses Projekts, aber nicht deren Verbreitung in allen Projekten.

Für eine ER-weite Einführung sollten die Knowledge-Platform, insbesondere
Dokumentationsstandard, Projektstart/Initialprompt und AGENTS-Vorlage, diesen
Standard als maßgebliche Quelle referenzieren und die obige Inhaltszuordnung
übernehmen. Bestehende Projektregeln und freigegebene KnowledgeBase-Einträge
sind anschließend auf widersprechende Anweisungen zu prüfen. Für eine
spätere ergänzende Prüfung gelten deren jeweilige Freigaben.
