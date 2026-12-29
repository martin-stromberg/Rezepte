# Umsetzungsplan: E-Mail-Adresse vollständig entfernen, fehlende Übersetzungen beheben und per Git-Hook absichern (Issue #295)

## unbewiesen

- **Migration auf Bestandsdaten:** Laut Kenntnis des SQLite-Providers baut EF Core die Tabelle `Users` beim Entfernen einer Spalte neu auf. Das ist hier nicht ausgeführt worden. Den Beleg liefern die Sichtung des erzeugten SQL (Schritt 3), die Migrationstests und Akzeptanzszenario 5.
- **Alte Exportdateien:** `ExportService` setzt keine Option gegen unbekannte JSON-Felder; ein altes Feld `email` sollte daher ignoriert werden. Ein Test mit echtem Alt-JSON existiert noch nicht.
- **Leeres E-Mail-Feld blockiert das Speichern:** beobachtet und aus dem Code hergeleitet. Der erste, zunächst fehlschlagende Test belegt es.
- **Trefferquote des erweiterten Git-Hooks:** Die Heuristik ist entworfen, aber nicht umgesetzt. Ihre Grenzen stehen unter „Git-Hook“.

## kaputt

- Das Profil lässt sich ohne E-Mail nicht speichern (`[EmailAddress]` lehnt `""` ab).
- In der deutschen Oberfläche erscheinen englische Texte: alle Meldungen von `UserProfileViewModel` und `UserAdminViewModel`, die Standardmeldungen der Validierungsattribute, Registrierungsfehler, die Fehlerleiste in `MainLayout.razor` und Teile von `Error.razor`.
- `Docs/help/user-accounts.md` verspricht bei abgelehnten Benutzernamen eine deutsche Meldung. Tatsächlich ist sie englisch.
- `razor-l10n-check.py --all` meldet „OK“, obwohl feste Texte vorhanden sind. Es erkennt nur mehrwortige Texte, die mit ihrem schließenden Tag in einer Zeile stehen, und überspringt `@code` und ViewModels.

## unbekannt

- Ob außerhalb des Repositorys API-Aufrufer das Feld `email` auswerten.

## Übersicht

Die E-Mail-Adresse wird aus Oberfläche, API, Services, Export und Datenbank entfernt. Alle Dateien, die dadurch in der Oberfläche berührt werden, und alle gefundenen fest eingetragenen englischen Oberflächentexte werden lokalisiert. Der vorhandene Pre-Commit-Hook wird so erweitert, dass er neue feste Texte blockiert, Altbestand aber nicht meldet.

## Systemform und Pflichtstufe

Umgebungsreferenz: laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, Prüfdatum 2026-12-28.

Systemform: **Oberfläche** (mit einmaliger Datenbankmigration und Entwicklungswerkzeug).

| # | Kriterium | Erfüllt | Begründung |
|---|-----------|---------|------------|
| 1 | Unbeaufsichtigter Dauerbetrieb oder eigenständige Ereignisreaktion | Nein | Abläufe beginnen mit einem Klick, einem Anwendungsstart (Migration, einmalig) oder `git commit` (Hook). |
| 2 | Zeitliche oder umgebungsbedingte Korrektheit | Nein | Kein Ergebnis hängt von Zeit, Token-Ablauf oder Last ab. |
| 3 | Wiederanlauf mit belegbarem Wiederaufsetzen | Nein | Kein lang laufender Zustand. Eine Migration gilt erst nach Eintrag in `__EFMigrationsHistory` als angewendet. |
| 4 | Wirkung erst durch eine mehrgliedrige Kette über System- oder Verantwortungsgrenzen | Nein | Browser, Anwendung und SQLite-Datei gehören zu einer Anwendung mit einem Betreiber. |

Ergebnis: 0 von 4, **nicht dienstförmig, Stufe 3**. Kettenmatrix, Fehler-Injektionen, Kalenderzeit-Gatter und Sonde sind nicht anwendbar.

**Git-Hook gesondert geprüft:** keine andere Einstufung. Er läuft synchron und kurz auf der Entwicklungsmaschine, ist kein Teil der ausgelieferten Anwendung, und sein Ergebnis steht direkt im Terminal. Der Betriebsvertrag nennt Build- und Testwerkzeuge sowie einmalige Migrationen ausdrücklich als nicht dienstförmig. Die Stufe wird in der Abnahme erneut geprüft.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Benutzerkonto (Registrierung, Profil, Admin-Verwaltung, Export/Wiederherstellung); Oberflächentexte in `Rezepte.Web`; Pre-Commit-Prüfung |
| Auslösende Ereignisse | Registrieren, Profil speichern, Passwort ändern, Benutzer anlegen/ändern/löschen, Anwendungsstart nach Update, Wiederherstellung, `git commit` |
| Erwartete Wirkung | Kein E-Mail-Feld mehr und keine gespeicherte E-Mail; Speichern gelingt; Meldungen deutsch; Alt-Datenbanken und Alt-Exporte funktionieren; neue feste Texte blockieren den Commit |
| Umgang mit fehlenden Objekten | Vorhandene E-Mail-Adressen: verwerfen. Benutzer ohne E-Mail: unverändert weiterverwenden. Feld `email` in Alt-Exporten oder Alt-Anfragen: ignorieren. Fehlende Datenbank: durch Migrationen erzeugen (wie bisher). |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Übrige Alt-Texte aus Ausnahme A17 bleiben fest eingetragen: deutsche Texte in rund 30 weiteren Razor-Dateien sowie in Controllern und Services. Folge-Issue empfohlen. | Sie erscheinen bereits auf Deutsch; es fehlt nur die Auslagerung in die Ressourcendatei. Der Audit ergab rund 570 Kandidaten in 55 Dateien; das würde den PR unprüfbar machen. | bestätigt (2026-12-28) |
| 2 | Technische Details, die Komponenten an deutsche Meldungen anhängen (HTTP-Status, Antworttext der API, `ex.Message`), bleiben englisch. | API- und Exception-Texte müssen laut `CLAUDE.md` englisch bleiben. Eine andere Anzeige wäre eine eigene Designentscheidung. Teil des Folge-Issues. | bestätigt (2026-12-28) |
| 3 | Registrierungs-Zugangsregeln, Benutzernamen-Regeln, Passwortlogik und Session-Invalidierung bleiben unverändert. | Vorgabe der Anforderung; geändert wird nur der angezeigte Text. | bestätigt (2026-12-28) |
| 4 | Vorhandene Backups und Exportdateien werden nicht bereinigt, und die Datenbankdatei wird nicht per `VACUUM` komprimiert. Alte Adressen können dort noch enthalten sein. | Sicherungen des Betreibers darf ein Update nicht verändern. `VACUUM` benötigt zusätzlichen Plattenplatz beim Start. Hinweis in den Release Notes. | bestätigt (2026-12-28) |
| 5 | Der Hook prüft nur `.razor` und `ViewModels/`, nicht Controller und Services. Er läuft nicht in der CI. | In Controllern und Services sind englische Texte Pflicht und nicht sicher von Oberflächentexten unterscheidbar. Beauftragt ist ein Git-Hook. | bestätigt (2026-12-28) |

## Lokalisierungs-Audit

Basis: Vergleich `890af6b..HEAD`, `git log -S` und eine Suchheuristik über `Rezepte.Web` am 2026-12-28. Die Zahlen sind Rohtreffer einschließlich Fehltreffern.

**Texte nach `890af6b`:** keine. Der Vergleich enthält nur Verschiebungen, `using`-Zeilen und Namespaces; `UiStrings.resx` ist unverändert. Auch „Profile saved.“ und „Password changed.“ sind älter (Commit `c263f20` vom 2026-07-07) und fallen damit formal unter A17. Sie werden dennoch behoben, weil das Issue sie nennt.

**Ressourcendatei:** alle 354 Schlüssel werden verwendet, kein verwendeter Schlüssel fehlt.

**Abgrenzung:** Lokalisiert wird, was mindestens eines der Kriterien erfüllt:

- **K1:** Die Datei zeigt heute die E-Mail an oder verarbeitet sie für die Oberfläche. Sie wird vollständig lokalisiert.
- **K2:** Der Text ist ein fest eingetragener englischer Oberflächentext und erscheint damit in der deutschen Oberfläche unübersetzt.

| Fundort | Kriterium | Entscheidung |
|---------|-----------|--------------|
| `UserProfileViewModel`, `UserProfile.razor` | K1, K2 | Vollständig, einschließlich Validierungsmeldungen |
| `UserAdminViewModel`, `UserAdmin.razor` | K1, K2 | Vollständig |
| `Register.razor`, Formularpfad von `AuthController.Register` | K1, K2 | Vollständig; JSON-Antworten bleiben englisch |
| `MainLayout.razor`, Fehlerleiste (`An unhandled error has occurred.`, `Reload`) | K2 | Nur diese zwei Texte; der Rest der Datei ist deutsch |
| `Error.razor` | K2 | Vollständig |
| Übrige Razor-Dateien, z. B. `ApplicationUpdates.razor`, `CalendarEventDialog.razor`, `AiSettings.razor`, `BackupRestore.razor` | keines | Ausschluss 1 |
| Controller, Services, `RemoteUrlGuard` | keines | Ausschlüsse 1 und 2 |
| `Encryption`, `Policy`, `Hiring` u. a. in `SecurityTxtSettings.razor` | keines | Kein Übersetzungsbedarf: Feldnamen aus RFC 9116 |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Entfernen der Spalte | Eine EF-Migration `RemoveUserEmail`, die Index und Spalte entfernt. Kein Zwischenschritt mit leerer Spalte. | Die Anwendung läuft mit einer eigenen SQLite-Datei in einer Instanz; es gibt keinen Parallelbetrieb alter und neuer Versionen, der zwei Stufen erfordern würde. |
| Rückweg | `Down` legt Spalte (nicht null, Standard `""`) und Index wieder an. Alte Adressen sind nur über eine vorherige Sicherung wiederherstellbar. | Datenverlust ist beauftragt. Eine ältere Programmversion läuft auf der migrierten Datenbank nicht; das gehört in die Release Notes. |
| Exportformat | Feld aus `ExportUserDto` entfernen, `FormatVersion` bleibt `1.0`. | Das Feld war optional. Neue Versionen ignorieren es, alte lesen es als `null`. NFR-013 verlangt, unbekannte Felder zu ignorieren. |
| Meldungen der ViewModels | `IStringLocalizer<UiStrings>` per Konstruktor | Die ViewModels erzeugen die Meldungen bereits; der Mechanismus ist etabliert. |
| Validierungsmeldungen | `ErrorMessageResourceType`/`ErrorMessageResourceName` mit statischen Eigenschaften in `UiStrings`, die über einen `ResourceManager` aus `UiStrings.resx` lesen | Standardmechanismus von DataAnnotations. Attribute können keinen Localizer injizieren. |
| Registrierungsfehler | `AuthController` übersetzt nur im Formularpfad: bekannte englische Servicemeldung → Ressourcenschlüssel, unbekannte → `RegistrationFailed`. | Services und JSON-API bleiben englisch, der Anwender sieht Deutsch. |
| Git-Hook | `razor-l10n-check.py` und `translation-check.py` erweitern, kein neues Skript | Beide laufen bereits blockierend im `pre-commit`. |
| Umbenannte Dateien im Hook | Beide Skripte nehmen `R` in den Filter auf (`ACMR`) und behandeln umbenannte Dateien wie geänderte. Vergleichsbasis ist die `HEAD`-Fassung unter dem alten Pfad. | Bisher fehlen umbenannte Dateien in der Prüfung ganz. Ohne den alten Pfad würde nach einer Umbenennung der gesamte Altbestand gemeldet. |
| Prüfbereich von `translation-check.py` | Die Suche nach verwendeten Schlüsseln beschränkt sich in allen Modi auf `Rezepte.Web/`. | Dort liegen die einzige `.resx` und heute alle Verwendungen (354 Schlüssel). Testprojekte dürfen absichtlich ungültige Schlüssel enthalten, ohne den Commit zu blockieren. Eine Ausnahmeliste je Testdatei müsste gepflegt werden. |
| Exportdatei für die Wiederherstellungstests | `LegacyExportArchive` erzeugt das ZIP zur Laufzeit aus festem JSON-Rohtext mit `email`; keine Binärdatei im Repository | Der Inhalt bleibt im Review lesbar und hängt nicht von `ExportUserDto` ab, das `email` nicht mehr kennt. Service- und E2E-Test nutzen dieselben Daten. |
| Validierungsattribute in `UserAdminViewModel` | `[Required]` an `UserRow.Username` und `NewUserModel.Username` sowie `[Required, MinLength(6)]` an `NewUserModel.Password` bleiben ohne Ressourcenverweis und erhalten in derselben Zeile den Kommentar `// l10n-ignore: never displayed, UserAdmin.razor has no EditForm`. | Die Attribute werden nirgends ausgewertet; die sichtbaren Meldungen erzeugt `CreateAsync` über den Localizer. Ein Ressourcenverweis würde eine Anzeige vortäuschen, die es nicht gibt. Ohne Kennzeichnung stünden sie dauerhaft als Scheinbefund im Bericht für das Folge-Issue. |
| Altbestand im Hook | Vergleich der gestagten Fassung mit der `HEAD`-Fassung derselben Datei statt Ausnahmeliste | Kein Pflegeaufwand, keine Meldung für A17-Texte, auch nicht beim Bearbeiten einer Altdatei. |

## Git-Hook

**`razor-l10n-check.py`** behält die bisherigen Regeln für ganze Dateien (heute 0 Treffer in 44 Dateien). Hinzu kommen Regeln, die nur bei **neuen** Texten greifen:

1. **Text in Markup:** auch Einzelwörter und Texte über mehrere Zeilen; Kommentare, `<code>`, Razor-Ausdrücke, Symbole und URLs sind ausgenommen. Steht fester Text neben einem Razor-Ausdruck, wird nur der Ausdruck ausgenommen und der übrige Text geprüft.
2. **Zeichenketten in `@code` und `Rezepte.Web/ViewModels/*.cs`:** nur, wenn sie an eine Anzeige gehen, also Argument von `Ok`, `Fail` oder `confirm` sind oder einer Variablen zugewiesen werden, deren Name auf `message`, `error`, `status`, `title`, `label`, `text` oder `hint` endet. Fallbacks nach `??` zählen mit.
3. **Validierungsattribute ohne Ressourcenverweis** (`Required`, `MinLength`, `EmailAddress` usw.) in Formularmodellen.

Nie gemeldet werden Zeilen mit `Log…(`, `throw`, `…Exception(` oder `nameof`, Kommentare, CSS-Klassen, Pfade und URLs. So bleiben die nach `CLAUDE.md` englischen Texte unberührt.

- **Dateiauswahl:** `staged_files()` verwendet `--diff-filter=ACMR` und erzwingt mit `-M` die Umbenennungserkennung unabhängig von der Git-Konfiguration. Ausgelesen werden Status, alter und neuer Pfad, nullterminiert (`-z`), damit auch Pfade mit Umlauten stimmen.
- **Vergleich:** Gelesen wird der gestagte Inhalt, nicht die Arbeitskopie. Ein Treffer der neuen Regeln zählt nur, wenn derselbe Text in der `HEAD`-Fassung seltener vorkommt. Bei umbenannten Dateien (`R`) ist das die Fassung unter dem alten Pfad, bei neuen Dateien (`A`) gibt es keine. Verschieben innerhalb der Datei und Einrücken lösen nichts aus.
- **Reaktion:** neue Treffer blockieren den Commit (Exit 1) mit Datei, Zeile, Text und Lösungshinweis.
- **Ausweg:** Kommentar `l10n-ignore: <Grund>` in derselben Zeile, für bisherige und neue Regeln. Ohne Grund wirkt er nicht, der Commit bleibt blockiert. Begründet gekennzeichnete Zeilen erscheinen auch im Bericht von `--all` nicht.
- **`--all`:** listet den Altbestand der neuen Regeln als Bericht, ohne deswegen fehlzuschlagen (Exit 0). Treffer der bisherigen Regeln führen wie heute zu Exit 1. Der Bericht ist die Grundlage für das Folge-Issue.

**Erwartetes `--all`-Ergebnis für die nach Audit bearbeiteten Dateien** (Prüfkriterium von Schritt 6):

| Datei | Erwartete Treffer | Begründung |
|-------|-------------------|------------|
| `UserProfileViewModel.cs`, `UserProfile.razor`, `UserAdmin.razor`, `Register.razor` | Keine | Vollständig lokalisiert; Attribute in `ProfileModel` und `PasswordModel` haben einen Ressourcenverweis |
| `Error.razor` | Keine | Beide Absätze werden als je ein ganzer Ressourcentext ohne innere `<strong>`-Elemente ausgegeben. Sonst blieben `Development` und `ASPNETCORE_ENVIRONMENT` als Text im Markup stehen. |
| `UserAdminViewModel.cs` | Keine | Meldungen lokalisiert; die drei verbleibenden Attributzeilen tragen ein begründetes `l10n-ignore` (siehe Designentscheidungen) |
| `MainLayout.razor` | **Bekannter Rest**, nur Regel 1: „Rezepte“, „Kochbücher“, „Kalender“, „Einkaufsliste“, „Einrichtung“, „Benutzermenü“, „ID:“, „Abmelden“, „Anmelden“ und die Fußzeile („Rezepte · Mit Liebe gekocht · Version“) | Deutscher Altbestand nach A17, Ausschluss 1. Die Fehlerleiste („An unhandled error has occurred.“, „Reload“) darf nicht mehr erscheinen. |

`AuthController` liegt außerhalb des Prüfbereichs (Ausschluss 5).

**`translation-check.py`** liest Quelldateien und `.resx` weiterhin aus der Arbeitskopie, nicht aus dem gestagten Stand. Es wird so geändert:

- Es erkennt zusätzlich Schlüssel in der Form `nameof(UiStrings.<Schlüssel>)`.
- `staged_files()` erhält dieselbe Erweiterung um `R`.
- Ist eine `.resx` gestagt, prüft es alle Quelldateien unter `Rezepte.Web/` statt nur der gestagten; bisher blieb ein gelöschter, noch verwendeter Schlüssel unbemerkt. Das gilt auch, wenn die `.resx` gelöscht oder umbenannt wird. Der vorzeitige Abbruch „No .resx files found“ entfällt in diesem Fall.
- **Prüfbereich:** Quelldateien außerhalb von `Rezepte.Web/` werden nicht mehr auf fehlende Schlüssel geprüft, weder gestagt noch in der Vollprüfung noch mit `--all`. Damit blockiert der Hook weder `LocalizationHookScriptTests` noch spätere Commits mit geänderter `.resx`. Die Prüfungen der `.resx`-Dateien selbst (Sprachvarianten, Header) bleiben unverändert.

**Testdaten der Hook-Tests:** Alle Fixtures (`.razor`, `.cs`, `.resx`) stehen als Zeichenketten in der Testklasse und werden erst zur Laufzeit in das temporäre Repository geschrieben, dort unter `Rezepte.Web/`. Im Projekt-Repository liegen keine ungültigen `.razor`- oder `.resx`-Dateien, denn diese würden weiterhin geprüft. `razor-l10n-check.py` ist nicht betroffen: Es prüft `.razor`-Dateien und `Rezepte.Web/ViewModels/*.cs`, keine Testklassen.

**Bekannte Grenzen:** Wird eine Datei beim Umbenennen so stark geändert, dass Git sie als gelöscht und neu wertet, gilt ihr gesamter Inhalt als neu. Verglichen wird je Datei: Wird ein Alt-Text in eine andere Datei verschoben, etwa beim Herauslösen einer Komponente, gilt er dort als neu und ist zu lokalisieren. Weil `translation-check.py` die Arbeitskopie liest, bemerkt es nicht, wenn ein neuer Schlüssel in der `.resx` vorhanden, aber nicht gestagt ist. Texte, die über Hilfsmethoden, zusammengesetzte Zeichenketten oder andere Variablennamen laufen, werden nicht erkannt. Der Hook lässt im Zweifel durch, statt fälschlich zu blockieren.

## Programmabläufe

### Registrieren

1. `Register.razor` zeigt Benutzername, Passwort und die Demo-Daten-Option.
2. Das Formular wird an `AuthController.Register` gesendet; ein zusätzliches Feld `Email` wird ignoriert.
3. Bei Erfolg folgt die Weiterleitung zur Anmeldung. Bei einem Fehler folgt die Weiterleitung zu `/register?error=…` mit deutschem Text.

Beteiligte Klassen/Komponenten: `Register.razor`, `AuthController`, `UserService`, `UsernameValidator`

### Profil speichern und Passwort ändern

1. `UserProfile.razor` lädt das Profil und zeigt den Benutzernamen.
2. Ungültige Eingaben meldet `DataAnnotationsValidator` auf Deutsch, ohne Anfrage.
3. `SaveProfileAsync` sendet nur den Benutzernamen; `UserService.UpdateProfileAsync` prüft und speichert ihn. Anzeige: `ProfileSaved`.
4. `ChangePasswordAsync` arbeitet wie bisher. Anzeige: `PasswordChanged`.

Beteiligte Klassen/Komponenten: `UserProfile.razor`, `UserProfileViewModel`, `UsersController`, `UserService`

### Benutzer verwalten

1. `UserAdmin.razor` zeigt Benutzername, Admin-Kennzeichen und Aktionen. Die Suche filtert nur nach Benutzername.
2. Anlegen, Speichern und Löschen laufen wie bisher ohne E-Mail; die Meldungen sind lokalisiert.

Beteiligte Klassen/Komponenten: `UserAdmin.razor`, `UserAdminViewModel`, `AdminUsersController`, `UserService`

### Update einer Bestandsinstallation

1. Die neue Version startet; `ApplyDatabaseMigrationsAsync` ruft `MigrateAsync` auf.
2. `RemoveUserEmail` entfernt `IX_Users_Email` und `Users.Email`. Alle anderen Benutzerdaten bleiben erhalten.
3. Schlägt die Migration fehl, startet die Anwendung nicht (bestehendes Verhalten). Der Betreiber spielt die Datenbanksicherung zurück.

Beteiligte Klassen/Komponenten: `WebApplicationExtensions`, `RezepteDbContext`, `RemoveUserEmail`

### Alten Export wiederherstellen

1. `ExportService.RestoreFromZipAsync` liest `recipes.json`; das Feld `email` wird ignoriert.
2. Benutzer werden mit Id, Benutzername und Admin-Kennzeichen angelegt.

Beteiligte Klassen/Komponenten: `ExportService`, `ExportUserDto`

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `RemoveUserEmail` | EF-Migration in `Rezepte.Web/Migrations/` (R7), per `dotnet ef` erzeugt | Entfernt Index und Spalte |
| `UserProfileTests`, `UserAdminTests` | bUnit-Testklassen in `Rezepte.Tests/Components/Settings/` (R18) | Formularverhalten und Texte |
| `RemoveUserEmailMigrationTests` | Testklasse in `Rezepte.Tests/Migrations/` (R18) | Upgrade mit Bestandsdaten |
| `UiStringsTests` | Testklasse in `Rezepte.Tests/Resources/` (R18) | Statische Eigenschaften liefern Texte aus der Ressource |
| `LocalizationHookScriptTests` | Testklasse in `Rezepte.Tests/Scripts/` (R19) | Verhalten beider Hook-Skripte |
| `ErrorPageTests` | Testklasse in `Rezepte.Tests/Components/Pages/` (R18) | Deutsche Texte in `Error.razor` |
| `MainLayoutErrorBarTests` | Testklasse in `Rezepte.Tests/Components/Layout/` (R18) | Deutsche Fehlerleiste in `MainLayout.razor` |
| `LegacyEmailFieldApiTests` | Testklasse in `Rezepte.Tests/Controllers/` (R18) | Profil- und Admin-API ignorieren `email` in Alt-Anfragen |
| `LegacyExportArchive` | Test-Hilfsklasse in `Rezepte.Tests/TestHelpers/` (R20), in `Rezepte.Tests.Browser` per `Compile Include` eingebunden | Exportdatei der Vorversion mit `email`-Feld |
| `UserAccountBrowserTests` | Browser-Testklasse in `Rezepte.Tests.Browser/` (R21) | E2E-Nachweis |
| `UserAccountPageObject` | Page-Object in `Rezepte.Tests.Browser/Infrastructure/` (R21), abgeleitet von `BrowserPageObjectBase` | Bedienung von Profil und Benutzerverwaltung |
| `LegacyExportRestoreBrowserTests` | Browser-Testklasse in `Rezepte.Tests.Browser/` (R21) | E2E-Nachweis der Wiederherstellung |
| `BackupRestorePageObject` | Page-Object in `Rezepte.Tests.Browser/Infrastructure/` (R21), abgeleitet von `BrowserPageObjectBase` | Datei wählen, Rückfrage bestätigen, Meldung lesen |
| `RestoreTestsAppFixture`, `RestoreTestCollection` | Fixture und Collection in `Rezepte.Tests.Browser/Infrastructure/` (R21), nach dem Muster von `RegisterTestsAppFixture` und `RegisterTestCollection` | Eigener Anwendungsprozess mit eigener Datenbank, weil die Wiederherstellung Bestandsdaten löscht |

## Änderungen an bestehenden Klassen

### Datenmodell, DTOs und Datenzugriff

- **`User` (Entity)**, **`User` (Record in `UserService.cs`)**, **`ExportUserDto`** (bleibt nach A2 am Ort): `Email` entfernen.
- **`RezepteDbContext`:** Längenbegrenzung und Index für `Email` entfernen.
- **`RegisterRequest`, `AuthResponse`, `UserProfileDto`, `UpdateProfileRequest`:** `Email` entfernen.
- **`RegisterRequestForm`, `CreateUserRequest`, `UpdateUserRequest`** (verschachtelt, A1): `Email` entfernen.

### Services und Controller

- **`IUserService`/`UserService`:** Parameter `email` aus `UpdateProfileAsync` und `UpdateUserAsync` entfernen, ebenso die Prüfungen. Die Meldung zum vergebenen Benutzernamen wird eine öffentliche Konstante.
- **`BaseService.MatchUser`**, **`ExportService`** (Export und Wiederherstellung), **`UsersController`**, **`AdminUsersController`:** E-Mail-Zuweisungen und -Prüfungen entfernen.
- **`AuthController`:** E-Mail nicht mehr lesen; Konstruktor um `IStringLocalizer<UiStrings>` erweitern; Fehler im Formularpfad übersetzen.

### ViewModels und Komponenten

- **`UserProfileViewModel`, `UserAdminViewModel`:** `Email` aus allen Modellen, Nutzdaten und der Suche entfernen; Localizer injizieren; alle Meldungen umstellen.
- **`PasswordModel`, `ProfileModel`:** Attribute mit Ressourcenverweis. Die Attribute in `NewUserModel` und `UserRow` erzeugen keine Anzeige, weil `UserAdmin.razor` kein `EditForm` nutzt. Bis auf das entfallende `[EmailAddress]` bleiben sie bestehen und werden mit `l10n-ignore` gekennzeichnet (siehe Designentscheidungen).
- **`UserProfile.razor`, `UserAdmin.razor`, `Register.razor`:** E-Mail-Feld bzw. -Spalte entfernen, übrige feste Texte ersetzen. Aufbau und Muster bleiben.
- **`MainLayout.razor`, `Error.razor`:** Texte gemäß Audit ersetzen. In `Error.razor` entfallen die `<strong>`-Hervorhebungen innerhalb der beiden Absätze.

### `UiStrings` und `UiStrings.resx`

`EmailOptional` entfällt. Vorhandene Schlüssel wie `Username`, `Password`, `Save`, `Delete`, `Actions` und `Profile` werden wiederverwendet. Neu (keine Namenskollision, geprüft):

| Bereich | Schlüssel und deutscher Wert |
|---------|------------------------------|
| Profil | `ProfileSaved` „Profil gespeichert.“, `PasswordChanged` „Passwort geändert.“, `NotSignedIn` „Nicht angemeldet.“, `UserNotFound` „Benutzer nicht gefunden.“, `ProfileLoadFailed` „Das Profil konnte nicht geladen werden.“, `ProfileSaveFailed` „Das Profil konnte nicht gespeichert werden.“, `PasswordsDoNotMatch` „Die neuen Passwörter stimmen nicht überein.“, `PasswordChangeFailed` „Das Passwort konnte nicht geändert werden.“, `UsernameChangeHint` (bisheriger Hinweistext) |
| Validierung | `UsernameRequired` „Bitte einen Benutzernamen eingeben.“, `CurrentPasswordRequired` „Bitte das aktuelle Passwort eingeben.“, `NewPasswordRequired` „Bitte ein neues Passwort eingeben.“, `NewPasswordTooShort` „Das neue Passwort muss mindestens {1} Zeichen lang sein.“, `ConfirmPasswordRequired` „Bitte das neue Passwort bestätigen.“ |
| Admin | `UserManagement` „Benutzerverwaltung“, `AdminLabel` „Admin“, `PasswordRequired` „Bitte ein Passwort eingeben.“, `UsersLoadFailed` „Die Benutzer konnten nicht geladen werden.“, `UserCreated` „Benutzer angelegt.“, `UserCreateFailed` „Der Benutzer konnte nicht angelegt werden.“, `UserSaved` „Benutzer gespeichert.“, `UserSaveFailed` „Der Benutzer konnte nicht gespeichert werden.“, `UserDeleted` „Benutzer gelöscht.“, `UserDeleteFailed` „Der Benutzer konnte nicht gelöscht werden.“ |
| Registrierung | `Register` „Registrieren“, `UsernameAndPasswordRequired` „Bitte Benutzername und Passwort eingeben.“, `PasswordTooShort` „Das Passwort muss mindestens {0} Zeichen lang sein.“, `RegistrationFailed` „Die Registrierung ist fehlgeschlagen.“, `UsernameTaken` „Der Benutzername ist bereits vergeben.“, `UsernameLengthInvalid` „Der Benutzername muss 3 bis 20 Zeichen lang sein.“, `UsernameCharactersInvalid` „Der Benutzername darf nur Buchstaben, Zahlen, Unterstriche und Bindestriche enthalten.“, `UsernameReserved` „Dieser Benutzername ist reserviert.“, `UsernameBlocked` „Dieser Benutzername kann nicht verwendet werden. Bitte einen anderen wählen.“, `UsernameIsIpOrDomain` „Der Benutzername darf keine IP-Adresse oder Domain sein.“ |
| Fehleranzeige | `UnhandledError` „Es ist ein unerwarteter Fehler aufgetreten.“, `Reload` „Neu laden“, `ErrorPageTitle` „Fehler“, `DevelopmentModeHint` und `DevEnvironmentDetails` (sinngemäße Übersetzung der bisherigen Absätze) |

`UiStrings` erhält statische Eigenschaften nur für die fünf Validierungsschlüssel.

## Datenbankmigrationen

| Migrationsname | Betroffene Tabellen/Spalten | Beschreibung der Änderung |
|----------------|----------------------------|---------------------------|
| `RemoveUserEmail` | `Users.Email`, `IX_Users_Email` | `Up` entfernt zuerst den Index, dann die Spalte. `Down` stellt beides leer wieder her. |

- Erzeugung mit `dotnet ef migrations add RemoveUserEmail --project Rezepte.Web --startup-project Rezepte.Web` (`dotnet-ef` 11.0.1 ist installiert). Designer-Datei und Modell-Snapshot entstehen dabei; der Tabellenneubau stützt sich auf das Zielmodell im Designer.
- Vor der Übernahme das SQL per `dotnet ef migrations script` sichten: Erhalt der übrigen Spalten, eindeutiger Index auf `Username`, Standardwert von `IsAdmin`.
- Laut Modell verweist kein Fremdschlüssel auf `Users`; Rezepte und Kochbücher hängen nur über `UserId`-Werte daran. Der Migrationstest prüft ihren Erhalt trotzdem.
- Ältere Migrationen bleiben unverändert.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| E-Mail (alle Stellen) | Entfällt | Übergebene Werte werden ignoriert |
| `ProfileModel.Username` | Pflichtfeld (unverändert) | `UsernameRequired` |
| `PasswordModel` | Pflichtfelder, neues Passwort mindestens 6 Zeichen (unverändert) | `CurrentPasswordRequired`, `NewPasswordRequired`, `NewPasswordTooShort`, `ConfirmPasswordRequired` |
| Neuer Benutzer in der Admin-Verwaltung | Benutzername und Passwort sind Pflicht, geprüft in `CreateAsync` (unverändert) | `UsernameRequired`, `PasswordRequired`; keine Anfrage, Eingaben bleiben stehen |
| Registrierung | Unverändert | Deutsche Meldung im Formularpfad, englische in der JSON-Antwort |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Unwiderruflicher Datenverlust:** Alle gespeicherten Adressen werden beim ersten Start gelöscht. Die Release Notes nennen das unter „Wichtige Hinweise vor dem Update” und empfehlen die Sicherung von `rezepte.db` nach `Docs/install.md`. Vom Anwender ausdrücklich bestätigt (2026-12-28): Datenverlust akzeptiert, kein zusätzlicher automatischer Sicherungszwang vor der Migration gefordert.
- **Kein Downgrade ohne Sicherung:** Ältere Versionen erwarten die Spalte. Das automatische Update-Backup ist ein Export und ersetzt die Datenbanksicherung dafür nicht.
- **API-Vertrag:** `email` fehlt künftig in Antworten von Registrierung, Profil und Admin-API; in Anfragen wird es ignoriert. Hinweis in den Release Notes.
- **Record-Konstruktor `User`:** Der Parameter entfällt in der Mitte der Liste. Alle bekannten Aufrufe brechen beim Kompilieren, nicht still zur Laufzeit.
- **Externe Import-Plugins:** Die Projekte `Rezepte.Import.*` verwenden weder `IUserService` noch die Entity `User`; der öffentliche Vertrag bleibt gleich.
- **Screenshot-Skript:** `generate-screenshots.js` füllt `#register-email` und würde abbrechen; es wird angepasst, `Docs/screenshots/register.png` neu erzeugt. Das betrifft auch `demo.gif`, das dieses Bild enthält.
- **Abhängigkeiten:** keine neuen Pakete, kein Lizenzrisiko.

Auftragsfremde Befunde, die nicht behoben werden:

- `ReadErrorAsync` in beiden ViewModels prüft auf `string`, erhält aber ein `JsonElement`. Der Grund einer Ablehnung (z. B. „Benutzername vergeben“) erscheint in Profil und Admin-Verwaltung deshalb nie, nur die allgemeine Meldung. Beim Beheben müssen die Servicetexte mit übersetzt werden. Folge-Issue empfohlen.
- `UserProfile.razor` und `UserAdmin.razor` haben `Dispose`, aber kein `@implements IDisposable`; das Abmelden von `OnChange` läuft nicht.

### Stabilitätsbilanz

| Berührte Funktion | Regressionsweg | Geplanter Fortbestandsnachweis |
|-------------------|----------------|--------------------------------|
| Bestandsdatenbank und Anmeldung | Neuaufbau der Tabelle `Users` | `RemoveUserEmailMigrationTests`, Akzeptanzszenario 5 |
| Registrierung und Demo-Daten | Formular und Controller geändert | `AuthControllerTests`, `RegisterTests`, E2E 1 und 2 |
| Profil, Passwortwechsel, Session-Invalidierung | ViewModel und Service geändert | `UserProfileViewModelTests`, `UserServiceTests`, `SessionInvalidationTests`, E2E 3 bis 5 |
| Admin-Verwaltung | ViewModel, API und Suche geändert | `UserAdminViewModelTests`, `UserAdminTests`, `LegacyEmailFieldApiTests`, E2E 6 und 7 |
| Export, Wiederherstellung, Update-Backup | Format und Entity geändert | `ExportServiceRestoreTests`, `ExportServiceSystemBackupTests`, neue Tests 10 und 11, E2E 8 |
| Bestehende Hook-Prüfungen | Skripte geändert | Tests 17 und 18 (vor der Änderung grün, danach unverändert grün), `--all`-Läufe beider Skripte mit Exit 0; `translation-check.py --all` findet mindestens die Schlüssel, die es vorher fand |
| Fehlerseite und Fehlerleiste | Texte ausgelagert | Tests 19 und 20 |

Verglichen wird mit dem Ausgangslauf: `Rezepte.Tests` 1198 bestanden, 2 übersprungen; `Rezepte.Tests.Browser` 60 bestanden. Die Testläufe laufen nacheinander.

## Umsetzungsreihenfolge

1. **Reproduzierende Tests schreiben und fehlschlagen sehen (`/fix-with-test`)**
   - Voraussetzungen: keine; `bunit`, `ApiClientTestFactory` und das Muster aus `ShareLinkSettingsTests` sind vorhanden.
   - Beschreibung: Tests 1 bis 3 in `UserProfileTests` anlegen. Sie verwenden weder `Email` noch die ViewModel-Konstruktoren direkt und kompilieren daher vor und nach dem Umbau. Fehlschlag dokumentieren.
2. **E-Mail aus dem Code entfernen**
   - Voraussetzungen: Schritt 1
   - Beschreibung: Entity, `RezepteDbContext`, DTOs, Services, Controller, Export, ViewModels und Komponenten in einem Zug ändern, weil Zwischenstände nicht kompilieren. Betroffene Tests anpassen.
3. **Migration erzeugen und prüfen**
   - Voraussetzungen: Schritt 2 (Projekt kompiliert)
   - Beschreibung: `RemoveUserEmail` per `dotnet ef` erzeugen, SQL sichten, `RemoveUserEmailMigrationTests`, `LegacyExportArchive`, die Kompatibilitätstests für Alt-Exporte und `LegacyEmailFieldApiTests` schreiben.
4. **Ressourcen ergänzen**
   - Voraussetzungen: Schritt 2
   - Beschreibung: neue Schlüssel eintragen, `EmailOptional` entfernen, statische Eigenschaften und `UiStringsTests` anlegen.
5. **Texte umstellen**
   - Voraussetzungen: Schritt 4
   - Beschreibung: ViewModels, `UserProfile.razor`, `UserAdmin.razor`, `Register.razor`, `AuthController`, `MainLayout.razor` und `Error.razor` umstellen. Tests auf deutsche Texte anpassen, `ErrorPageTests` und `MainLayoutErrorBarTests` schreiben; Tests aus Schritt 1 werden grün.
6. **Git-Hook erweitern, Tests zuerst**
   - Voraussetzungen: Schritt 5, damit `--all` den verbleibenden Altbestand zeigt; Python ist bereits Voraussetzung der Hooks.
   - Beschreibung: Zuerst die Regressionstests 17 und 18 schreiben und gegen die unveränderten Skripte grün sehen. Dann die Tests 12 bis 16 schreiben und beide Skripte erweitern. Danach die drei Attributzeilen in `UserAdminViewModel` mit `l10n-ignore` kennzeichnen. Prüfkriterium: `razor-l10n-check.py --all` endet mit Exit 0, und der Bericht entspricht für die bearbeiteten Dateien der Tabelle „Erwartetes `--all`-Ergebnis“ im Abschnitt „Git-Hook“. Nur `MainLayout.razor` wird also noch gemeldet, und nur mit den dort genannten Texten. Weitere Treffer in diesen Dateien sind Fehler der Umstellung oder der Hook-Regel. `translation-check.py --all` muss trotz der Fixtures in `LocalizationHookScriptTests` mit Exit 0 enden.
7. **`AGENTS.md` anpassen**
   - Voraussetzungen: Schritte 5 und 6
   - Beschreibung: In A17 `UserAdminViewModel` und `UserProfileViewModel` streichen und die Zahl der Razor-Dateien anhand des `--all`-Berichts korrigieren. A17 bleibt für den Rest bestehen; der Stichtag `890af6b` bleibt. In A14 die Zahl der Migrations-Designer von 6 auf 7 anheben, wenn der Designer von `RemoveUserEmail` den Typnamen `BackgroundJob` enthält.
8. **Browser-Tests und Screenshot-Skript**
   - Voraussetzungen: Schritte 3 (einschließlich `LegacyExportArchive`) und 5; `RezepteAppFixture`, `RegisterTestsAppFixture`, `RegisterPage`, `RecipeSeedHelper` und `BrowserPageObjectBase` sind vorhanden.
   - Beschreibung: E-Mail aus Fixtures, `RegisterPage` und `generate-screenshots.js` entfernen, `UserAccountPageObject` und `UserAccountBrowserTests` anlegen. `LegacyExportArchive` in `Rezepte.Tests.Browser.csproj` einbinden, dann `RestoreTestsAppFixture`, `RestoreTestCollection`, `BackupRestorePageObject` und `LegacyExportRestoreBrowserTests` anlegen. `register.png` und `demo.gif` neu erzeugen.
9. **Dokumentation**
   - Voraussetzungen: Schritte 2 bis 8
   - Beschreibung: `changes.log`, `Docs/RELEASE_NOTES.md` (englisch und deutsch, mit Update-Hinweisen), FR-010 in `Docs/Anforderungskatalog.md`, `Docs/help/user-accounts.md`, `Docs/help/git-hooks/` (`beschreibung.md`, `ablauf-technisch.md`, `troubleshooting.md`) und `Docs/testing.md` anpassen.
10. **Gesamtlauf und PR**
    - Voraussetzungen: alle vorigen Schritte
    - Beschreibung: Beide Testprojekte vollständig ausführen und im Code nach verbliebenen E-Mail-Bezügen suchen (zulässig: alte Migrationen, Tests für Alt-Daten, `security.txt`-Kontakt). PR gegen `staging`, Titel nach Conventional Commits, `Closes #295`.

## Tests

### Neue Tests

| # | Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|---|--------------------|------------|-------------------------------------|
| 1 | `Submit_ShouldSaveProfile_WhenAccountHasNoEmail` (**reproduzierender Regressionstest**) | `UserProfileTests` | Profil ohne E-Mail geladen, Formular abgesendet: genau eine PUT-Anfrage. Schlägt vor dem Fix fehl. |
| 2 | `Submit_ShouldShowLocalizedSuccessMessage` | `UserProfileTests` | „Profil gespeichert.“; das Testprofil enthält eine gültige Adresse, damit der Test vor dem Fix nur an der Sprache scheitert |
| 3 | `ChangePassword_ShouldShowLocalizedSuccessMessage` | `UserProfileTests` | „Passwort geändert.“ |
| 4 | `Submit_ShouldShowLocalizedValidationMessages` | `UserProfileTests` | Leerer Benutzername, leere Passwortfelder, zu kurzes Passwort: deutsche Meldungen, keine Anfrage |
| 5 | `Render_ShouldNotContainEmailField` | `UserProfileTests`, `UserAdminTests` | Weder Feld noch Spalte vorhanden |
| 6 | `ValidationTexts_ShouldComeFromResource` | `UiStringsTests` | Jede statische Eigenschaft liefert den Text aus der Ressource |
| 7 | `Register_ShouldRedirectWithLocalizedError` (je bekannte Meldung, dazu eine unbekannte) | `AuthControllerTests` | Deutscher Text im Formularpfad |
| 8 | `Register_ShouldReturnEnglishError_WhenJson` und `Register_ShouldIgnoreEmail_WhenProvided` | `AuthControllerTests` | JSON bleibt englisch; Alt-Anfragen mit E-Mail funktionieren |
| 9 | `Migration_ShouldRemoveEmailAndKeepUserData`, `Migration_Down_ShouldRestoreEmptyColumn` | `RemoveUserEmailMigrationTests` | Datenbank bis `20261213163300_AddUserSecurityVersion` aufbauen, Benutzer mit und ohne E-Mail, Rezept und Kochbuch per SQL anlegen, migrieren. Spalte und Index fehlen, alle übrigen Werte sind gleich, `Username` bleibt eindeutig. `Down` legt die Spalte leer an. |
| 10 | `RestoreFromZipAsync_ShouldIgnoreEmail_WhenArchiveIsFromOlderVersion` | `ExportServiceRestoreTests` | Archiv aus `LegacyExportArchive` (`recipes.json` als Rohtext mit `"email"`): Benutzer und Rezepte werden angelegt |
| 11 | `ExportAllAsync_ShouldNotContainEmail` | `ExportServiceExportTests` | Kein Feld `email` in `recipes.json` |
| 12 | Hook meldet neue Texte: Einzelwort, mehrzeiliger Text, `@code`-Meldung, ViewModel-Meldung, Attribut ohne Ressource | `LocalizationHookScriptTests` | Exit 1 mit Datei, Zeile und Text |
| 13 | Hook und Umbenennung: (a) Datei mit Altbestand unverändert umbenannt; (b) dieselbe Datei umbenannt und um einen neuen festen Text ergänzt | `LocalizationHookScriptTests` | (a) Exit 0, und die Ausgabe nennt 1 geprüfte Datei, sodass Überspringen auffällt. (b) Exit 1 mit neuem Pfad und neuem Text; der Altbestand wird nicht genannt. |
| 13a | Hook meldet nicht: Altbestand in geänderter Datei, verschobene oder neu eingerückte Zeilen, Log- und Exception-Texte, CSS-Klassen, begründetes `l10n-ignore`, nicht gestagte Änderung | `LocalizationHookScriptTests` | Exit 0 |
| 14 | `translation-check.py`: gelöschter, noch verwendeter Schlüssel; gelöschte `.resx`; fehlender `nameof(UiStrings.…)`-Schlüssel; fehlender Schlüssel in umbenannter Datei (jeweils unter `Rezepte.Web/`) | `LocalizationHookScriptTests` | Exit 1 mit Schlüsselname |
| 14a | `translation-check.py`: fehlender Schlüssel nur in einer Datei unter `Rezepte.Tests/`, einmal gestagt, einmal bei gestagter `.resx`, einmal mit `--all` | `LocalizationHookScriptTests` | Exit 0; der Hook blockiert seine eigenen Testdaten nicht |
| 15 | `l10n-ignore` ohne Grund, mit und ohne Doppelpunkt | `LocalizationHookScriptTests` | Exit 1 mit Datei, Zeile und Text |
| 16 | `razor-l10n-check.py --all` mit Altbestand, den nur die neuen Regeln treffen, dazu ein Attribut mit begründetem `l10n-ignore` | `LocalizationHookScriptTests` | Exit 0; der Bericht nennt Datei, Zeile und Text des Altbestands, nicht aber das gekennzeichnete Attribut |
| 17 | **Regression** `razor-l10n-check.py`, bisherige Regeln: fester Text in `title`, `placeholder` oder `aria-label` und mehrwortiger Textknoten; Gegenfälle Razor-Ausdruck, Direktive, Kommentar, CSS-artiger Wert | `LocalizationHookScriptTests` | Exit 1 (auch bei unverändertem Text in einer gestagten Datei und mit `--all`), Gegenfälle Exit 0 |
| 18 | **Regression** `translation-check.py`, bisherige Regeln: fehlender `Localizer["…"]`-Schlüssel gestagt und mit `--all`, fehlender Schlüssel in einer Sprachvariante, ungültiger `.resx`-Header; Gegenfall konsistenter Stand | `LocalizationHookScriptTests` | Exit 1 mit Schlüssel bzw. Datei, Gegenfall Exit 0 |
| 19 | `ErrorPage_ShouldRenderGermanTexts` | `ErrorPageTests` | `GET /Error` über `SqliteFileWebApplicationFactory` nach Anlegen eines Benutzers: Titel und Überschrift „Fehler“ sowie beide Absätze deutsch; „Swapping to“ und „For local debugging“ fehlen |
| 20 | `ErrorBar_ShouldRenderGermanTexts` | `MainLayoutErrorBarTests` | `GET /login` auf demselben Weg: `#blazor-error-ui` enthält „Es ist ein unerwarteter Fehler aufgetreten.“ und „Neu laden“, nicht die englischen Texte |
| 21 | `UpdateMe_ShouldIgnoreEmail_WhenProvided`, `AdminCreateAndUpdate_ShouldIgnoreEmail_WhenProvided` | `LegacyEmailFieldApiTests` | Alt-Anfragen mit `email` gelingen; die Antworten enthalten kein `email` |
| 22 | `LegacyExportArchive` (Hilfsklasse) | – | ZIP mit `recipes.json` in der Struktur des Stands `9cc7651`: zwei Benutzer mit `email`, davon einer mit wählbarem Namen, und ein Rezept dieses Benutzers |

Die Altbestandsfälle der Tests 13, 13a und 16 verwenden Texte, die nur die neuen Regeln treffen (z. B. Einzelwörter). Mehrwortige Texte blockieren schon nach den bisherigen Regeln, die für ganze Dateien gelten.

Die Tests 19 und 20 prüfen das ausgelieferte HTML (nach HTML-Dekodierung) statt einer einzeln gerenderten Komponente. So brauchen sie weder Ersatzdienste für Anmeldung und Ladebalken noch einen künstlich ausgelösten Absturz.

`LocalizationHookScriptTests` arbeitet in einem temporären Git-Repository, trägt wie `RuntimePatchLevelScriptTests` die Kategorie `OsInterface` und wird ohne Python übersprungen. In der CI läuft diese Kategorie nicht blockierend.

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `UserProfileViewModelTests`, `UserAdminViewModelTests` | Neuer Konstruktorparameter (echter Localizer über `AddLocalization()`), deutsche Texte, E-Mail entfällt; `Filtered_ShouldMatchUsernameAndEmailCaseInsensitively` prüft nur noch den Benutzernamen |
| `UserServiceTests`, `SessionInvalidationTests` | Geänderte Signaturen; `UpdateProfileAsync_ShouldUpdateUsernameAndEmail_WhenValid` wird auf den Benutzernamen reduziert |
| `AuthControllerTests` | Konstruktor, Record `User`, deutscher Text statt `ReservedMessage` |
| `DemoDataSeedingJobHandlerTests` | Konstruktor des Records `User` |
| `HealthEndpointTests`, `ExportServiceRestoreTests`, `ExportServiceSystemBackupTests` | `Email` in Entity bzw. `ExportUserDto` entfällt |
| `CookieApiCsrfProtectionTests` | Anfragekörper mit `username` statt `email` |

### E2E-Tests (primärer Funktionsnachweis)

Die Szenarien laufen headless gegen die veröffentlichte Anwendung mit echter Datenbank. E2E 3 bis 7 verwenden je Test eigene Benutzer, weil Passwort- und Rollenänderungen Sitzungen beenden. Die Registrierung ist gesperrt, sobald ein Benutzer existiert. Deshalb legt `UserAccountPageObject` sie über `POST api/admin/users` an, mit dem Token des Fixture-Administrators aus `RecipeSeedHelper.GetSessionTokenAsync`; in E2E 6 geschieht das Anlegen selbst über die Oberfläche. E2E 8 läuft in einer eigenen Collection mit eigenem Anwendungsprozess und eigener Datenbank. Geometrische Assertions entfallen, weil kein Dialog, Overlay oder Panel geändert wird.

| # | Priorität | Szenario | Testdatei | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|---|-----------|----------|-----------|-------------------------------|-------------------|
| 1 | Pflicht | Registrierung ohne E-Mail-Feld, danach Anmeldung (bestehende Tests angepasst, zusätzlich: Feld nicht vorhanden) | `RegisterTests` | E-Mail entfernt, Registrierung funktioniert | Browser-Formular wird direkt an die API gesendet |
| 2 | Pflicht | `Register_WithReservedUsername_ShowsGermanError`: Name `admin`, deutsche Meldung, danach gültige Registrierung | `RegisterTests` | Keine englischen Meldungen | Meldung entsteht erst nach der Weiterleitung |
| 3 | Pflicht | `SaveProfile_ShowsGermanSuccessAndPersists`: Benutzername ändern, „Profil gespeichert.“, neu laden, Wert erhalten | `UserAccountBrowserTests` | Profil ohne E-Mail speicherbar | Nur der echte Formularablauf führt die Validierung aus, die den Fehler auslöste |
| 4 | Pflicht | `ChangePassword_ShowsGermanSuccess`: Meldung sichtbar, Anmeldung mit neuem Passwort in neuem Browserkontext | `UserAccountBrowserTests` | Deutsche Meldung, Logik unverändert | Belegt Anzeige und Wirkung |
| 5 | Pflicht | `ProfileForms_WithInvalidInput_ShowGermanValidation`: Profil mit leerem Benutzernamen absenden („Bitte einen Benutzernamen eingeben.“), danach Passwortformular mit leeren Feldern und zu kurzem Passwort | `UserAccountBrowserTests` | Deutsche Validierungsmeldungen | Belegt die Ressourcenauflösung in der veröffentlichten Anwendung |
| 6 | Pflicht | `AdminCreatesAndDeletesUser_WithoutEmail`: „+ Anlegen“ mit leerem Formular → „Bitte einen Benutzernamen eingeben.“; nur Benutzername ausfüllen und erneut anlegen → „Bitte ein Passwort eingeben.“, kein neuer Tabelleneintrag; Passwort ergänzen und anlegen → „Benutzer angelegt.“; Anmeldung des neuen Benutzers in neuem Browserkontext, löschen → „Benutzer gelöscht.“; keine E-Mail-Spalte | `UserAccountBrowserTests` | Admin-Verwaltung ohne E-Mail, deutsche Fehler- und Erfolgsmeldungen | Belegt Oberfläche, API und Datenbank zusammen |
| 7 | Pflicht | `AdminChangesUserRole_ShowsGermanSuccessAndPersists`: Admin-Kennzeichen eines Benutzers setzen, speichern, „Benutzer gespeichert.“, Seite neu laden, Kennzeichen erhalten; der Benutzer meldet sich in neuem Browserkontext an und sieht den nur für Administratoren sichtbaren Menüpunkt „Sicherung“ | `UserAccountBrowserTests` | Admin-Verwaltung: Benutzer ohne E-Mail speicherbar, deutsche Meldung | Nur der Ablauf über die Tabelle belegt, dass Speichern ohne E-Mail die Rolle dauerhaft ändert |
| 8 | Pflicht | `RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes`: als Administrator ein vorhandenes Rezept anlegen, in `BackupRestore.razor` die Datei aus `LegacyExportArchive` wählen, Browser-Rückfrage bestätigen, Erfolgsmeldung abwarten. Danach: Rezept aus dem Export über die Suche auffindbar, vorheriges Rezept entfernt, zweiter Benutzer in der Benutzerverwaltung vorhanden, keine E-Mail sichtbar | `LegacyExportRestoreBrowserTests` | Alte Exportdateien bleiben wiederherstellbar | Upload, Rückfrage und Wiederherstellung wirken nur in der Oberfläche zusammen |

In E2E 8 trägt der erste Benutzer im Archiv den Namen des angemeldeten Administrators, aber eine andere Id. `ExportService` überspringt ihn dann und ordnet sein Rezept dem Administrator zu, der es deshalb findet. Der angemeldete Administrator bleibt bei der Wiederherstellung erhalten.

| Betroffener bestehender E2E-Test | Grund der Anpassung |
|-------------------|---------------------|
| `RegisterTests`, `RegisterPage` | `FillEmailAsync` und `#register-email` entfallen |
| `RezepteAppFixture`, `BrowserPageObjectBase` | Registrierung ohne `Email` |
| `Rezepte.Tests.Browser.csproj` | Bindet `LegacyExportArchive` ein |

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: registrieren und Profil speichern | Absenden der Formulare | Leere Datenbank, kein Benutzer | Registrieren, anmelden, Einstellungen → Profil, Benutzername ändern, speichern | Nirgends ein E-Mail-Feld; „Profil gespeichert.“ | E2E 1 und 3 |
| 2 | Passwort ändern, mit Fehleingaben | Klick auf „Passwort ändern“ | Angemeldeter Benutzer | Erst ungültig, dann gültig ausfüllen | Deutsche Validierungsmeldung, danach „Passwort geändert.“; neues Passwort gilt | E2E 4 und 5 |
| 3 | Benutzer verwalten | Klick auf „+ Anlegen“ | Angemeldeter Administrator, neuer Benutzer existiert noch nicht | Erst ohne Benutzername, dann ohne Passwort anlegen; fehlende Angabe ergänzen und anlegen; Rolle ändern; löschen | „Bitte einen Benutzernamen eingeben.“, dann „Bitte ein Passwort eingeben.“; es entsteht kein Benutzer, und die Eingaben bleiben stehen. Danach deutsche Erfolgsmeldungen, Tabelle ohne E-Mail-Spalte | E2E 6 (Fehleingaben, anlegen, löschen), E2E 7 (Rolle ändern), `UserAdminViewModelTests` |
| 4 | Abgelehnte Registrierung | Absenden des Formulars | Leere Datenbank | Benutzername `admin` | Deutsche Meldung; der Benutzer kann sofort einen anderen Namen eingeben | E2E 2 |
| 5 | Update einer Bestandsinstallation | Start der neuen Version | Datenbank der Vorversion mit Benutzern mit und ohne E-Mail sowie Rezepten | Anwendung starten, mit bisherigem Passwort anmelden | Anmeldung und Rezepte unverändert; Spalte `Email` fehlt | Test 9 und reale Abnahme mit einer Datenbank, die der Stand `9cc7651` erzeugt hat |
| 6 | Alten Export wiederherstellen | Wiederherstellung durch den Administrator | Exportdatei des Stands `9cc7651` mit E-Mail | Datei hochladen, bestätigen | Wiederherstellung erfolgreich, Benutzer und Rezepte vorhanden | Test 10, E2E 8 und reale Abnahme |
| 7 | Neuer fester Text | `git commit` | Hook eingerichtet, Datei mit Altbestand | Festen Text ergänzen und committen; danach durch Ressource ersetzen | Erst Abbruch mit Datei, Zeile und Lösungshinweis; danach gelingt die Prüfung, Altbestand wird nicht gemeldet | Tests 12 bis 18, realer Hook-Lauf |

Es gibt keine externen Abhängigkeiten. Die einzige Wartesituation ist die Migration beim Start: Bis zu ihrem Ende antwortet die Anwendung nicht, danach startet sie ohne Zutun.

## Offene Punkte

Keine. Alle fünf Scope-Ausschlüsse und der Datenverlust durch die Migration sind bestätigt (2026-12-28).
