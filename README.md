# Rezepte

[![PR CI for Staging](https://img.shields.io/github/actions/workflow/status/martin-stromberg/Rezepte/pr-staging-ci.yml?label=PR%20CI%20for%20Staging)](https://github.com/martin-stromberg/Rezepte/actions)
[![License](https://img.shields.io/github/license/martin-stromberg/Rezepte)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com)
[![GitHub Page](https://img.shields.io/badge/GitHub%20Page-martin--stromberg.github.io%2FRezepte-5A1F1F?logo=github)](https://martin-stromberg.github.io/Rezepte/)

Rezepte ist eine deutschsprachige Webanwendung zur Verwaltung von Kochbüchern, Rezepten, Bildern und geplanten Mahlzeiten. Das Projekt kombiniert eine Blazor-Server-Oberfläche mit JSON/API-Endpunkten, SQLite-Persistenz und optionalen KI-gestützten Importfunktionen.

Einen Überblick mit Screenshots und Download-Links bietet die GitHub Page des Projekts.

## Funktionsumfang

- Benutzerregistrierung, Login und Logout mit Cookie-Authentifizierung.
- Kochbücher mit Sortierung, Detailseiten und mehreren Rezepten.
- Rezeptverwaltung mit Zutaten, Zubereitungsschritten, Bildern und Beilagen.
- Öffentliche Links zum Teilen einzelner Rezepte mit zeitlich begrenzter Gültigkeit und anonymer Nur-Lesen-Ansicht.
- Einkaufsliste, Kalenderansicht und Rezeptsuche.
- Import aus Backups, Dateien, URLs und unterstützten Webseiten.
- Plugin-Framework für Rezeptimporte und optionale KI-gestützte Imports.
- Integritätsprüfung externer Import-Plugins per SHA-256-Manifest oder Admin-Freigabe; nicht verifizierbare oder abweichende Artefakte werden nicht geladen und erscheinen mit Fehlerstatus in der Pluginverwaltung.
- Export- und Sicherungsfunktionen inklusive Programmupdates.

Den vollständigen Funktionsumfang findest du in der [Dokumentation](Docs/features.md).

## Screenshots

Die folgenden Screenshots zeigen die Anwendung nach einer Erstregistrierung mit aktivierter Demodaten-Option:

![Demo-GIF](Docs/screenshots/demo.gif)

## Tech-Stack

- .NET 11
- ASP.NET Core / Blazor Server mit Interactive Server Components
- Entity Framework Core mit SQLite
- xUnit, FluentAssertions, Moq und EF-Core InMemory für Tests
- Serilog für Console- und Datei-Logging
- QuestPDF für PDF-Erzeugung
- Google Cloud Vision und Gemini für optionale KI-Funktionen

## Voraussetzungen

- .NET SDK 11 oder neuer
- Für den Standardbetrieb keine externe Datenbank; SQLite wird lokal verwendet.
- Optional für KI-Funktionen: Gemini API-Key und bei Fotoimporten zusätzlich ein Google-Service-Account für Vision.

Details zur lokalen Einrichtung der Google-Credentials stehen im [Entwickler-Leitfaden](Docs/development-guide.md), zum Produktionsbetrieb im [Deployment-Leitfaden](Docs/deployment-guide.md).

## Lokaler Start

```powershell
dotnet restore
dotnet run --project Rezepte.Web
```

Das vorhandene Launch-Profil startet die Anwendung unter:

```text
http://localhost:5220
```

Beim ersten Start wird die SQLite-Datenbank automatisch vorbereitet. Sind EF-Core-Migrationen vorhanden, werden sie angewendet; andernfalls wird die Datenbank erstellt.

## Tests

```powershell
dotnet test
```

Details zu Testprojekten, Browser-Tests mit Playwright und dem NuGet-Sicherheitscheck findest du in [Docs/testing.md](Docs/testing.md).

## Deployment

[Docs/install.md](Docs/install.md) ist die verbindliche Schritt-für-Schritt-Anleitung für Publish, Runtime-Prüfung und systemd-Betrieb auf Linux. Sie deckt beide Betriebsarten ab: eigenständig (ohne Reverse-Proxy) und hinter einem Reverse-Proxy mit TLS-Terminierung.

Für den Betrieb unter einem Pfad-Präfix muss `PathBase` auf dieses Präfix gesetzt sein (z. B. `/rezepte`), und der Reverse-Proxy muss den vollen Pfad unverändert weiterreichen (kein Pfad-Stripping). Der dateibasierte Rezept-Import/Foto-Upload wird in dieser Betriebsart unterstützt; die manuelle Verifikation hinter einem echten Reverse-Proxy beschreibt [Docs/install.md](Docs/install.md#b8-verifikation-des-foto-imports-hinter-dem-reverse-proxy).

Bei einem framework-abhängigen Publish (`--self-contained false`) müssen auf dem Server die passenden .NET-11-Shared-Frameworks für `Microsoft.NETCore.App` und `Microsoft.AspNetCore.App` installiert sein. Wenn die Server-Runtime nicht verlässlich bereitsteht, sollte stattdessen die in `Docs/install.md` dokumentierte self-contained Alternative verwendet werden.

## Weitere Informationen

- [GitHub Page (Projekt-Präsentation)](https://martin-stromberg.github.io/Rezepte/)
- [GitHub Page — Pflege und Deployment](Docs/github-pages.md)
- [Projektübersicht und Funktionsumfang](Docs/features.md)
- [Projektstruktur](Docs/project-structure.md)
- [Projektstruktur und Ablagekonventionen (verbindlich)](AGENTS.md)
- [Konfiguration](Docs/configuration.md)
- [Sicherheit und Datenschutz](Docs/security.md)
- [Tests und Qualitätssicherung](Docs/testing.md)
- [Installationsanleitung](Docs/install.md)
- [Deployment-Leitfaden](Docs/deployment-guide.md)
- [Entwickler-Leitfaden](Docs/development-guide.md)
- [Dokumentation — Übersicht](Docs/index.md)
- [Funktionsbereiche](Docs/help/index.md)
- [Anforderungskatalog](Docs/Anforderungskatalog.md)
- [Abhängigkeiten und Sicherheitsstrategie](Docs/dependencies.md)
- [Release-Notes](Docs/RELEASE_NOTES.md)
- [Änderungsprotokoll](changes.log)
