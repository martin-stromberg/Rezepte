# Test-Ergebnisse

## unbewiesen

- **Akzeptanzszenarien 3 (Admin-Verwaltung), 5 (Update einer Bestandsinstallation) und 6 (Alt-Export-Wiederherstellung) sowie Hook-Szenario 7 (`git commit`):** nicht real durchgeführt. Begründung: E2E 6–8 existieren nicht (siehe unten), Szenario 5 erfordert eine Datenbank des Stands `9cc7651`, Szenario 7 einen echten Commit. Für diese Punkte gibt es keinen Nachweis.
- **Migration `RemoveUserEmail` auf Bestandsdaten:** Die reale Abnahme lief auf einer frisch erzeugten Datenbank. Der Upgrade-Pfad mit Benutzern mit E-Mail und Rezepten ist nur durch `RemoveUserEmailMigrationTests` belegt, ob diese Tests tatsächlich mit Bestandsdaten prüfen, wurde hier nicht nachgelesen.
- **Alt-Exporte mit Feld `email`:** Kein realer Alt-Export geprüft; nur die Unit-Ebene.
- **`dotnet format --verify-no-changes` (Commit-Gate, CR-2 aus `review-code.md`):** nicht ausgeführt. Der Befund aus dem Code-Review (CRLF in der Migration) ist damit weder bestätigt noch widerlegt.
- **Fehlerpfad der Anwendung:** Nicht provoziert. Die Fehlerseite und Fehlerleiste sind nur über die Browser-Tests bzw. Plan-Review bekannt; die reale Abnahme hat sie nicht ausgelöst.
- **Produktionsparität:** Die Abnahme lief lokal ohne TLS, ohne PathBase `/Rezepte`, ohne Caddy, auf einer leeren Datenbank und ohne Produktivdaten. Die Paritätslücke laut Umgebungsbeschreibung (Abschnitt 11) bleibt bestehen. Produktivdaten wurden nicht gezogen und nicht verwendet.
- **Lizenzen, Sicherheit, Migrationen mit echten Daten:** nicht Gegenstand dieses Laufs.
- **Stabilitätsbilanz (Betriebsvertrag §4):** Nicht geführt. Die Stufe 3 (nicht dienstförmig) erfordert sie nach dem Vertrag nicht; Fortbestand des übrigen Bestands (z. B. Demo-Daten, Session-Invalidierung, Hook-Regressionen) ist nur durch die Unit- und Browser-Suite belegt.
- **Gesamtpfad über `pre-commit`:** Kein echter `git commit` ausgeführt; nur die Hook-Skripte im `--all`-Modus.

## kaputt

- **Fehlende Planned-E2E-Tests (Pflicht laut `plan.md`):**
  - E2E 2 `Register_WithReservedUsername_ShowsGermanError` (`RegisterTests`): nicht vorhanden.
  - E2E 3–5 (`UserAccountBrowserTests`) und E2E 6–7 (Admin-Verwaltung): Datei existiert nicht.
  - E2E 8 (`LegacyExportRestoreBrowserTests`, `BackupRestorePageObject`, `RestoreTestsAppFixture`): existieren nicht.
  - Die Abläufe von E2E 3–5 wurden dennoch manuell über Playwright geprüft (siehe Abschnitt Reale Abnahme). Das ersetzt die fehlenden automatisierten Tests nicht.
- **Sichtbare Restbefunde aus dem Hook-Bericht `razor-l10n-check.py --all`:** 25 Dateien mit Altbestand, davon nur `MainLayout.razor` unter den bearbeiteten Dateien. Erwartet laut Plan: „Rezepte", „Kochbücher", „Kalender", „Einkaufsliste", „Einrichtung", „Benutzermenü", „ID:", „Abmelden", „Anmelden" und die Fußzeile. Die Fehlerleiste taucht im Bericht nicht mehr auf. Wie geplant, aber dennoch offene Lokalisierung (Ausschluss 1).
- **Keine Abweichung in den übrigen bearbeiteten Dateien** (`UserProfile.razor`, `UserAdmin.razor`, `Register.razor`, `Error.razor`, `UserProfileViewModel.cs`, `UserAdminViewModel.cs`): keine Treffer im `--all`-Bericht.

## unbekannt

- **Ob die Abweichungen aus dem Code-Review (CR-3 Kodierung in `translation-check.py`, CR-4 Fehlalarme in `razor-l10n-check.py`, CR-7 umgangene Schlüsselprüfung in `AuthController`) durch die aktuelle Arbeitskopie behoben sind:** Nicht erneut geprüft. Die Hook-Läufe `--all` sind grün, sagen aber nichts über gestagte Umlaut-Pfade oder Fehlalarme aus.
- **Verhalten der Anwendung bei Demo-Daten-Anlage nach Registrierung mit gesetzter Checkbox:** nicht geprüft (Standard ohne Checkbox im Lauf).

## Ergebnis

**Status:** Fehler vorhanden

Begründung: Geplante E2E-Szenarien 2–8 fehlen im Testlauf (Status laut Schritt 3 der Anweisung: „Fehler vorhanden“). Die Unit- und Browser-Läufe sind grün, die reale Abnahme des Happy Path (Akzeptanzszenarien 1 und 2) ist erfolgreich.

### Testläufe

| Lauf | Befehl | Gesamt | Bestanden | Fehlgeschlagen | Übersprungen | Ergebnis |
|---|---|---|---|---|---|---|
| Unit (`Rezepte.Tests`) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --no-build` (Debug, Solution vorher gebaut) | 1246 | 1244 | 0 | 2 | Exit 0 |
| Browser (`Rezepte.Tests.Browser`) | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release --no-build` (Solution vorher `-c Release` gebaut) | 60 | 60 | 0 | 0 | Exit 0 |

Vergleich mit dem Ausgangslauf aus `inventory/test-results/baseline-*.log`: Unit 1200 gesamt / 1198 bestanden / 2 übersprungen (Ausgangslauf) → 1246 / 1244 / 2 (jetzt): +46 Tests, Übersprungene unverändert. Browser 60/60 unverändert, obwohl E2E 1 angepasst wurde.

Hinweis: Der Browser-Lauf meldete eine nicht bereinigbare Testdatei (`TempDirectoryCleanup`, `Rezepte.Tests.PhotoImportPlugin.dll` gesperrt). Der Lauf selbst wurde dadurch nicht als fehlgeschlagen gewertet.

## Fehlgeschlagene Tests

Nur hier geführt, weil der Status „Fehler vorhanden“ ist:

### Rezepte.Tests.Browser (geplante E2E aus plan.md, nicht vorhanden)

- **E2E 2 `Register_WithReservedUsername_ShowsGermanError`** — Testmethode fehlt in `RegisterTests`.
- **E2E 3 `SaveProfile_ShowsGermanSuccessAndPersists`** — Datei `UserAccountBrowserTests` fehlt. (Ablauf manuell geprüft, siehe unten.)
- **E2E 4 `ChangePassword_ShowsGermanSuccess`** — Datei fehlt. (Ablauf manuell geprüft, Anmeldung mit neuem Passwort in neuem Kontext nicht geprüft.)
- **E2E 5 `ProfileForms_WithInvalidInput_ShowGermanValidation`** — Datei fehlt. (Profil- und Passwortvalidierung manuell geprüft.)
- **E2E 6 `AdminCreatesAndDeletesUser_WithoutEmail`** — Datei fehlt; nicht durchgeführt.
- **E2E 7 `AdminChangesUserRole_ShowsGermanSuccessAndPersists`** — Datei fehlt; nicht durchgeführt.
- **E2E 8 `RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes`** — `LegacyExportRestoreBrowserTests`, `BackupRestorePageObject`, `RestoreTestsAppFixture` fehlen; nicht durchgeführt.

## E2E-Abdeckung

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| E2E 1 Registrierung ohne E-Mail-Feld | `RegisterTests` (Browser) | Bestanden (automatisiert, Browser-Lauf 60/60); zusätzlich real geprüft |
| E2E 2 Abgelehnter Benutzername `admin` | `RegisterTests` | Fehlend |
| E2E 3 Profil speichern, „Profil gespeichert.“ | `UserAccountBrowserTests` | Fehlend (real bestanden, siehe unten) |
| E2E 4 Passwort ändern, „Passwort geändert.“ | `UserAccountBrowserTests` | Fehlend (real bestanden; Anmeldung mit neuem Passwort nicht nachgestellt) |
| E2E 5 Deutsche Validierung Profil/Passwort | `UserAccountBrowserTests` | Fehlend (real bestanden) |
| E2E 6 Admin anlegen/löschen ohne E-Mail | `UserAccountBrowserTests` | Fehlend, nicht ausgeführt |
| E2E 7 Admin-Rolle ändern | `UserAccountBrowserTests` | Fehlend, nicht ausgeführt |
| E2E 8 Alt-Export wiederherstellen | `LegacyExportRestoreBrowserTests` | Fehlend, nicht ausgeführt |

Hinweis zu E2E 1: `RegisterTests` existiert und ist grün. Ob es den Feld-Check („Feld nicht vorhanden“) enthält, wurde nicht nachgelesen; die reale Abnahme prüfte das Feld.

## Reale End-to-End-Abnahme

Die Abnahme berührt UI und Persistenz; sie war daher erforderlich.

**Snapshot S-E2E-1** (Nachweisumgebung): Arbeitskopie auf Basis Commit `06adf46` (ungestagt). Windows 11, .NET SDK 11.0.101. Publish-Build `Release` in ein Arbeitsverzeichnis außerhalb des Repos. Ausgeführt mit `ASPNETCORE_ENVIRONMENT=Production`, `ASPNETCORE_URLS=http://localhost:5230`, leere SQLite-Datei außerhalb des Repos (frisch erzeugt, Migrationen beim Start), Test-Signaturschlüssel (nicht der Produktivschlüssel). Keine Produktivdaten. Ziel nicht `localhost:82` (IIS-Site) und nicht der Produktivhost. Umgebungsbeschreibung: laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, Prüfdatum 2026-12-28 (Zugriff auf die Beschreibung geprüft). Rolle des Testkontos: erster Benutzer, damit Administrator. Abweichungen zur Zielumgebung: kein TLS, kein PathBase `/Rezepte`, kein Caddy, Kestrel direkt, leere Datenbank.

Durchführung: Headless-Chromium über Playwright 1.62.0 (Node, Arbeitsverzeichnis außerhalb des Repos). Skript `e2e.js` im Arbeitsverzeichnis des Laufs.

| Szenario | Durchgeführt über | Ergebnis |
|----------|-------------------|----------|
| Akzeptanzszenario 1 (Happy Path): Registrieren ohne E-Mail-Feld, Anmelden, Profil öffnen, Benutzername ändern, speichern | Headless-Browser gegen die gestartete Anwendung | Bestanden. Kein E-Mail-Feld im Formular oder Profil (count=0). Weiterleitung zu `/login`, Anmeldung erfolgreich, „Profil gespeichert.“ sichtbar, Name im Feld nach Speichern `e2e-user2`. |
| Akzeptanzszenario 2 (Passwort): leere Felder, dann gültig | Headless-Browser | Bestanden. Deutsche Validierung („Bitte das aktuelle Passwort eingeben.“ u. a.), danach „Passwort geändert.“ sichtbar. Anmeldung mit dem neuen Passwort in neuem Kontext nicht nachgestellt. |
| Akzeptanzszenario 3 (Benutzer verwalten, Admin-Verwaltung) | – | Nicht durchgeführt (Gründe: siehe unbewiesen). |
| Akzeptanzszenario 5 (Update einer Bestandsinstallation) | – | Nicht durchgeführt: keine Datenbank des Stands `9cc7651`. |
| Akzeptanzszenario 6 (Alt-Export-Wiederherstellung) | – | Nicht durchgeführt. |
| Hook-Szenario 7 (`git commit`) | `--all`-Läufe der Hook-Skripte (kein Commit) | Teilweise: siehe Hook-Ergebnisse unten. Kein realer Commit. |

Automatisch geprüfte Gegenproben im Lauf: Die Seite `/register` enthält kein Element `#register-email` oder `input[type=email]`; das Profil enthält kein `input[type=email]`, `#email` oder `input[name=Email]`; der Body-Text des Profils enthält keinen Treffer für „E-Mail“ bzw. „Email“.

Hinweis zu einem Fehlstart: Ein erster Lauf gegen die Anwendung aus dem Build-Verzeichnis (ohne `wwwroot`) zeigte unstylisierte Seiten und einen Blazor-Fehlerbanner, weil keine statischen Assets geladen waren. Die Ergebnisse dieses ersten Laufs sind verworfen; der zweite Lauf erfolgte gegen den Publish-Stand.

## Sichtprüfung der Abnahme-Screenshots

**Status:** Alle geprüft, keine Defekte

Screenshots liegen im Arbeitsverzeichnis außerhalb des Repos (`shots/`). Jedes Bild wurde einzeln geöffnet.

| Screenshot | Szenario | Ergebnis |
|------------|----------|----------|
| `01-register.png` | Registrierung, kein E-Mail-Feld | Unauffällig: Formular vollständig sichtbar, Felder und Schaltfläche nicht abgeschnitten. |
| `02-profile.png` | Profilseite | Unauffällig: Navigation links, Profil und Passwortblock nebeneinander, keine Überläufe. |
| `03-profile-saved.png` | „Profil gespeichert.“ | Unauffällig: Erfolgsmeldung im Kopfbereich, neuer Name im Feld. „Nutzungsstatistiken“ und „Öffentliche Links“ umbrechen im Seitenmenü, bleibt aber lesbar. |
| `04-password-validation.png` | Deutsche Validierung | Unauffällig: Fehlerliste und Einzelmeldungen rot, keine Überlagerung. Die Erfolgsmeldung „Profil gespeichert.“ ist aus dem vorherigen Schritt noch sichtbar; das ist ein Zustand der Seite, kein Layoutfehler. |
| `05-password-changed.png` | „Passwort geändert.“ | Unauffällig: Erfolgsmeldung sichtbar, Felder leer. |

Kein Screenshot des Admin-Bereichs (nicht durchgeführt). Der Breitenverhalten-Test (schmales Fenster) wurde nicht gemacht.

## Hook-Läufe (`--all`)

| Skript | Befehl | Exit | Ergebnis |
|---|---|---|---|
| `razor-l10n-check.py` | `python .githooks/razor-l10n-check.py --all` | 0 | Bericht mit Altbestand, 25 Dateien. Bearbeitete Dateien: nur `MainLayout.razor` (erwarteter Rest). Keine Treffer in `UserProfile.razor`, `UserAdmin.razor`, `Register.razor`, `Error.razor`, `UserProfileViewModel.cs`, `UserAdminViewModel.cs`. |
| `translation-check.py` | `python .githooks/translation-check.py --all` | 0 | „OK: 384 all localization key(s) found, 1 .resx package(s) are consistent and all resx headers are valid.“ |

## Ausführungsnachweise

| Behauptung / Nachweis | Selbst ausgeführter Befehl oder geprüftes Artefakt | Ergebnis / Beleg |
|------------------------|----------------------------------------------------|------------------|
| Solution baut (Debug) | `dotnet build Rezepte.sln` | Exit 0, 0 Warnungen, 0 Fehler |
| Solution baut (Release) | `dotnet build Rezepte.sln -c Release` | Exit 0, 0 Warnungen, 0 Fehler |
| Unit-Suite | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --no-build --logger "console;verbosity=normal" --collect:"XPlat Code Coverage"` (Ausgabe `scratchpad/unit.log`, TRX `scratchpad/unit/unit.trx`) | 1246 gesamt, 1244 bestanden, 0 fehlgeschlagen, 2 übersprungen, Exit 0 |
| Browser-Suite | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release --no-build` (Ausgabe `scratchpad/browser.log`, TRX `scratchpad/browser/browser.trx`) | 60 gesamt, 60 bestanden, 0 fehlgeschlagen, 0 übersprungen, Exit 0 |
| Abdeckung | Auswertung von `scratchpad/unit/*/coverage.cobertura.xml` (Python, Zeilen je Datei aggregiert) | Zeilenabdeckung gesamt 77,25 % (26 062 von 33 736 Zeilen), nur `Rezepte.Tests` gemessen (Browser-Suite ohne Coverage) |
| Reale Abnahme | Publish `Release` → Start mit `ASPNETCORE_URLS=http://localhost:5230` auf leerer Datenbank → Playwright `e2e.js` | 8 von 8 Prüfungen bestanden (Liste siehe oben), Log `scratchpad/e2e/app2.log` |
| Hook-Läufe | `python .githooks/razor-l10n-check.py --all`, `python .githooks/translation-check.py --all` | jeweils Exit 0 (Logs `scratchpad/hook-razor.log`, `scratchpad/hook-trans.log`) |
| Laufende Anwendung beendet | Stop nur des eigenen Prozesses (PID nach Kommandozeile identifiziert) | Beendet |

## Zusammenfassung

- Gesamt: 1306 (Unit 1246 + Browser 60)
- Bestanden: 1304
- Fehlgeschlagen: 0 automatisiert; 7 geplante E2E-Szenarien (E2E 2–8) fehlen
- Übersprungen: 2 (beide in `Rezepte.Tests`, unverändert zum Ausgangslauf)

## Testabdeckung

**Abdeckung:** 77,25 % Zeilenabdeckung (nur `Rezepte.Tests`, Cobertura) | Browser-Suite nicht gemessen

Dateien unter 80 % (Auswahl der niedrigsten Werte; 103 Dateien insgesamt unter 80 %):

| Datei | Abdeckung |
|-------|-----------|
| `Rezepte.Web/Components/Pages/RecipeEdit.razor` | 0,3 % |
| `Rezepte.Web/Components/Pages/RecipePage.razor` | 0,4 % |
| `Rezepte.Web/Components/Pages/Cookbooks.razor` | 0,5 % |
| `Rezepte.Web/Components/Pages/CookbookPage.razor` | 0,5 % |
| `Rezepte.Web/Components/Pages/ShoppingList.razor` | 0,5 % |
| `Rezepte.Web/Components/Pages/Settings.razor` | 2,9 % |
| `Rezepte.Web/Controllers/UserExportFilesController.cs` | 18,3 % |
| `Rezepte.Web/Controllers/CookbooksController.cs` | 23,3 % |
| `Rezepte.Web/Controllers/RecipesController.cs` | 29,7 % |
| `Rezepte.Web/Controllers/UsersController.cs` | 30,3 % |
| `Rezepte.Web/Controllers/AdminUsersController.cs` | 65,6 % |
| `Rezepte.Web/ViewModels/SettingsViewModel.cs` | 0 % |

Die Abdeckung der Dateien des Benutzerkontos (`UserService`, `UserProfileViewModel`, `UserAdminViewModel`, `AuthController`) wurde nicht einzeln nachgelesen; die Liste oben ist eine Auswahl aus der Coverage-Auswertung, nicht vollständig.

## Fehlende Tests

Quelle: Coverage-Daten (0 % Zeilenabdeckung, `Rezepte.Tests`)

- `Rezepte.Web/Components/RedirectToLogin.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Settings/AiSettings.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Settings/ApplicationUpdates.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Settings/BackupRestore.razor` — „0 % Abdeckung“ (betroffen von Akzeptanzszenario 6)
- `Rezepte.Web/Components/Settings/ExportData.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Settings/ExportFilesList.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Settings/UsageStats.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Shared/AddRecipeToShoppingListDialog.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Shared/AssignToCookbooksOverlay.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Shared/ImageCropperUploadResult.cs` — „0 % Abdeckung“
- `Rezepte.Web/Components/Shared/MultiAssignToCookbooksOverlay.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Shared/PhotoOverlay.razor` — „0 % Abdeckung“
- `Rezepte.Web/Components/Shared/RecipeSelectDialog.razor` — „0 % Abdeckung“
- `Rezepte.Web/Controllers/ExportsController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Controllers/ImportTestController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Controllers/JobsController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Controllers/UpdatesController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Controllers/UserStatsController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Dtos/UserStatsDto.cs` — „0 % Abdeckung“
- `Rezepte.Web/Services/ApiAuthHandler.cs` — „0 % Abdeckung“
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportAllJobHandler.cs` — „0 % Abdeckung“
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportUserJobHandler.cs` — „0 % Abdeckung“
- `Rezepte.Web/Services/Import/GoogleQuotaClient.cs` — „0 % Abdeckung“
- `Rezepte.Web/Services/Import/ImportedRecipePersister.cs` — „0 % Abdeckung“
- `Rezepte.Web/Services/Import/TestRecipeImportService.cs` — „0 % Abdeckung“
- `Rezepte.Web/ViewModels/SettingsViewModel.cs` — „0 % Abdeckung“

Keine Dateien ohne Testdatei per Namenskonvention geprüft (Coverage-Quelle genutzt).
