# Plan-Gegenprüfung

## unbewiesen

- Freigabe des Regelabschnitts und der IDs K1–K7 und A1–A13 durch den Repository-Inhaber liegt nicht vor. Das ist im Plan korrekt als Sperre geführt und keine Lücke.
- Build, Tests und Laufzeitverhalten nach den Verschiebungen: geplant, nicht ausgeführt. Diese Prüfung hat keine Builds oder Tests gestartet.
- Verträglichkeit extern gepflegter Import-Plugins: nur gegen die Plugins dieses Repositorys geprüft.
- Vollständigkeit der hier genannten zusätzlichen Abweichungen: Gesucht wurde regelweise mit Textsuche (R4, R5, R9–R15, R18, R20, R21). Weitere Abweichungen sind nicht ausgeschlossen.

## kaputt

- Die Ausnahmeliste des Plans ist unvollständig (L1–L5). Mit dem jetzigen Stand würde der monatliche Review Bestandsdateien als Verstoß melden, die der Plan nicht kennt.
- `approval.md` ist als dauerhafter Nachweis geplant, liegt aber in einem Verzeichnis, das der Lifecycle am Ende löscht (L8).

## unbekannt

- Ob der Repository-Inhaber die zusätzlichen Abweichungen konsolidieren oder als Ausnahme führen will. Das entscheidet er am Gate, dafür müssen sie in der Vorlage stehen.

## Ergebnis

**Status:** Plan lückenhaft

12 Lücken: 9 Planbestandteile (L1–L9) und 3 Testanforderungen (T1–T3). Schwerpunkt ist das dritte Akzeptanzkriterium.

### Nachweisumgebung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 (gilt für alle Befunde) | Commit `890af6b`, Plan-Stand 2026-12-28 | Windows, rein statische Prüfung mit `git ls-files`, `git grep` und Namespace-Abgleich aller getrackten `*.cs` | `.gitignore` des Commits | keine | keine | lesend, geschrieben wurde nur dieser Bericht | Linux-CI nicht geprüft | laut Umgebungsbeschreibung der Entwicklungsmaschine, r2 (2026-12-27), geprüft am 2026-12-28 |

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. `AGENTS.md` enthält den freigegebenen preskriptiven Regelabschnitt | Schritte 1–4, Regeln R1–R29, Aufhebung der Ignorierung | Szenarien 1, 4, 5; Abgleich mit `approval.md` in Schritt 13 | Lücke (L6: Abgrenzung nicht eindeutig; L8: Nachweis nicht dauerhaft) |
| 2. Freigegebene Konsolidierungen sind umgesetzt | Schritte 5–11, ein Commit je ID, Namespace-Tabelle | Bestehende Testreihen, Szenarien 1, 3, 7 | Lücke (L5: K3 verstößt gegen R20; T3: Stabilitätsbilanz) |
| 3. Nicht konsolidierte Abweichungen sind als Ausnahmen dokumentiert | A1–A13, Übernahme in Schritt 4 | Nur Abgleich `AGENTS.md` gegen `approval.md` | Lücke (L1–L5, L7, T1) |
| 4. Strukturdokumente sind synchronisiert oder verweisen auf die Konvention | Schritt 12: `Docs/project-structure.md`, `.github/copilot-instructions.md`; Schritt 4: `CLAUDE.md`, `README.md`, `Docs/index.md` | Szenario 6 | Umsetzung abgedeckt, Nachweis widersprüchlich: Lücke (L9) |

## Fehlende oder unvollständige Testanforderungen

- [ ] **T1 – Vollständigkeit der Ausnahmeliste (Akzeptanzkriterium 3).** Kein Schritt vergleicht den Bestand mit den Regeln R1–R29. Schritt 13 prüft nur, ob `AGENTS.md` zu `approval.md` passt; eine unvollständige Liste bliebe so unbemerkt. Nötig ist ein einmaliger manueller Abgleich je Regel vor der Vorlage in Phase A und erneut in Schritt 13. Scope-Ausschluss 2 steht dem nicht entgegen, er schließt nur eine dauerhafte Automatik aus.
- [ ] **T2 – Nachweis der Sperre (Szenario 2).** `git diff` gegen `890af6b` zeigt keine unversionierten Dateien. Eine verfrüht angelegte `AGENTS.md` wäre zusätzlich durch `.gitignore:415` verborgen, auch in `git status`. Nötig sind `git status --short --ignored` und eine direkte Prüfung, dass `AGENTS.md` fehlt.
- [ ] **T3 – Stabilitätsbilanz unvollständig (Betriebsvertrag Abschnitt 4).** K4 (`IRecipeService`) und K7 (`.gitignore`) fehlen ganz. Bei K1 ist die Restlücke zu eng: `UserStatsController` hat weder Unit- noch Browser-Test, und für `UsersController` wurde nur ein CSRF-Test von `/api/users/me` gefunden. Der Plan nennt nur den fehlenden Browser-Test der Nutzungsstatistik. Entweder als Restlücke benennen oder Profil und Nutzungsstatistik nach K1 einmal manuell aufrufen.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Registrierung mit und ohne Demo-Daten (K1, K3, K6) | `RegisterTests` (bestehend), prüft auch Kalendereinträge | Abgedeckt |
| Kalenderdialog (K1) | `BlazorCleanupSmokeTests` (bestehend), dazu `CalendarEventDialogTests` | Abgedeckt |
| Profil und Nutzungsstatistik (K1) | Keine gezielte Prüfung gefunden | Neuer E2E-Test nicht erforderlich: Nur Namespace und Ordner ändern sich, Verweisfehler zeigt der Build. Restlücke benennen (T3) |
| Akzeptanzkriterien 1, 3 und 4 | Keiner | Nicht erforderlich: reine Dokumentation ohne Benutzerfluss |

Der Verzicht auf neue E2E-Tests ist nachvollziehbar begründet. Die Regel „geringere Testanzahl gilt als Fehler“ ist eine passende Absicherung für K3, K5 und K6.

## Fehlende oder unvollständige Planbestandteile

### Abweichungen, die weder konsolidiert noch als Ausnahme geführt sind

- [ ] **L1 – A3 nennt 9 statt 12 Interfaces (R10).** Es fehlen `IUserService` (`Services/UserService.cs:27`), `IUpdateBackupService` (`Services/UpdateBackupService.cs:9`) und `IApplicationUpdateSettingsService` (`Services/Updates/ApplicationUpdateSettingsService.cs:12`). A3 ist ausdrücklich als abschließend bezeichnet.
- [ ] **L2 – `Controllers/UserStatsController.cs` hat keinen Namespace (R4).** Der Plan zählt nur Dateien „mit Namespace-Deklaration“ und übersieht diese dadurch. Der Abgleich in Schritt 13 („zulässige Abweichung nur A6“) würde daran scheitern. K1 ändert die Datei ohnehin; die Ergänzung von `Rezepte.Web.Controllers` bietet sich dort an.
- [ ] **L3 – Weitere Themen liegen flach in `Services/` (R9).** Mit derselben Regel, die K3 begründet, weichen ab:
  - SecurityTxt: 4 Dateien (`ISecurityTxtRenderer`, `SecurityTxtRenderer`, `ISecurityTxtSettingsService`, `SecurityTxtSettingsService`)
  - Export: 3 Dateien (`ExportService`, `ExportCleanupService`, `ExportCleanupHostedService`)
  - `UpdateBackupService.cs`, obwohl `Services/Updates/` existiert und der einzige fachliche Verwender dort liegt
- [ ] **L4 – Einzelne Abweichungen von R12, R14 und R18.**
  - R12: `Components/Pages/ScheduledRecipes.razor` hat keine Route und wird als Komponente in `Home.razor` eingebunden.
  - R14: `RedirectToRegisterMiddlewareExtensions` und `RequestLoggingMiddlewareExtensions` stehen in den Dateien unter `Middleware/`.
  - R18: `ApplicationUpdatePreInstallHandlerTests`, `ApplicationUpdateSettingsServiceTests` (Quelle in `Services/Updates/`) und `DemoDataSeedingJobHandlerTests` (Quelle in `BackgroundJobs/Handlers/`) spiegeln den Quellordner nicht. A9 deckt nur `Components/` und `Services/Import/` ab.
- [ ] **L5 – Test-Hilfsklassen außerhalb von `TestHelpers/`, und K3 widerspricht R20.**
  - Nicht erfasst: `ViewModels/ApiClientTestFactory.cs`, `Services/Import/StubWorkspaceProvider.cs`, `Services/Import/ThrowingWorkspaceProvider.cs`.
  - K3 verschiebt die gemeinsame Hilfsklasse `DemoDataSeederMocks` nach `Rezepte.Tests/Services/DemoData/`. Nach R20 gehört sie nach `TestHelpers/`; die Konsolidierung erzeugt so eine neue Abweichung.
  - Zu klären ist auch, ob Testbasisklassen (`*TestsBase.cs`, 3 Dateien) unter R20 fallen. Eine mögliche Lösung: R20 auf themenübergreifende Hilfsklassen begrenzen.

### Regeln und Herleitung

- [ ] **L6 – Abgrenzung von R5, R11 und R15 ist nicht eindeutig.** Das Issue verlangt je Artefaktart genau einen Ort, Szenario 5 prüft das.
  - R5 gegen R11: R11 gilt nur für Typen, die „nur ein Service“ verwendet. `SharedRecipeView`, `RecipeCreateStep`, `PluginSourceSaveRequest` und `ApplicationUpdateSettingsItem` liegen bei ihrem Service, werden aber auch von Controllern oder Komponenten genutzt. Nach dem Wortlaut fielen sie unter R5 und wären undokumentierte Abweichungen.
  - R15 gegen R9: `TokenService`, `AntiForgeryHandler`, `ApiAuthHandler` und `CircuitAuthHandler` liegen in `Services/`, lassen sich aber auch als Sicherheitskomponenten nach `Security/` einordnen.
- [ ] **L7 – Befunde P9 und P18 der Bestandsaufnahme ohne ausdrückliche Entscheidung.** Die Aussage, alle Fundstellen seien über K1–K7 und A1–A13 entschieden, stimmt so nicht.
  - P9 (`lib/nuget/`, `wwwroot/lib/`, `contract-baselines/`) ist nur mittelbar durch R17 und R25 geregelt.
  - P18: Die zweite `package.json` in `scripts/screenshots/` und `THIRD-PARTY-NOTICES.md` neben `Docs/dependencies.md` kommen im Plan nicht vor.
  - Es genügt je ein Eintrag unter „Geprüft, keine Abweichung“.

### Freigabenachweis und Dokumente

- [ ] **L8 – `approval.md` ist als alleiniger Nachweis nicht gesichert.** Inhalt und Zeitpunkt sind gut beschrieben, drei Punkte fehlen:
  - **Commit:** Kein Schritt nimmt die Datei in einen Commit auf. Der Planungscommit liegt vor der Freigabe, und Schritt 4 führt sie nicht auf.
  - **Verbleib:** Der Lifecycle entfernt am Ende das Feature-Verzeichnis (`git rm -r`, auch in `todo.md` vorgesehen). Der Plan nennt die Datei dennoch „dauerhafter Nachweis“. Festzulegen ist, ob die Git-Historie genügt oder ob die Entscheidung zusätzlich an einem bleibenden Ort steht, etwa in Commit-Text oder Pull-Request-Beschreibung.
  - **Teilentscheidung:** Der Wiedereinstieg richtet sich danach, ob `approval.md` existiert. Festzulegen ist, dass die Datei erst nach Entscheidung über Regeltext und alle IDs entsteht oder offene IDs ausdrücklich als gesperrt ausweist.
- [ ] **L9 – Szenario 6 ist mit Schritt 12 nicht erfüllbar.** Schritt 12 ändert in `.github/copilot-instructions.md` nur 4.1, 4.2 und Abschnitt 7, „übrige Richtlinien unverändert“. Abschnitt 4.3 (.NET MAUI) nennt weiter Ordner wie `/Views`, die es nicht gibt. Entweder 4.3 einbeziehen oder das Szenario auf die geänderten Abschnitte begrenzen.

## Hinweise

### Geprüft und in Ordnung

- **Pflichtstufe 3 ist schlüssig.** Alle vier Kriterien sind einzeln und nachvollziehbar verneint. Am ehesten strittig ist Kriterium 4 wegen des monatlichen Reviews; selbst mit einem Ja dort bliebe es bei einem von vier, und dienstförmig ist ein Vorhaben erst ab zwei. Der Bezug von K3 zu einem Hintergrundjob ist offen benannt und über die Stabilitätsbilanz abgesichert. Eine Kettenmatrix ist nicht erforderlich.
- **Freigabe in der Arbeitssitzung ist durchgängig umgesetzt:** Phase A, Gate, Umsetzungsschritte 1–3, Szenarien 1–4, Designentscheidungen und Aufgabenliste stimmen überein. Kein Schritt setzt noch einen Issue-Kommentar voraus.
- **Namespace-Tabelle und Verwenderzahlen für K1, K3, K5 und K6 stimmen** mit dem Bestand überein (10, 3, 19 und 1 Verwender). Fest eingetragene Pfade auf die verschobenen Dateien wurden außerhalb der Feature- und Projektartefakte nicht gefunden.
- **Die Commit-Reihenfolge ist widerspruchsfrei.** K1 vor K2 (`AuthDtos.cs`) und K5 vor K3 (`DemoDataSeederTests_Sequence`) sind richtig begründet, die übrigen Schritte sind voneinander unabhängig.
- **A1 (31 Records in 8 Controllern) und A2 (19 Typen) sind korrekt gezählt.**
- Scope-Klärung, Status der Scope-Ausschlüsse und vollständiger Happy Path sind vorhanden. `querschnitt.md` existiert nicht.

### Kleinere Punkte für die Nachplanung (keine Lücken)

- Die Suche nach `Rezepte.Web.Dto` muss auf ganze Wörter begrenzt sein, sonst trifft sie auch `Rezepte.Web.Dtos`.
- K6: `RegisterTests.cs` bindet `Rezepte.Tests.Browser.Infrastructure` bereits ein. Das `using` auf `Auth` ist deshalb zu entfernen, nicht zu ersetzen.
- Scheitert eine Konsolidierung und der Inhaber entscheidet auf Ausnahme, muss `AGENTS.md` nachträglich ergänzt werden. Dafür fehlt ein Schritt.
- Phase A, Punkt 4 („Vor dem Absenden prüfen“) steht nach den Punkten 2 und 3, in denen bereits vorgelegt wird.
- A5, A8, A13 und die Datei ohne Issue-Nummer in A12 verletzen nach dem Wortlaut keine Ablageregel. Sie passen eher unter „Geprüft, keine Abweichung“.
- R18 regelt nur Tests zu `Rezepte.Web/`. Für Tests der Projekte `Rezepte.Import.*` fehlt eine Aussage, ebenso in R12 für Komponenten direkt unter `Components/` (`App.razor`, `Routes.razor`, `RedirectToLogin.razor`).
- A6: Die eigene Zählung ergibt 35 statt 36 Dateien mit `ApiClient`. Für die Entscheidung ist das unerheblich.
