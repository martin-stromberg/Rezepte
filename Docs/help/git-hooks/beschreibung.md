← [Zurück zur Übersicht](../index.md)

# Git-Hooks — Beschreibung

## Zweck

Die Git-Hooks sorgen dafür, dass jede Änderung vor dem Commit oder Push automatisch auf Konsistenz, Formatierung, Vollständigkeit der Übersetzungen, XML-Dokumentation und Testabdeckung geprüft wird. Dadurch bleibt der Code im Repository konsistent und wartbar.

## Funktionsweise

Bevor ein neuer Commit geschrieben wird, prüft der `pre-commit`-Hook die gestagten Dateien auf Übersetzungskonsistenz, XML-Dokumentation, Lokalisierung der Benutzeroberfläche, Formatierung und Kodierung. Bevor Änderungen an das Remote-Repository übertragen werden, prüft der `pre-push`-Hook das gesamte Repository auf unvollständige Implementierungen, falsche Verwendung von Razor-Komponenten und nicht abgedeckte Enum-Werte.

Die Lokalisierungsprüfung (`razor-l10n-check.py`, `translation-check.py`) meldet dabei auch neu eingeführten hartcodierten Text und fehlende Übersetzungsschlüssel, lässt aber den dokumentierten Altbestand (`AGENTS.md`-Ausnahme A17) unangetastet: `razor-l10n-check.py` vergleicht dafür die gestagte Fassung jeder Datei mit ihrer Fassung in `HEAD`, umbenennungssicher, und meldet nur Text, der dabei neu hinzugekommen ist. `translation-check.py` prüft dagegen, ob jeder verwendete Übersetzungsschlüssel in der `.resx` existiert, unabhängig vom `HEAD`-Stand — hier gibt es keinen Altbestand, der absichtlich ausgenommen wird: Ein verwendeter Schlüssel muss immer vorhanden sein. Ein Kommentar `l10n-ignore: <Grund>` auf derselben Zeile schließt bei `razor-l10n-check.py` einen einzelnen Fund gezielt aus.

## Beispiele

- Ein Entwickler stellt eine neue Razor-Komponente fertig. Der `pre-commit`-Hook überprüft, ob alle sichtbaren Texte über den Localizer aufgelöst sind, bevor der Commit erstellt wird.
- Ein Entwickler baut eine neue API-Methode. Der Hook stellt sicher, dass alle öffentlichen Member mit `///`-Dokumentation versehen sind.
- Beim Push auf einen Feature-Branch prüft der `pre-push`-Hook, dass keine `NotImplementedException`-Stubs und keine ungenutzten Razor-Seiten mehr im Code vorhanden sind.

## Einschränkungen

- Die Hooks verlangen, dass Python, das .NET SDK und PowerShell auf dem Entwicklungsrechner verfügbar sind.
- Direkte Commits und Pushes auf `main` und `staging` werden abgelehnt.
- Mit dem Parameter `--all` prüfen `razor-l10n-check.py` und `translation-check.py` statt der gestagten Dateien alle vorhandenen Dateien ihrer jeweiligen Art. `razor-l10n-check.py` durchsucht dabei das gesamte Repository nach `.razor`-Dateien und gibt den neu erkennbaren Altbestand seiner Text- und Meldungsregeln nur als Bericht aus (Exit 0); ein Verstoß gegen die ursprünglichen, für ganze Dateien geltenden Regeln bleibt aber auch mit `--all` Exit 1. `translation-check.py` prüft bei der Suche nach verwendeten Schlüsseln in jedem Modus, auch mit `--all`, nur Quelldateien unter `Rezepte.Web/` (nicht das übrige Repository) und endet mit `--all` mit Exit 1, sobald dort ein tatsächlich fehlender Übersetzungsschlüssel verwendet wird — dafür gibt es keinen nicht blockierenden Altbestands-Modus. Ungenutzte Schlüssel erkennt keines der beiden Skripte.
