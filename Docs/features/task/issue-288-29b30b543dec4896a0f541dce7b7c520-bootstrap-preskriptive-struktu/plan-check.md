# Plan-Gegenprüfung (5. Durchlauf)

## unbewiesen

- Die Freigabe des Regelabschnitts und der 30 IDs durch den Repository-Inhaber liegt nicht vor. Der Plan führt das richtig als Sperre; es ist keine Lücke.
- Build, Tests und Laufzeitverhalten nach den Verschiebungen sind geplant, nicht ausgeführt. Diese Prüfung hat keine Builds oder Tests gestartet.
- Die Verträglichkeit extern gepflegter Import-Plugins ist nur gegen die Plugins dieses Repositorys geprüft.
- Dieser Durchlauf hat die Änderungen der letzten Nachbesserung, eine Stichprobe und die Gesamtkonsistenz geprüft. Die übrigen Regeln, die Verwenderzahlen je ID (außer K5) und die Zählung der fest eingetragenen Texte zu A17 sind aus den früheren Durchläufen übernommen.

## kaputt

Am Plan ist kein Fehler mehr bekannt. Die drei Mängel im Bestand, die der Plan selbst unter „kaputt“ nennt (`.gitignore`-Eintrag, Aussage zu Entities in der Bestandsaufnahme, Hook `razor-l10n-check.py`), sind dort mit ihrer Behandlung beschrieben.

## unbekannt

Keine.

## Ergebnis

**Status:** Plan vollständig

0 Lücken. L23 ist behoben, beide Hinweise aus dem 4. Durchlauf sind umgesetzt. Der Plan ist in sich widerspruchsfrei und bereit für den Planungscommit. Die Umsetzung (Phase B) bleibt bis zur Freigabe gesperrt.

### Nachweisumgebung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S5 (gilt für alle Befunde) | Commit `890af6b`, Plan-Stand nach der vierten Nachbesserung | Windows, statische Prüfung: eigene Prüfskripte über die 841 getrackten Dateien, `git grep`, Lesen einzelner Dateien | `.gitignore` des Commits | keine | keine | lesend, geschrieben wurde nur dieser Bericht | Linux-CI nicht geprüft | laut Umgebungsbeschreibung der Entwicklungsmaschine, r2 (2026-12-27), Revision nachgelesen am 2026-12-28 |

### Änderungen der letzten Nachbesserung

| Änderung | Eigene Prüfung | Ergebnis |
|---|---|---|
| L23: R5 nimmt Abbilder aus, die eine Komponente oder ein ViewModel „in der eigenen Datei deklariert“, auch bei Mitverwendung durch die einbettende Komponente | `RecipeSelectDialog.razor` deklariert `RecipeListItem` (Zeile 138), liest ihn aus einer API-Antwort (Zeile 100) und gibt ihn über `OnConfirm` weiter (Zeile 69). `CookbookPage.razor:251` nimmt ihn entgegen | Richtig. Regeltext, Designentscheidung zu R5, Eintrag unter „Geprüft“ und Ergebnisspalte zu R5 stimmen überein; kein Widerspruch zu R6 und R12 |
| Folgeeintrag zu `UserAdminViewModel.UserRow` | Das ViewModel deklariert den Typ selbst (Zeile 215) und liest ihn aus API-Antworten (Zeilen 80 und 123). In anderen Dateien verwendet ihn nur sein Test | Richtig, gleiche Formulierung wie in R5 |
| Acht nach einem Thema benannte Testdateien | Testmethoden, Endpunkte und `using`-Zeilen gelesen | Alle acht richtig zugeordnet, Einzelheiten unten |
| R16: Prüfweg um `wwwroot/` erweitert, drei Fundstellen unter „Geprüft“ | Aufrufe, Einbindung und alle Texte in `wwwroot/` (ohne `lib/`) durchsucht | Richtig eingeordnet, Einzelheiten unten |

**Testdateien:**

- **`SessionInvalidationTests`:** Alle sechs Testmethoden laufen über `/api/session/…`. Sie benutzen zusätzlich `ITokenService` und `IUserService`, aber keinen Baustein aus `Security/`.
- **`ShareEndpointAuthenticationTests`:** Vier Testmethoden rufen API-Endpunkte auf, zwei die Freigabeseite.
- **`CookbooksImportSessionFileTests`, `SettingsCredentialAvailabilityTests`:** prüfen die Upload-Endpunkte bzw. `SettingsController`.
- **`FileSinkMigrationSmokeTests`, `TraceContextLoggingTests`:** prüfen das Datei-Log, das `Extensions/LoggingExtensions.cs` einrichtet.
- **`AIImportHandlerActivationTests`, `ProductiveImportPluginParserTests`:** prüfen Typen aus `Rezepte.Import.Plugins.*`; R18 nennt dafür `Rezepte.Tests/Services/Import/`.

**Texte in `wwwroot/`:** Es sind keine sichtbaren Oberflächentexte, R16 greift nicht.

- **`app.css:64`:** Die Klasse `blazor-error-boundary` erscheint nur, wenn eine `ErrorBoundary` eingebunden ist. Es gibt keine.
- **`js/auth.js:12` und `:14`:** `App.razor` lädt die Datei, aber nichts ruft `window.auth` auf.
- **Übrige Dateien:** Weitere Texte in den Skripten gehen nur in die Browser-Konsole. `manifest.json` enthält nur den App-Namen.

### Stichprobe in den Regeln mit den meisten Nachbesserungen

| Regel | Umfang | Ergebnis |
|---|---|---|
| R5 | Typen aus typisierten HTTP-Lesezugriffen, `[FromBody]`, `[FromForm]`, `ActionResult<T>` und typisierten `JsonSerializer`-Aufrufen gegen ihren Ablageort; dazu jeder Typ aus einer Razor-Datei oder einem ViewModel, den eine andere Datei verwendet | Keine neue Abweichung. Die 31 Records in 8 Controllern (A1) stimmen. `CreateRecipeDialog.DialogResult` wird nicht übertragen und liegt nach R12 richtig |
| R9 | Alle Dateien direkt in `Services/` nach Namensstamm | Genau die vier Stämme mit mindestens drei Dateien, die der Plan nennt (K3, K9, K11, A15), dazu K10 |
| R13 | Alle typisierten Konfigurationsbindungen und alle `*Options`-, `*Settings`- und `*Configuration`-Klassen | 11 gebundene Klassen, alle in `Configuration/`. Außerhalb liegen nur die vier bereits zugeordneten Typen |
| R16 | `wwwroot/`, alle `content:`-Angaben in CSS, alle Aufrufe von JavaScript aus Komponenten | Keine neue Abweichung |
| R18, R19 | Jede Testdatei in `Rezepte.Tests/` gegen den Ordner ihres Quelltyps | Jede Abweichung ist zugeordnet (K- oder A-ID, R19, R20 oder „Geprüft“). A9 stimmt mit 15 und 26 Dateien |

### Gesamtkonsistenz

| Prüfung | Ergebnis |
|---|---|
| Zahl der IDs | 16 K-IDs und 14 A-IDs, zusammen 30; gleich in Vorlage, Gate und Aufgabenliste |
| Jede K-ID in Umsetzungsschritten, Stabilitätsbilanz und Aufgabenliste | Vollständig. In „Änderungen an bestehenden Klassen“ fehlt nur K7, zu Recht: K7 ändert nur `.gitignore` |
| Jede ID in der Ergebnisspalte ihrer Regel | Vollständig |
| Regeln | 29 im Regeltext, 29 in den Prüfwegen |
| Befunde P1–P18 | Alle in der Querschnittsliste entschieden |
| Namespace-Vorgabe | Heute weichen genau die drei genannten Dateien mit eigenen Typen ab |
| Pfade verschobener Dateien als Text | Als vollständiger Pfad nur in `CalendarOccurrenceLocalTimeGuardTests`, wie im Plan beschrieben |
| „Nachweis der Sperre“ | `git status --short --ignored` zeigt nur die im Plan genannten bekannten Einträge |
| Genannte Dateinamen | Alle vorhanden; ausgenommen sind neu entstehende Dateien, Platzhalter und die im Plan selbst als fehlend oder nicht versioniert beschriebenen Dateien |

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. `AGENTS.md` enthält den freigegebenen preskriptiven Regelabschnitt | Schritte 1–5, R1–R29, Aufhebung der Ignorierung, Freigabenachweis mit F1–F5 | Szenarien 1, 2, 4, 5, 8, 10, 11, 12; Abgleich mit `approval.md` in Schritt 20 | Abgedeckt |
| 2. Freigegebene Konsolidierungen sind umgesetzt | Schritte 6–18, ein Commit je ID, Namespace-Tabelle | Bestehende Testreihen, manueller Aufruf, Szenarien 1, 3, 7 | Abgedeckt |
| 3. Nicht konsolidierte Abweichungen sind als Ausnahmen dokumentiert | A-Liste, Übernahme in Schritt 5, Regelabgleich in Schritt 1 und 20 | Szenarien 3, 9 | Abgedeckt |
| 4. Strukturdokumente sind synchronisiert oder verweisen auf die Konvention | Schritt 19, Verweise in Schritt 5 | Szenario 6 | Abgedeckt |

Scope-Klärung, Status aller fünf Ausschlüsse (bestätigt), Akzeptanzszenarien mit vollständigem Happy Path und fehlenden Ausgangsobjekten sind vorhanden. `querschnitt.md` existiert nicht.

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Registrierung mit und ohne Demo-Daten (K1, K3, K6, K15) | `RegisterTests` (bestehend) | Abgedeckt |
| security.txt einrichten und abrufen (K9) | `SecurityTxtBrowserTests` (bestehend) | Abgedeckt |
| Kalender und geplante Rezepte auf der Startseite (K1, K12) | Browser-Testreihe (bestehend), Komponententests, manueller Aufruf | Abgedeckt |
| Profil und Nutzungsstatistik (K1, K8) | Kein Browser-Test; manueller Aufruf ist Pflicht | Nicht erforderlich: Nur Ordner und Namespace ändern sich, die Restlücke ist benannt |
| Export, Exportliste, Download (K11, K15) | Kein Browser-Test; Unit-Tests, App-Start, manueller Aufruf | Nicht erforderlich: wie oben |
| Sicherung vor dem Update (K10) | Kein Browser-Test; Unit-Tests und App-Start | Nicht erforderlich: wie oben |
| Akzeptanzkriterien 1, 3 und 4 | Keiner | Nicht erforderlich: Dokumentation ohne Benutzerfluss |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

Diese Punkte blockieren den Planungscommit nicht.

- **Stagen:** Pfade mit `Docs/` schreiben und `.claude/` nicht aufnehmen. Ein Probelauf mit `git add -n` nimmt nur die Markdown-Dateien auf, die Testprotokolle bleiben ignoriert. Eine Textsuche fand in diesen Dateien keine lokalen Pfade oder Benutzernamen.
- **R13 und R15:** Eine künftige Options-Klasse mit festen Rate-Limit-Werten könnte unter beide Regeln fallen. Im Bestand gibt es keinen solchen Fall. Der Repository-Inhaber kann das am Gate klären, falls gewünscht.
