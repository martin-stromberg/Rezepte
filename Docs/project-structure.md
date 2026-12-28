# Projektstruktur

Diese Seite beschreibt den vorhandenen Aufbau des Repositorys. Wohin neue Dateien gehören und welche Abweichungen bestehen, legt allein [AGENTS.md](../AGENTS.md) im Abschnitt „Projektstruktur und Ablagekonventionen“ verbindlich fest.

## Projekte der Solution `Rezepte.sln`

| Projekt | Inhalt |
|---|---|
| `Rezepte.Web/` | Webanwendung mit Blazor-Oberfläche, API, Services, Datenmodell und Migrationen |
| `Rezepte.Import.Abstractions/` | Öffentliche Verträge und neutrale Datentypen für Import-Plugins |
| `Rezepte.Import.PluginSdk/` | Isoliert baubare Parser- und URL-Hilfen für externe Import-Plugins |
| `Rezepte.Import.Plugins.Backup/` | Mitgeliefertes Plugin für den Import aus Backups |
| `Rezepte.Import.Plugins.AIFoto/` | Mitgeliefertes Plugin für den KI-Import aus Fotos |
| `Rezepte.Import.Plugins.AIUrl/` | Mitgeliefertes Plugin für den KI-Import von Webseiten |
| `Rezepte.Tests/` | Unit-, Komponenten-, Integrations- und Repository-Tests |
| `Rezepte.Tests.Browser/` | Browser-/E2E-Tests mit Playwright |
| `Rezepte.Tests.PluginFixture/` | Test-Plugin für Tests der Plugin-Infrastruktur |
| `Rezepte.Tests.PhotoImportPlugin/` | Test-Plugin für den Datei-Upload im Browser-Test, ohne OCR und externe Dienste |
| `Rezepte.Updater.TestHost/` | Testhost für den Updater (`msTools.Updater`) |

## Weitere Ordner im Repository-Root

| Ordner | Inhalt |
|---|---|
| `.githooks/` | Git-Hooks (`pre-commit`, `pre-push`), ihre Prüfskripte und Installationsskripte |
| `.github/` | Workflows, wiederverwendete Actions, Issue-Vorlagen, Dependabot-Konfiguration und Programmierrichtlinien |
| `contract-baselines/` | Vertragsbaselines der Import-Schnittstelle je Version |
| `Docs/` | Dokumentation, Release Notes, Screenshots und Arbeitsartefakte |
| `lib/` | Lokale NuGet-Pakete |
| `scripts/` | PowerShell- und Node-Skripte für Build, Prüfung, Release und Screenshots |
| `site/` | Projektseite für GitHub Pages |

## Bereiche in `Rezepte.Web`

| Ordner | Inhalt |
|---|---|
| `Assets/Fonts` | Serverseitig genutzte Schriften für die PDF-Erzeugung |
| `Components` | App-Rahmen und Router |
| `Components/Layout` | Layouts, Navigation und Ladeleiste |
| `Components/Pages` | Seiten mit Route, etwa Startseite, Anmeldung, Kochbücher, Rezepte, Kalender und Einstellungen |
| `Components/Settings` | Einstellungsbereiche und ihre Teile |
| `Components/Shared` | Wiederverwendbare Komponenten und Dialoge |
| `Configuration` | Options-Klassen und statische Bibliothekskonfiguration |
| `Controllers` | API-Endpunkte |
| `Data`, `Entities`, `Migrations` | EF-Core-Datenzugriff, Datenmodell und Schemaentwicklung |
| `DemoData` | Bilddaten für die Demo-Rezepte |
| `Dtos` | Request- und Response-Typen der HTTP-API |
| `Extensions` | Erweiterungsmethoden, DI-Registrierungen und Startkonfiguration |
| `Health` | Health Checks für Datenbank und Plugins |
| `Middleware` | Eigene Middleware |
| `Properties` | Startprofile |
| `Resources` | Texte der Oberfläche (`UiStrings.resx`, `IStringLocalizer<UiStrings>`) |
| `Security` | Bausteine für Sitzungsprüfung, Passwörter, Schlüssel, Rate Limits und Adressprüfung |
| `Services` | Fachlogik und Infrastruktur, siehe unten |
| `Telemetry` | Bereinigung von Telemetriedaten |
| `ViewModels` | ViewModels für Einstellungen, Benutzerverwaltung und Benutzerprofil |
| `wwwroot` | Statische Assets, CSS, JavaScript, Icons und Manifest |

### Themenordner in `Services`

| Ordner | Inhalt |
|---|---|
| `BackgroundJobs` | Warteschlange, Hintergrunddienst und Payloads der Jobs |
| `BackgroundJobs/Handlers` | Job-Handler und ihr Interface |
| `DemoData` | Erzeugung der Demo-Daten |
| `Export` | Export und Wiederherstellung, PDF-Erzeugung, Exportdateien und ihre Bereinigung |
| `Http` | Abruf entfernter Inhalte |
| `Import` | Import-Orchestrierung, Persistenz neutraler Importdaten und KI-Hostadapter |
| `Import/Plugins` | Plugin-Infrastruktur: Laden, Integrität, Installation, Updates und Einstellungen |
| `SecurityTxt` | Einstellungen und Ausgabe der `security.txt` |
| `Updates` | Programmupdates und Sicherung vor dem Update |
| `Validation` | Prüfung von Benutzernamen |

Services ohne eigenen Themenordner liegen direkt in `Services`.
