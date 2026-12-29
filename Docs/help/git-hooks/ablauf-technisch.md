← [Zurück zur Übersicht](../index.md)

# Git-Hooks — Technischer Ablauf

## Übersicht

Vor einem Commit werden blockierende Prüfungen auf gestagten Dateien ausgeführt. Vor einem Push werden zusätzliche blockierende Prüfungen auf dem gesamten Repository ausgeführt. Beide Hooks sperren `main` und `staging`.

## Ablauf

### 1. Branch-Blocker

`pre-commit` und `pre-push` ermitteln den aktuellen Branch. Commits und Pushes auf `main` oder `staging` werden mit Fehlermeldung abgelehnt.

### 2. pre-commit — gestagte Dateien

Beteiligte Komponenten:

- `.githooks/pre-commit` — Einstiegspunkt.
- `.githooks/translation-check.py` — prüft RESX-Header, Paketkonsistenz und `Localizer`-/`nameof(UiStrings....)`-Schlüssel gegen `.resx`; bei einer gestagten `.resx`-Änderung wird dafür auf alle Quelldateien unter `Rezepte.Web/` ausgeweitet statt nur auf die gestagten Dateien.
- `.githooks/csproj-xmldoc-check.py` — prüft `GenerateDocumentationFile` und `CS1591`-Fehler in `.csproj` sowie Vollständigkeit der XML-Doku in gestagten `.cs`.
- `.githooks/razor-l10n-check.py` — prüft bei jeder gestagten `.razor`-Datei unverändert hartkodierte Texte in lokalisierbaren Attributen und mehrwortigen Textknoten; zusätzlich meldet es bei `.razor`-Dateien und `Rezepte.Web/ViewModels/*.cs` neu eingeführten Text (Einzelworte, mehrzeilige Textknoten, Meldungen in `@code`/ViewModels, Validierungsattribute ohne Ressourcenverweis) durch Vergleich der gestagten Fassung mit der `HEAD`-Fassung derselben (umbenennungssicher ermittelten) Datei. Ein `l10n-ignore: <Grund>`-Kommentar auf derselben Zeile schließt einen Fund aus; Zeilen mit `Log…(`, `throw`, `…Exception(` oder `nameof(` werden nie gemeldet.
- `.githooks/razor-usage-check.py` — warnt bei falscher Razor-Komponentenverwendung (im pre-commit nicht blockierend).
- `.githooks/no-notimplemented-check.py` — warnt bei `throw`-only Membern (im pre-commit nicht blockierend).
- `.githooks/enum-coverage-check.py` — warnt bei Enums, die in Tests nicht ausreichend abgedeckt sind (im pre-commit nicht blockierend).
- `.githooks/check-encoding.ps1 -Staged` — prüft Kodierung (BOM, ASCII-Ersatzschreibungen).
- `dotnet format <solution> --verify-no-changes --no-restore` — prüft Formatierung.

### 3. pre-push — Repository-weit

Beteiligte Komponenten:

- `.githooks/pre-push` — Einstiegspunkt.
- `.githooks/no-notimplemented-check.py --all --strict` — blockierend: keine `throw`-only Member.
- `.githooks/razor-usage-check.py --all --strict` — blockierend: alle `@page`-Dateien und `typeof(...)`-Referenzen korrekt.
- `.githooks/enum-coverage-check.py --all --strict` — blockierend: jeder Enum-Wert mindestens einmal in Tests referenziert.

### 4. Manueller Audit des Altbestands

`razor-l10n-check.py --all` und `translation-check.py --all` prüfen statt der gestagten Dateien das gesamte Repository (bzw. alle Quelldateien unter `Rezepte.Web/`). Bei `razor-l10n-check.py` enden dabei nur Treffer der neuen, altbestandssensitiven Regeln (`AGENTS.md`-Ausnahme A17) mit Exit 0 und werden stattdessen als nicht blockierender Bericht je Datei ausgegeben; ein Verstoß gegen die ursprünglichen, für ganze Dateien geltenden Regeln bleibt Exit 1. `translation-check.py` kennt keinen solchen Altbestand: Mit `--all` bleibt es ebenso blockierend wie im gestagten Modus und endet mit Exit 1, sobald irgendwo im geprüften Bereich ein tatsächlich fehlender Übersetzungsschlüssel verwendet wird. Beide Aufrufe sind nicht Teil von `pre-commit` oder `pre-push` und werden manuell ausgeführt, etwa vor einer größeren Lokalisierungsbereinigung.

## Fehlerbehandlung

Wenn ein Check fehlschlägt, wird der Prozess mit einem Exit-Code ungleich 0 beendet und die Fehlermeldungen werden auf der Konsole ausgegeben.
