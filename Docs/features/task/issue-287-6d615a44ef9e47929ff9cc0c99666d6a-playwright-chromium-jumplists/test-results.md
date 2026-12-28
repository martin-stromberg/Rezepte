# Test-Ergebnisse (final, Stand Commit `916a841`)

## Ergebnis

**Status:** Erfolgreich. Alle automatisierten Tests grün, Screenshot-Skript vollständig durchgelaufen, alle 7 Screenshots sichtgeprüft ohne Befund, Jumplist-Kernanforderung (Issue #287) bestätigt.

## Testläufe (selbst ausgeführt in dieser Sitzung)

| Lauf | Ergebnis |
|------|----------|
| `dotnet build Rezepte.sln -c Release` | 0 Fehler, 0 Warnungen |
| `dotnet test Rezepte.Tests -c Release --no-build --filter "Category!=OsInterface"` | 1173 bestanden, 2 übersprungen (vorbestehend, plattformbedingt), 0 fehlgeschlagen |
| `dotnet test Rezepte.Tests -c Release --no-build --filter "Category=OsInterface"` | 25 bestanden, 0 fehlgeschlagen |
| `dotnet test Rezepte.Tests.Browser -c Release --no-build` (3 Läufe) | je 60 bestanden, 0 fehlgeschlagen |
| `ChromiumJumpListTests` isoliert | 1 bestanden |
| `node generate-screenshots.js` | Exit 0, 7 Bilder erzeugt |

**Gesamt Unit+Browser:** 1198 + 60 = 1258 bestanden, 2 übersprungen, 0 fehlgeschlagen.

## Jumplist-Kernanforderung (Issue #287)

`%AppData%\Microsoft\Windows\Recent\CustomDestinations` vor und nach einem vollständigen Durchlauf der Browser-Testsuite (60 Tests, u. a. mehrere Playwright-Chromium-Starts) verglichen: **69 Dateien vorher, 69 Dateien nachher, Dateiliste identisch** (`diff` ergab keine Abweichung). Die 69 vorhandenen Dateien sind vorbestehend und nicht diesem Projekt zuzuordnen (siehe frühere Diagnose in dieser Sitzung). Kein einziger automatisierter Chromium-Start dieser Sitzung hat eine neue Jumplist-Datei erzeugt.

## Sichtprüfung der Abnahme-Screenshots

Alle 7 Bilder unter `Docs/screenshots/` einzeln angesehen, keines zeigt einen Layout-Defekt, abgeschnittenen Text oder falsche Breite:

| Bild | Befund |
|------|--------|
| `home.png` | Ohne Befund. "Morgen" korrekt (heutiges Datum 28.12., Termin am 29.12.). |
| `cookbooks.png` | Ohne Befund. |
| `recipes.png` | Ohne Befund. |
| `recipe-detail.png` | Ohne Befund. |
| `calendar.png` | Ohne Befund. Uhrzeiten korrekt ohne `:t`-Artefakt (z. B. "18:00"), kein Zeitzonen-Versatz, Tagesüberschrift "Montag, 28. Dezember" stimmt mit dem aktuellen Datum überein. |
| `shopping-list.png` | Ohne Befund. |
| `register.png` | Ohne Befund. |

## Zusammenfassung der Review-Konvergenz

Acht Runden paralleler Reviews (plan-review, usability-review, code-review, license-check) über den gesamten Branch `956353d..916a841`:

- **Plan-Review (Runde 8):** „Vollständig umgesetzt" — alle sechs Scope-Erweiterungen aus `requirement.md` umgesetzt, Jumplist-Kernanforderung unberührt. Ein Punkt außerhalb des Plans (Rezept/Tageszeit/Portionen gelten für die gesamte Serie) vom Anwender als bekannte, bewusst zurückgestellte Einschränkung entschieden (siehe `requirement.md`, Issue #291).
- **Usability-Review (Runde 6):** Keine im Scope liegenden Befunde mehr; verbleibende niedrige Punkte sind vorbestehend oder bewusst zurückgestellt.
- **Code-Review (Runde 8):** 0 hohe, 1 mittlerer Befund (derselbe, vom Anwender entschiedene Punkt wie oben), mehrere niedrige Punkte (Testabdeckung, Codepflege) — nicht blockierend.
- **License-Check (8 Runden):** „Keine Unstimmigkeiten" in jeder Runde; keine neue Drittanbieter-Abhängigkeit über den gesamten Branch.

## Bekannte, bewusst nicht behobene Punkte (für PR-Beschreibung)

1. Rezept, Tageszeit und Portionen eines Serientermins gelten für die gesamte Serie, auch rückwirkend, ohne Hinweis im Dialog — kein Datenverlust, Konsequenz des fehlenden Einzelvorkommen-Modells, zusammen mit Issue #291 zu betrachten.
2. Ein geleertes Datumsfeld im Bearbeitungsdialog wird beim Speichern als `01.01.0001` übernommen — vorbestehend, nicht durch diese Bearbeitung verursacht.
3. `PUT api/calendar/{id}` ist eine Breaking Change: `RecipeId` ist jetzt Pflichtbestandteil des Request-Bodys für eine unveränderte Rezeptzuordnung; ein externer Aufrufer, der das Feld bisher wegließ, würde die Zuordnung jetzt löschen statt sie zu erhalten (siehe `plan.md`).
