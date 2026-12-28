# Regelabgleich R1–R29 (Abschlussprüfung, Schritt 20 des Plans)

Dies ist die aktualisierte Fassung nach der Umsetzung. Sie ersetzt den Stand vor der Freigabe (Prüfung auf dem unveränderten Code bei `890af6b`), der in drei Zahlen ungenau war (R1: 0 statt 6 Root-Dateien in `Rezepte.Web/`, weil die Projektdatei selbst mitgezählt werden muss; R7: 19 statt 20 `DbSet`-Einträge; R10: `IRecipeShareService` fehlte in der Namensabweichungs-Liste). Die vollständige, mit Suchweg je Zeile dokumentierte Tabelle steht in `review-code.md`, Abschnitt „Gesamtprüfung (Schritt 20 des Plans)“ → „Regelabgleich R1–R29“; dieser Datei liegt dieselbe Prüfung zugrunde, hier als eigenständiges Artefakt für Aufgabe 65 festgehalten.

Durchgeführt am 2026-12-28 auf Commit `9d180d8`, in drei unabhängigen Durchgängen über den gesamten versionierten Bestand (869 Dateien):

1. **Datei → Regel:** Jede Datei hat eine Regel. Kein Treffer ist ohne Zuordnung.
2. **Inhalt → Ablageort und Ablageort → Inhalt:** je Regel wie in der Tabelle unten.
3. **Probe mit bekannten Fällen:** Auf `890af6b` finden die Prüfwege alle 16 K-IDs, alle 14 A-IDs und alle Einträge aus „Geprüft, keine Abweichung“ (`plan.md`) wieder. Gegenprobe: jeder Pfad und Typname der Ausnahmetabelle in `AGENTS.md` existiert; die genannten Anzahlen (A1: 31/8, A2: 19, A3: 12, A6: 35, A9: 15/26, A12: 11, A14: Snapshot + 6 Designer, A16: 20/12) stimmen.

## Ergebnis je Regel

| Regel | Suchweg | Treffer auf `9d180d8` | Zuordnung |
|---|---|---|---|
| R1 | Projekte gegen `Rezepte.sln`, Wurzel von `Rezepte.Web/` | 11 von 11 Projekten, 6 Dateien in der Wurzel (Projektdatei, Start, Version, Projektkonfiguration) | regelkonform |
| R2 | Gleichnamige Dateien in Host und SDK, Host-Typen in Plugins | 2 doppelte Dateien | A4; Host-Typen „Geprüft“ |
| R3 | Implementierungen von `IImportPlugin` | 5 | regelkonform |
| R4 | Namespace je `*.cs` gegen Ordner, `@namespace` in Razor | 1 Abweichung; 3 Dateien ohne Namespace; 1 `@namespace`, passt zum Ordner | A6; `GlobalUsings.cs` und `Program.cs`-Dateien erlaubt |
| R5 | Rückgaben und Request-Körper aller Controller, Client-Aufrufe, `JsonSerializer`; alle Typen in `Dtos/` | 31 Records in Controllern, 19 `Export*Dto`, 8 Typen in `Dtos/` | A1, A2; übrige „Geprüft“ |
| R6 | Klassen in `ViewModels/`, `ViewModel` außerhalb | 3, außerhalb keine | regelkonform |
| R7 | `DbSet<T>` gegen Ablageort, alle Enums, DbContext, Migrationen | 20 `DbSet`-Einträge, davon 1 außerhalb (`BackgroundJob`); 7 Enums in C#, 3 private in Razor | A14; 3 Enums „Geprüft“ |
| R8 | Ableitungen von `ControllerBase` | 20 Dateien, außerhalb keine | regelkonform |
| R9 | Dateien direkt in `Services/` nach Namensstamm, Inhalt der Themenordner | 25 flache Dateien, ein Stamm mit mindestens drei Dateien (`Recipe`, 4) | A15 |
| R10 | 40 Interfaces gegen Dateiname und Ordner der Implementierung | 12 abweichende Dateinamen (inkl. `IRecipeShareService` in `RecipeShareService.cs`), kein abweichender Ordner | A3 |
| R11 | Verwender aller Service-Typen | `RecipeCreateIngredient` wird von anderen Themen genutzt, liegt aber bei seinem Service | regelkonform, A15 |
| R12 | `@page`, Verwender, `*.razor.css`, C#-Dateien in `Components/` | 15 CSS-Dateien neben ihrer Komponente; keine Seite ohne Route in `Pages/`, keine mit Route außerhalb | regelkonform |
| R13 | Bindungen, `*Options` und `*Settings`, statische Bibliothekseinstellungen | 4 Typen außerhalb von `Configuration/` | „Geprüft“ |
| R14 | Erweiterungsmethoden, DI-Registrierungen, Dateien in `Extensions/` | 3 abweichende Dateien; 2 `Use…`-Methoden bei ihrer Middleware | A7; `DataProtectionKeyRing` „Geprüft“ |
| R15 | Anmeldung, Passwörter, Schlüssel, Rate Limits, Adressprüfung, Enricher, Prozessoren, Middleware, Health Checks | eigene Bausteine außerhalb: `TokenService`, `LogRedaction`, `TraceContextEnricher` | A16, A7; übrige nur Nutzung oder „Geprüft“ |
| R16 | Alle `*.resx`; neue Zeichenketten in C# und Razor seit `890af6b` | 1 Ressourcendatei, keine neue Zeichenkette | Bestand A17 |
| R17 | CSS, JavaScript, HTML, Bilder, Schriften, Archive im ganzen Repository | keine Datei am falschen Ort | regelkonform; `release.config.js` R25, `status.html` R28 |
| R18 | Testklasse gegen Ordner der Quelle | 67 passend, 40 mit anderem Ordner, 13 ohne namensgleiche Quelle | 38 Dateien A9; übrige „Geprüft“ (nach Thema benannt, Wächtertests) |
| R19 | Tests mit Zugriff auf Repository-Dateien; Inhalt von `Deployment/`, `Scripts/`, `ContractExport/` | 4, 1 und 1 Datei | A10; übrige regelkonform |
| R20 | Dateien ohne Testmethode außerhalb von `TestHelpers/` | 3 Testbasisklassen | regelkonform |
| R21 | Browser-Projekt je Ordner | keine Abweichung | regelkonform |
| R22 | Projekte nur für Tests | `Rezepte.Updater.TestHost` | A11 |
| R23 | Alle Skripte außerhalb von `wwwroot/` und `site/` | nur `scripts/`, `.githooks/` und `release.config.js` | regelkonform; letzte R25 |
| R24 | Alle Dateien in `.github/` | 19 | regelkonform |
| R25 | Root-Dateien, `lib/`, `contract-baselines/`, `*.dll`, `*.nupkg` | 4 DLL, 1 Paket am vorgesehenen Ort | regelkonform |
| R26 | Alle `*.md`, Ordner und Dateien in `Docs/` | 15 Dateien direkt in `Docs/`, 29 in `Docs/help/`, jeder Unterordner mit `index.md` | regelkonform |
| R27 | Änderungsprotokolle | 2 | regelkonform |
| R28 | `Docs/features/`, `Docs/projects/` | 11 Aufgabenlisten am alten Ort | A12 |
| R29 | Laufzeitordner mit `git check-ignore` | `exports/`, `update-backups/`, `updates/`, `plugins/`, `logs/`, `data-protection-keys/` ignoriert; `AGENTS.md` nicht mehr ignoriert | regelkonform |

**Grenzen der Suche:** Die Suchen arbeiten mit Textmustern, nicht mit einem Syntaxbaum. Bei R16 wurden nur neue Texte gesucht; der Bestand ist mit A17 ausgenommen und wurde nicht neu gezählt.

## Gesamtergebnis

**Kein neuer, nicht zugeordneter Befund.** Jeder Treffer ließ sich einer K-ID, einer A-ID oder einem „Geprüft, keine Abweichung“-Eintrag aus `plan.md` zuordnen. Die drei Ungenauigkeiten der Vorgängerfassung (R1, R7, R10) sind in der Tabelle oben korrigiert; sie betrafen nur die Zählung, nicht die Zuordnung, und hatten keinen Einfluss auf die Freigabeentscheidung, da die betroffenen Regeln (R1, R7, R10) ohnehin als „regelkonform“ bzw. mit der bereits bekannten Ausnahme (A3, A14) galten.
