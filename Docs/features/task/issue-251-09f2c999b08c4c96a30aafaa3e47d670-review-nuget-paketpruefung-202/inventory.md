# Bestandsaufnahme: Turnusmäßige NuGet-Paketprüfung

Analysiert wurden die Solution-, NuGet-, Workflow-, Dokumentations- und Testinfrastruktur bezogen auf die übersetzte Anforderung in `requirement.md`. Es handelt sich um eine Wartungs-/Betriebsaufgabe; es sind keine Anwendungsklassen, Datenmodelle, Enums oder Interfaces als fachliche Änderungsziele vorhanden.

## Zusammenfassung

- `Rezepte.sln` enthält 11 Projekte. Insgesamt existieren 36 direkte `PackageReference`-Einträge mit 27 unterschiedlichen Paket-IDs; 5 Projekte haben keine direkten Paketreferenzen.
- Es gibt aktuell keinen Version-Drift bei mehrfach referenzierten Paketen: alle 8 mehrfach verwendeten Paket-IDs stehen in allen Projekten auf derselben Version.
- Das SDK ist per `global.json` auf `11.0.100` gepinnt; das TargetFramework ist `net11.0`. `NuGet.config` definiert `lib/nuget` und `nuget.org` als Repository-Quellen.
- Im lokalen Feed liegt ausschließlich `msTools.Updater.0.10.4.nupkg`; das Paket enthält nur `net10.0`-Assets und ist in drei Projekten referenziert.
- Der wöchentliche `security-scan.yml`-Lauf und die PR-/Staging-Workflows nutzen dieselbe Composite Action für `dotnet list package --vulnerable --include-transitive`. Der wöchentliche `review-nuget-packages.yml`-Workflow erzeugt dedupliziert Review-Issues über `create-review-issue`.
- `Docs/dependencies.md` enthält bereits eine Abhängigkeitsstrategie, die aktuelle Test-Stack-/QuestPDF-Festlegungen und den dokumentierten `msTools.Updater`-Sonderfall.
- Der vorherige Lauf Issue #227/PR #230 ist abgeschlossen; die damals aufgeschobenen Folge-Issues #228 und #229 sind ebenfalls geschlossen und wurden im .NET-11-Lauf Issue #233/PR #235 umgesetzt.
- Test-Ausgangszustand: Restore erfolgreich, Release-Build der gesamten Solution mit `TreatWarningsAsErrors` erfolgreich (0 Warnungen/0 Fehler), Vulnerability- und Deprecation-Scan jeweils befundfrei. `Rezepte.Tests` deterministisch: 895 bestanden, 0 fehlgeschlagen, 2 Windows-bedingt übersprungen; `Rezepte.Tests` OsInterface: 15/15 bestanden; `Rezepte.Tests.Browser`: 58/58 bestanden. Ein CI-naher Coverage-Wiederholungslauf der deterministischen Lane bestätigte dasselbe Ergebnis und erzeugte Cobertura mit `line-rate=0.771`. Details und Nachweise: [Tests](inventory/tests.md).
- Verbleibende Testeinschränkung: Die 2 übersprungenen Unix-only-Tests wurden auf Windows nicht ausgeführt; sie sind kein Erfolgs- oder Fehlschlagsnachweis. Cleanup-Diagnosemeldungen zu gesperrten Dateien traten in erfolgreichen Testläufen auf.

## Details

- [Projekte und Pakete](inventory/projekte-und-pakete.md) — vollständige Projektliste, alle 36 direkten Paketreferenzen mit installierten Versionen, Mehrfachverwendung und Drift-Feststellung.
- [Build- und NuGet-Konfiguration](inventory/build-und-nuget-config.md) — SDK, TargetFramework, `NuGet.config`, lokaler Feed und `msTools.Updater`-Paketdetails.
- [Workflows und Security](inventory/workflows-und-security.md) — Security-Scan, NuGet-Review-Workflow, wiederverwendete Actions und CI-Testlanes.
- [Dokumentation und Vorlauf](inventory/dokumentation-und-vorlauf.md) — `Docs/dependencies.md`, Issue #227/PR #230 sowie Folge-Issues #228/#229 und deren späterer Umsetzungsstand.
- [Tests](inventory/tests.md) — Testinfrastruktur, vollständiger Ausgangszustand, Testlogs/TRX/Coverage und Scan-Nachweise.
