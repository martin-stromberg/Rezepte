# Übersetzte Anforderungsbeschreibung: Turnusmäßige NuGet-Paketprüfung

## Fachliche Zusammenfassung

Es ist eine turnusmäßige Prüfung aller in der Solution `Rezepte.sln` direkt referenzierten NuGet-Pakete durchzuführen: verfügbare Updates, Schwachstellen, Deprecations und Breaking-Change-Risiken sind zu ermitteln und in einem Analysebericht mit Risikoklassifikation zu dokumentieren. Als unbedenklich eingestufte Updates (Risiko niedrig bis mittel) sind direkt in einem Pull Request gegen `staging` umzusetzen; risikoreiche Updates werden dokumentiert und bei Major-Updates zusätzlich als Folge-Issue erfasst. Enthalten sind alle 11 Projekte der Solution sowie die lokale Paketquelle `lib/nuget` (insbesondere `msTools.Updater`).

## Fachlicher Scope

- **Verarbeitungseinheit:** ein direkt referenziertes NuGet-Paket (`PackageReference`) innerhalb der Projekte der Solution `Rezepte.sln` — der Bestand ist bei Ausführung erneut zu ermitteln (zum Erstellungszeitpunkt: 36 direkte `PackageReference`-Einträge, 27 unterschiedliche Pakete in 11 Projekten: `Rezepte.Web`, `Rezepte.Import.*`, `Rezepte.Tests*`, `Rezepte.Updater.TestHost`). Transitive Abhängigkeiten werden nur aufgenommen, wenn sie verwundbar oder deprecated sind oder ein direktes Update transitive Konflikte auslöst.
- **Auslösende Ereignisse:** turnusmäßige (wöchentliche) Prüfung, ausgelöst durch den Prozess rund um `.github/workflows/review-nuget-packages.yml`; ausgehender Stand ist der aktuelle `staging`-Branch zum Bearbeitungszeitpunkt.
- **Erwartete Wirkung:**
  - Ein Analysebericht als Tabelle aller geprüften Pakete (installierte Version, neueste relevante Version, Update-Typ Patch/Minor/Major, Schwachstellen-/Deprecation-Status, Risikobewertung niedrig/mittel/hoch, kurze Begründung) im Pull Request oder als Issue-Kommentar.
  - Ein Pull Request gegen `staging` mit allen unbedenklichen Updates, sofern mindestens eines existiert; `dotnet restore Rezepte.sln`, `dotnet build` und die relevanten `dotnet test`-Läufe sind erfolgreich, ohne neue Warnungen oder unerklärte Test-/Verhaltensänderungen.
  - Dokumentation aufgeschobener Empfehlungen im PR-Body inklusive Folge-Issues bei Major-Updates oder Breaking Changes.
  - Falls keine unbedenklichen Updates existieren: kein leerer Pull Request, stattdessen Analysebericht als Issue-Kommentar mit Begründung.
- **Umgang mit fehlenden Objekten:**
  - Fehlende Vergleichsdaten zu `msTools.Updater` (lokaler Feed `lib/nuget`, nicht gegen nuget.org allein bewertbar): explizit als fehlend kennzeichnen.
  - Pakete ohne auswertbare Quellen, Release Notes oder Repository-Historie: im Bericht als „nicht bewertbar" kennzeichnen statt Risikoeinschätzung zu raten.
  - Bereits bekannte Befunde aus dem wöchentlichen `security-scan.yml`-Lauf und PR-nahen Scans: nicht unkommentiert duplizieren, sondern als Eingangsinformation nutzen.
- **Scope-Ausschlüsse:**
  - Keine Aktualisierung von npm-Abhängigkeiten (`package.json`/`package-lock.json`).
  - Keine Aktualisierung von Versionen der GitHub Actions.
  - Keine Aktualisierung des .NET-SDK bzw. des `TargetFramework` (`net11.0`) selbst.
  - Keine generelle Aktualisierung transitiver Abhängigkeiten.
  - Kein Wechsel zu Central Package Management oder `packages.lock.json`-Lockfiles.
  - Keine Umsetzung risikoreicher Updates (hoch) im selben Pull Request — diese werden nur dokumentiert bzw. als Folge-Issue eskaliert.

## Betroffene Klassen und Komponenten

Da es sich um eine Wartungs-/Betriebsaufgabe handelt, sind keine Anwendungsklassen betroffen. Betroffene oder neu zu erstellende Artefakte:

- Alle `*.csproj`-Dateien der Solution `Rezepte.sln` (11 Projekte): `PackageReference`-Einträge mit aktualisierten Versionsangaben, inklusive Vereinheitlichung von Version-Drift zwischen Projekten.
- `nuget.org`-Quelle und lokale Quelle `lib/nuget` (Paket `msTools.Updater`) als Bewertungsgrundlage.
- Pull Request gegen `staging` mit Analysebericht im PR-Body bzw. Issue-Kommentar als Ergebnisartefakte.
- Ggf. neue Folge-Issues für risikoreiche Empfehlungen (Major-Updates, Breaking Changes).
- `.github/workflows/review-nuget-packages.yml` — nur insofern relevant, als die Frage offen ist, ob das darin enthaltene Issue-Template an diese präzisierte Fassung angeglichen werden soll; eine Anpassung ist nicht automatisch Teil dieser Aufgabe.
- Tests: bestehende `dotnet test`-Läufe als Akzeptanznachweis, keine neuen Testklassen aus der Anforderung ableitbar.

## Implementierungsansatz

Aus der Anforderung ableitbares Vorgehen (keine erfundenen Implementierungsdetails):

- Paketbestand bei Ausführung erneut ermitteln (nicht auf die Zahlen der Anforderung verlassen).
- Pro direkt referenziertem Paket prüfen:
  - verfügbare stabile Updates, getrennt nach Patch/Minor/Major; Prereleases nur berücksichtigen, wenn die installierte Version bereits ein Prerelease ist oder ein Prerelease ausdrücklich empfohlen wird,
  - Schwachstellen mindestens per `dotnet list package --vulnerable --include-transitive` sowie ergänzend über GitHub Advisory Database bzw. NuGet-Informationen,
  - Deprecation per `dotnet list package --deprecated` sowie fehlende Weiterentwicklung (letztes Release, Upstream-Repository-Status),
  - empfohlene Nachfolgepakete bei Deprecation/EOL inklusive Lizenz- und Wartungsindikatoren,
  - Breaking Changes und Verhaltensänderungen anhand von Release Notes, Changelogs und API-/Vertragsänderungen.
- `Microsoft.*`- und `System.*`-Pakete nur innerhalb der .NET-11-Welle/SDK-Linie konsistent aktualisieren.
- Version-Drift zwischen Projekten im gleichen Zug vereinheitlichen, sofern kein zusätzliches fachliches Risiko entsteht.
- Ergebnisse nach dem vorgegebenen Risikomodell klassifizieren:
  - **niedrig:** Patch-Updates ohne bekannte Breaking Changes; reine Dev-/Test-Pakete ohne Laufzeitbezug,
  - **mittel:** Minor-Updates ohne bekannte Breaking Changes; Patch-Updates produktionsrelevanter Pakete,
  - **hoch:** Major-Updates; Updates mit Breaking Changes oder erwartbaren Verhaltensänderungen; Updates mit EF-Core-Migrationsbedarf; sicherheitsrelevante Major-Sprünge; nicht auswertbare Pakete mit produktivem Laufzeitbezug.
- Updates mit Risiko niedrig/mittel in einem Feature-Branch umsetzen und als Pull Request gegen `staging` einstellen (Repository-Workflow: Feature-Branch → PR gegen `staging` → Promotion nach `main`).

## Konfiguration

Keine Konfigurierbarkeit aus der Anforderung ableitbar. Die bestehenden Paketquellen (`nuget.org`, lokaler Feed `lib/nuget`) sind als gegeben vorausgesetzt; der Prozess zur Bereitstellung neuer `msTools.Updater`-Versionen ist ein offener Punkt.

## Offene Fragen

1. **[offen]** Schwachstelle, deren Fix einen Major-Sprung oder Breaking Change erfordert: trotzdem sofort als Pull Request umsetzen (Sicherheit priorisiert) oder als Folge-Issue eskalieren (Stabilität priorisiert)?
2. **[offen]** Wie werden neue Versionen von `msTools.Updater` in `lib/nuget` bereitgestellt und geprüft? Ohne diesen Prozess ist die Aktualitätsbewertung nur eingeschränkt möglich.
3. **[offen]** Ein einzelner Pull Request für alle unbedenklichen Updates oder Gruppierung nach Bereich (produktiv, Test, Plugin)? Standard laut Anforderung: ein Pull Request, solange der Umfang überschaubar und gemeinsam reviewbar bleibt.
4. **[offen]** Soll das Issue-Template in `.github/workflows/review-nuget-packages.yml` an diese präzisierte Fassung angeglichen werden, damit künftige wöchentliche Instanzen nicht wieder die unpräzise Ursprungsfassung enthalten?
5. **[offen, als Vorgabe formuliert]** Pakete ohne auswertbare Quellen, Release Notes oder Repository-Historie sind im Bericht als „nicht bewertbar" zu kennzeichnen statt eine Risikoeinschätzung zu raten — die Anforderung listet dies unter „Offene Punkte", formuliert es aber als verbindliche Regel; zu klären ist, ob es als Festlegung gilt.
