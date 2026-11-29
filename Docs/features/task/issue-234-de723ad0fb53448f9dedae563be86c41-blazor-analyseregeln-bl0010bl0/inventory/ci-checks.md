# CI-Checks und Gates

## PR gegen `staging`: `.github/workflows/pr-staging-ci.yml`

Trigger: `pull_request` auf `staging` (opened/synchronize/reopened). Jobs:

| Job | Gate | Inhalt | Blockierend? |
|-----|------|--------|--------------|
| `detect-backmerge` | — | Erkennt Back-merge-PRs (main→staging), überspringt dann alle Checks | — |
| `static-checks` | Gate 1–3 | `dotnet format Rezepte.sln --verify-no-changes --no-restore --severity error` (nur Format/Errors, keine Analyzer-Warnungen); Security-Scan (Composite Action); `dotnet build Rezepte.sln -c Release --no-restore -p:TreatWarningsAsErrors=true` | ja (ci-gate) |
| `build-and-test` | Gate 4–5 | Build `Rezepte.Web` + `Rezepte.Tests` Release; `dotnet test Rezepte.Tests --filter "Category!=OsInterface"` + Coverage (70 % Line-Threshold); ApiCompat-Contract-Export | ja (ci-gate) |
| `browser-tests` | — | Playwright `chromium` (`--with-deps`), `dotnet publish Rezepte.Web -c Release`, `dotnet test Rezepte.Tests.Browser`, `dotnet test Rezepte.Tests --filter "Category=OsInterface"`, Flaky-Retry + Analyse | **nein** — `continue-on-error: true` |
| `no-pending-backmerge` | — | Kein offener main→staging-Backmerge-PR | ja (ci-gate) |
| `ci-gate` | required check | Aggregiert `static-checks` + `build-and-test` + `no-pending-backmerge` (`if: always()`); `browser-tests` bewusst **nicht** Teil | required |

**Kritisch für diese Aufgabe:** der Static-Analysis-Schritt baut die gesamte
Solution mit `TreatWarningsAsErrors=true`. Sobald `<NoWarn>` entfernt ist,
schlagen alle 43 BL-Warnungen als Fehler durch — die Bereinigung muss also im
selben PR vollständig sein (oder alle Reststellen punktuell unterdrückt), ein
„NoWarn raus, Warnungen offen"-Zwischenstand ist nicht mergebar.
`dotnet format --severity error` ist auf diesem Branch ohne Befund
(Nachweis: [test-results/format-check.log](test-results/format-check.log), leer, Exit 0).

## Push auf `staging`: `.github/workflows/staging-ci.yml` („Pre-Release")

Gleiche Gate-Struktur (static-checks inkl. `TreatWarningsAsErrors`,
build-and-test inkl. Coverage-Gate, best-effort `browser-tests`) plus
Versions-/Pre-Release-Erzeugung. Die BL-Bereinigung wird also auch beim
Staging-Push erneut erzwungen.

## Promotion staging→main

`staging-to-main-promotion.yml` + `sync-staging-with-main.yml` steuern die
Promotion; Issue-#234-Referenzen schließen das Issue erst bei Erreichen von
`main` (Staging-Workflow, siehe Repo-Regeln zu Closing-Keywords).

## Lokale Reproduktion der CI-Befehle

```powershell
# Gate: static analysis (schlägt nach NoWarn-Entfernung bei offenen Warnungen fehl)
dotnet build Rezepte.sln --configuration Release -p:TreatWarningsAsErrors=true

# Gate: build & test
dotnet build Rezepte.Web/Rezepte.Web.csproj --configuration Release
dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --filter "Category!=OsInterface"

# Best-effort-Lane (lokal)
dotnet build Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj   # triggert Publish via Target
dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj
dotnet test Rezepte.Tests/Rezepte.Tests.csproj --filter "Category=OsInterface"
```
