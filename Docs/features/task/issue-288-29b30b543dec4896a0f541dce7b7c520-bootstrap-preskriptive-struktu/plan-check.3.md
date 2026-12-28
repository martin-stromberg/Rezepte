# Plan-Gegenprüfung (3. Durchlauf)

## unbewiesen

- Die Freigabe des Regelabschnitts und der 30 IDs durch den Repository-Inhaber liegt nicht vor. Der Plan führt das richtig als Sperre; es ist keine Lücke.
- Build, Tests und Laufzeitverhalten nach den Verschiebungen sind geplant, nicht ausgeführt. Diese Prüfung hat keine Builds oder Tests gestartet.
- Die Verträglichkeit extern gepflegter Import-Plugins ist nur gegen die Plugins dieses Repositorys geprüft.
- R3, R11, R17, R22–R25, R27 und R28 wurden in diesem Durchlauf nur anhand der Dateiliste beurteilt. Die Aussage des Plans, alle 841 Dateien hätten genau eine Regel, wurde nicht nachgerechnet.
- K9, K10, K12, K13 und K14 wurden nicht vollständig neu gezählt. Es gilt die Zählung aus `plan-check.2.md`.

## kaputt

- Drei Aussagen des Regelabgleichs halten dem Bestand nicht stand: „Keine Abweichung“ bei R13 und R26 sowie die Trefferliste zu R18 (L19–L21).
- Die Erinnerung an die Prüfpunkte F3 und F4 geht bei jedem erneuten Lifecycle-Aufruf verloren (L22).

## unbekannt

- Ob der Repository-Inhaber die Entwicklerdokumentation in `Docs/help/` dort belassen will (L20). Davon hängt ab, ob R26 weiter gefasst oder eine Ausnahme ergänzt wird.

## Ergebnis

**Status:** Plan lückenhaft

5 Lücken: 4 Planbestandteile (L19–L22) und 1 Testanforderung (T5). Die Nummerierung setzt `plan-check.2.md` fort.

Alle fünf sind klein und lassen sich durch Textänderungen an `plan.md` schließen. Neue Konsolidierungen sind nicht nötig, höchstens bei L20 und L21 je eine Ausnahme. L20 und L21 würde der Regelabgleich in Schritt 1 voraussichtlich selbst finden, L19 und L22 nicht. Eine Kontrolle nur dieser fünf Punkte genügt danach.

### Nachweisumgebung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S3 (gilt für alle Befunde) | Commit `890af6b`, Plan-Stand nach der zweiten Nachbesserung | Windows, statische Prüfung: eigene Prüfskripte über alle 841 getrackten Dateien, `git grep`, Lesen einzelner Dateien | `.gitignore` des Commits | keine | keine | lesend, geschrieben wurde nur dieser Bericht | Linux-CI nicht geprüft | laut Umgebungsbeschreibung der Entwicklungsmaschine, r2 (2026-12-27), geprüft am 2026-12-28 (Angabe aus dem Plan übernommen) |

### Stand der 10 Lücken aus dem 2. Durchlauf

| Lücke | Ergebnis der eigenen Prüfung | Stand |
|---|---|---|
| L10 | R5 nennt die vier Ausnahmen. Eine Verfolgung aller Controller-Rückgaben, Request-Körper, Client-Aufrufe und `JsonSerializer`-Aufrufe fand keinen weiteren Fall | Behoben |
| L11 | R2 stellt auf den öffentlichen Vertrag ab. Die Liste der Host-Typen unter „Geprüft“ stimmt mit der eigenen Suche überein | Behoben |
| L12 | K15, einziger Fall in `Rezepte.Web` bei 45 geprüften Interfaces | Behoben |
| L13 | R13 und R14 trennen eindeutig nach Host, DI und Pipeline. Alle Dateien in `Extensions/` passen oder stehen in A7 | Behoben, aber siehe L19 zu den Options-Klassen |
| L14 | A17 und R16 „Neue Texte“ | Behoben; die Dateizahl ist etwas zu niedrig (siehe unten) |
| L15 | R12 regelt `*.razor.css`; alle 15 Dateien liegen neben ihrer Komponente | Behoben |
| L16 | K16; beide Grenzfälle stehen begründet unter „Geprüft“ | Behoben |
| L17 | `ExportJobFileStore` geht mit K11; Verwender und Namespace-Tabelle sind ergänzt | Behoben |
| L18 | Jeder Stand wird sofort committet, F1–F5 decken das Überschreiben und das Löschen ab | Weitgehend, siehe L22 |
| T4 | Alle sieben genannten Prüfwege sind erweitert, dazu Gegenrichtung und Probe mit bekannten Fällen | Weitgehend, siehe T5 |

### Prüfung von K15, K16 und A17

| ID | Eigene Prüfung | Ergebnis |
|---|---|---|
| K15 | Drei Implementierungen, alle in `Handlers/`. Nur `BackgroundJobHostedService.cs` braucht ein neues `using`; `ServiceCollectionExtensions.cs:22` hat es schon. Kein Test nutzt das Interface | Stimmt |
| K16 | Die Tests prüfen Layout, `App.razor`, Konfiguration und Registrierung. Keine andere Datei verweist auf die Klasse | Stimmt |
| A17 | 31 Razor-Dateien: 30 mit festem Text im Markup, dazu `ScheduledRecipes.razor` nur mit Zeichenketten in `@code` („Unbekannt“) | Richtig hergeleitet, Zahl etwas zu niedrig |

**Zur Angabe „27 bis 29“:** Eine Spanne ist zulässig, weil A17 über den Commit-Stand begrenzt ist und nicht über die Zahl. Zutreffend ist „rund 30“. Die 30 enthalten zwei Dateien mit nur einem kurzen Text: `SharedRecipePage.razor` („min“) und `CreateRecipeDialog.razor` („URL“). Der Plan zählt `@code` in R16 ausdrücklich mit; danach sind es 31.

### Eignung des Prüfverfahrens für R1–R29

Das Verfahren ist im Grundsatz geeignet. Die vollständige Zuordnung jeder Datei, die Suche in beide Richtungen, die Probe mit bekannten Fällen und die Pflicht zu Suchweg und Trefferzahl schließen die früheren methodischen Schwächen. Auch der andere Prüfer in Schritt 20 hilft.

Zwei Einschränkungen bleiben:

- Die Tabelle „Prüfwege und Ergebnis“ deckt bei vier Regeln nicht jeden Teil des Regeltexts ab (T5). Wer nur die Tabelle abarbeitet, übersieht diese Teile.
- Die Probe findet nur zu enge Prüfwege für schon bekannte Fälle. Deshalb müssen die Punkte 1 bis 3 des Verfahrens wirklich je Regel ausgeführt werden.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. `AGENTS.md` enthält den freigegebenen preskriptiven Regelabschnitt | Schritte 1–5, R1–R29, Aufhebung der Ignorierung | Szenarien 1, 4, 5, 8, 10, 11; Abgleich mit `approval.md` in Schritt 20 | Lücke (L19, L20: Ablageort nicht eindeutig; L22: Sicherung des Freigabenachweises) |
| 2. Freigegebene Konsolidierungen sind umgesetzt | Schritte 6–18, ein Commit je ID, Namespace-Tabelle | Bestehende Testreihen, manueller Aufruf, Szenarien 1, 3, 7 | Abgedeckt |
| 3. Nicht konsolidierte Abweichungen sind als Ausnahmen dokumentiert | A-Liste, Übernahme in Schritt 5, Regelabgleich in Schritt 1 und 20 | Szenarien 3, 9 | Lücke (L19–L21, T5) |
| 4. Strukturdokumente sind synchronisiert oder verweisen auf die Konvention | Schritt 19, Verweise in Schritt 5 | Szenario 6 | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **T5 – Vier Prüfwege decken nicht den ganzen Regeltext ab (Akzeptanzkriterium 3).** Zu ergänzen sind:

  | Regel | Was der Prüfweg auslässt | Eigene Nachsuche |
  |---|---|---|
  | R7 | Enums von Entities, die außerhalb von `Entities/` liegen | Nur `BackgroundJobStatus` (A14) |
  | R15 | Passwörter, Rate Limits, Adressprüfung | Nichts gefunden |
  | R16 | Meldungen außerhalb von `ViewModels/`, `Controllers/` und `Services/` | `Security/RemoteUrlGuard.cs` liefert sechs feste Meldungen, die `CookbooksController.cs:592` und `:623` an die Oberfläche geben |
  | R26 | Inhalt von `Docs/` und `Docs/help/`: Liegt dort jeweils das Richtige? | Siehe L20 |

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

- [ ] **L19 – R13 trifft nach seinem Wortlaut drei Typen, die in `AGENTS.md` nirgends erklärt wären.**
  - R13 verlangt „neue Options-Klassen“ und normalisierte Einstellungen in `Configuration/`. `PluginPackageInstallOptions` (`Services/Import/Plugins/`), `ExportCleanupSettings` (`Services/ExportCleanupService.cs:15`) und `OtlpSettings` (`Extensions/TelemetryExtensions.cs:77`) liegen woanders.
  - Die Begründung steht nur in der Prüftabelle, nicht unter „Geprüft, keine Abweichung“. Die eigene Bestehensregel des Plans verlangt sie dort, und nur dieser Abschnitt wird dem Inhaber vorgelegt.
  - Der monatliche Review liest nur `AGENTS.md` und könnte die drei Typen als Verstoß melden.
  - Abhilfe: R13 auf Klassen begrenzen, die an einen Abschnitt der Anwendungskonfiguration gebunden sind, und deren normalisierte Werte. Aufrufparameter, in der Datenbank gespeicherte Einstellungen und interne Hilfstypen folgen R11 bzw. bleiben bei ihrer Klasse. Dazu ein Eintrag unter „Geprüft“.
- [ ] **L20 – In `Docs/help/` liegt Entwicklerdokumentation, R26 sieht dort nur Bedien- und Funktionshilfe vor.**
  - Betroffen sind acht Dateien: `git-hooks/` (5), `github-actions.md`, `os-interface-tests.md` und `updater-requirements.md`. Sie beschreiben Hooks, CI, Test-Lanes und Anforderungen an eine Bibliothek.
  - `Docs/testing.md` liegt dagegen direkt in `Docs/`. Für ein neues Dokument zu Tests nennt der Bestand damit zwei Orte. Der Plan meldet „Keine Abweichung“.
  - Abhilfe: entweder R26 weiter fassen (z. B. „Hilfe zu einzelnen Funktionen und Entwicklungsabläufen“) oder die acht Dateien als Ausnahme führen. Verschieben ist nicht nötig; mehrere Dokumente verlinken sie.
- [ ] **L21 – `Rezepte.Tests/Telemetry/TelemetryTests.cs` ist nach R18 nicht zugeordnet.**
  - Fünf der acht Testmethoden prüfen `TelemetryExtensions` aus `Extensions/`, drei prüfen `TelemetryRedactionProcessor` aus `Telemetry/`.
  - R18 richtet sich nach dem Typ im Dateinamen, einen Typ `Telemetry` gibt es aber nicht. Der Spiegelordner `Rezepte.Tests/Extensions/` existiert und enthält bereits die Tests zum Logging.
  - Abhilfe: Verbleib unter „Geprüft“ begründen und R18 um Dateien ergänzen, die nach einem Thema benannt sind.
- [ ] **L22 – Die Absicherung der Prüfpunkte F3 bis F5 hat zwei Löcher.**
  - **Zeile in `todo.md`:** Der Plan trägt „Freigabenachweis F3 und F4 prüfen“ einmalig in Schritt 4 ein. Der Lifecycle überschreibt `todo.md` aber bei jedem Aufruf (Schritt 2, `lifecycle.md:102`), bevor er den Einstiegspunkt bestimmt. Nach einem Sitzungsende oder einer Fortsetzung über `continue.md` fehlt die Zeile, und das Löschen des Verzeichnisses hängt nicht mehr an F3 und F4. Die Tabelle „Wiedereinstieg nach Sitzungsende“ behandelt das nicht.
  - **Abschnitt „Abschlussprüfung“ der Aufgabenliste:** Er ist nach dem Löschen des Verzeichnisses die einzige Erinnerung an F5 und an die Tabelle im Pull Request. F3 und F4 prüfen aber nur den Abschnitt „Freigabe“. Lässt `/review-plan` die Abschlussprüfung weg, fällt das nicht auf.
  - Abhilfe: beim Wiedereinstieg mit Status `vollständig` die Zeile in `todo.md` prüfen und bei Bedarf neu eintragen; F3 und F4 auf beide Abschnitte ausdehnen.
  - Der Wortlaut der Freigabe selbst ist nicht gefährdet, weil jeder Stand sofort committet wird.

## Hinweise

### Geprüft und in Ordnung

- **Zählung:** 16 K-IDs und 14 A-IDs ergeben 30. Plan und Aufgabenliste stimmen überein.
- **Umsetzungsreihenfolge und Commits:** Die 20 Schritte sind widerspruchsfrei. K15 und K16 sind in Namespace-Tabelle, Verwendern, Stabilitätsbilanz, Reihenfolge und Sperrnachweis enthalten.
- **Geänderte Regeln:** Zwischen R2, R5, R9, R10, R14 und R16 wurde kein neuer Widerspruch gefunden. Bei R13 bleibt nur L19.
- **Freigabenachweis:** F1–F5 vertragen sich mit der Löschregel des Lifecycles. Dieser löscht erst, wenn alle Zeilen in `todo.md` erledigt sind und `continue.md` fehlt.
- **Namespaces:** Nur die drei im Plan genannten Dateien mit eigenen Typen weichen vom Ordnerpfad ab.
- **Fest eingetragene Pfade und Namespaces:** Außer dem Test zu K12 wurde kein Pfad gefunden, der bei einer Verschiebung bricht (ohne Feature- und Projektartefakte).
- **Weitere Zahlen bestätigt:** A1 (31 Records, 8 Controller), A2 (19), A3 (12), A6 (35), A9 (15 und 26), A12 (11), A14 (6 Designer und Snapshot), A16 (20, davon 12 Tests), K5 (19 Verwender), K11 (12 Verwender, 23 Dateien).
- **Testergebnis-Dateien:** Die `.trx`-Dateien aus dem 2. Durchlauf sind entfernt. Eine Suche nach lokalen Benutzerpfaden und typischen Rechnernamen in den Artefakten dieser Aufgabe blieb ohne Treffer.
- **Pflichtstufe 3, Scope-Klärung, Status der Ausschlüsse und Happy Path** sind vollständig. `querschnitt.md` existiert nicht.

### Kleinere Punkte (keine Lücken)

- **A17:** „27 bis 29“ durch „rund 30“ ersetzen und `RemoteUrlGuard` als Beispiel ergänzen. Durch „in `Rezepte.Web`, Stand Commit“ ist die Klasse schon erfasst, die Aufzählung nennt aber nur Controller und Services.
- **Bestehensregel:** Sie verlangt eine „umgesetzte“ Konsolidierung. In Schritt 1 ist noch nichts umgesetzt; gemeint ist dort eine vorgeschlagene.
- **Planungscommit:** Der Lifecycle schreibt `docs/features/…` klein. Git findet damit die unter `Docs/` geführten Dateien nicht (`git ls-files 'docs/index.md'` liefert nichts). Beim Stagen und beim späteren Löschen `Docs/` verwenden, wie der Plan es vorsieht.
- **Tests zum CSRF-Schutz** (`Security/ApiMutationCsrfGuardTests`, `Controllers/CookieApiCsrfProtectionTests`) und `Health/HealthEndpointTests` passen zu R18, wenn man nach dem Thema geht. Ein kurzer Eintrag unter „Geprüft“ würde Rückfragen vermeiden.
