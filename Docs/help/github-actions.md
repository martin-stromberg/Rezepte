# GitHub Actions

Das Repository enthält Workflows für den zweistufigen Staging-Flow.

## Branch-Modell

- Feature-Branches öffnen Pull Requests gegen `staging`.
- Nach erfolgreicher CI auf `staging` wird automatisch ein Draft-PR `staging -> main` erstellt.
- Nur PRs aus `staging` sind nach `main` erlaubt.
- Nach jedem Merge/Push auf `main` wird ein Sync-PR `main -> staging` erstellt, damit Release-Tags auf `staging` erreichbar bleiben.
- `main` bleibt für stabile Releases und erzeugt die self-contained Artefakte `release-linux-x64.zip` und `release-win-x64.zip`.
- `1.x` ist die Maintenance-Linie für den letzten .NET-10-Stand. Abzweigpunkt ist `bf108b7` (Promotion #231, letzter .NET-10-Stand von `main` vor der .NET-11-Migration; `v1.22.0` ist von dort erreichbar). Der Branch-Name folgt dem semantic-release-Range-Muster `1.x` und trägt den Versionsbereich implizit — Fixes bleiben innerhalb der `1.x`-Versionslinie (`fix:` → `v1.22.x`, `feat:` → `v1.23.0`, sobald die Range publizierbar ist — siehe unten; ein Major-Sprung verlässt die Range und wird dort nicht erzeugt).

Auf `1.x` läuft derselbe volle `release.yml`-Pfad wie auf `main` (Push-Trigger dort um `1.x` erweitert, `release.config.js` und `scripts/resolve-release-version.mjs` kennen den Branch, `pr-staging-ci.yml` deckt Fix-PRs gegen `1.x` ab). Die `1.x`-Kopie von `release.yml` enthält zusätzlich den Abschluss-Step „Clear Latest flag on maintenance release", der neu erzeugten Maintenance-Releases das GitHub-„Latest"-Flag entzieht (`make_latest=false`) — sonst würde ein zeitlich nach `v2.0.0` veröffentlichtes `v1.x`-Release `releases/latest` übernehmen und `v2.x`-Installationen sowie dem Updater ein Downgrade anbieten. Fixes fließen nicht nach `main`/`staging` zurück (kein Backport-Automatismus; `verify-pr-source.yml` lässt ohnehin nur `staging -> main` zu). Empfehlung an den Maintainer: `1.x` analog zu `main`/`staging` per Branch-Protection zu schützen.

Bis zum ersten `v2.0.0`-Release auf `main` ist die auf `1.x` publizierbare Range leer: semantic-release lehnt jede nächste Version oberhalb des höchsten `main`-Releases ab, und `resolve-release-version.mjs` behandelt genau diesen Leer-Range-Fall als „no-release" statt als Fehler. Releasierbare Commits (`fix:`, `feat:`) auf `1.x` werden daher vorerst **aufgeschoben** — ein Push endet grün, ohne ein Release zu erzeugen; das Maintenance-Release entsteht erst beim ersten `1.x`-Push, nachdem `v2.0.0` auf `main` erschienen ist und die Range dadurch geöffnet wurde.

## Pull-Request-Prüfung auf staging

Der Workflow `.github/workflows/pr-staging-ci.yml` startet für Pull Requests gegen `staging`, wenn ein PR erstellt, wieder geöffnet oder durch neue Commits aktualisiert wird.

Reine Back-Merge-PRs (`main -> staging`) erkennt der Job `detect-backmerge` und alle weiteren Checks werden übersprungen. Solange ein automatisierter Back-Merge-PR `main -> staging` offen ist, schlägt der Job `no pending backmerge` für reguläre PRs fehl — der Back-Merge wird immer zuerst gemergt, damit er nicht durch einen dazwischengemergten Feature-PR veraltet oder konfliktbehaftet wird.

Für alle anderen PRs fuehrt der Workflow auf `ubuntu-latest` mit .NET `11.0.x` diese Prüfungen aus:

- `dotnet restore Rezepte.sln`
- `dotnet build Rezepte.Web/Rezepte.Web.csproj --configuration Release --no-restore`
- `dotnet build Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-restore`
- `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface"` (blockierende Lane mit Coverage-Gate)
- `./scripts/Export-ImportContract.ps1 -OutputDirectory artifacts/contract-export`
- `dotnet format Rezepte.sln --verify-no-changes --no-restore`
- `dotnet list Rezepte.sln package --vulnerable --include-transitive`

Die umgebungssensitive Lane läuft getrennt im Job `browser tests`
(`continue-on-error: true`, best-effort): Build und Playwright-Installation für
`Rezepte.Tests.Browser`, `dotnet publish` von `Rezepte.Web`, danach
`dotnet test Rezepte.Tests.Browser` und `dotnet test Rezepte.Tests --filter "Category=OsInterface"`.
Nach einem Testfehlschlag retried `scripts/Retry-FlakyTests.ps1` genau einmal nur
die `Flaky`-markierten Fehlschläge; `scripts/Analyze-FlakyTestResults.ps1`
berichtet die Flake-Statistik immer (`if: always()`). TRX-, Trace- und
Applikationslog-Artefakte werden je Laufversuch hochgeladen. Details zur
Klassifizierung, dem Retry und der Quarantäne-Empfehlung stehen in
[Umgebungssensitive Tests](os-interface-tests.md).

Der Vulnerability-Scan ist im Job `static checks` ein blockierendes Gate.
Transitive NuGet-Pakete werden dabei mitgeprüft; ein gemeldetes verwundbares
Paket lässt den Pull-Request-Check fehlschlagen. Paketupdates müssen daher den
Scan für die gesamte Solution ohne Befunde hinterlassen.

Neue Commits in einem bestehenden Pull Request brechen veraltete PR-Läufe ab und starten die Prüfung für den aktuellen Stand neu.

Wenn gespeicherte ApiCompat-Referenzen unter `contract-baselines/import-contract/<semver>/` vorhanden sind, installiert der Workflow `Microsoft.DotNet.ApiCompat.Tool` und der Contract-Export muss gegen `Rezepte.Import.Abstractions.dll` und `Rezepte.Import.PluginSdk.dll` aus der ausgewählten Baseline bestehen. Ohne explizite `-ApiCompatBaselineVersion` verwendet das Skript die neueste gespeicherte SemVer-Baseline bis zur aktuellen Contract-Version; ohne passende gespeicherte Baseline wird der historische Vergleich protokolliert übersprungen.

Schlaegt dieser Schritt mit `CP0001`/`CP0002`-Meldungen fehl, weil eine PR die öffentliche API von `Rezepte.Import.Abstractions` oder `Rezepte.Import.PluginSdk` erweitert hat, ist das beabsichtigt: Der Vergleich läuft im `--strict-mode` und meldet auch additive Änderungen. Das Vorgehen zum Aufloesen (Versions-Bump, neue Baseline, betroffene Tests) ist im Abschnitt „Öffentliche API im Plugin-Vertrag ändern (Breaking-Change-Workflow)" in [Import-Plugins](import-plugins.md) beschrieben.

## Staging-Branch-CI

Der Workflow `.github/workflows/staging-ci.yml` startet für jeden Push auf `staging`. Er prüft zunaechst, ob der aktuelle Tree identisch zu `main` ist (reiner Back-Merge), und fuehrt in diesem Fall keine Checks aus. Andernfalls läuft dieselbe Build-/Test-/Format-/Contract-Validierung wie im PR-Workflow — inklusive des best-effort-Jobs `browser tests`, der bewusst nicht Teil des `version`-Gate-Needs ist.

Nach einem erfolgreichen Lauf startet `.github/workflows/staging-to-main-promotion.yml` und erstellt einen Draft-PR `staging -> main`, falls noch keiner existiert. Der eigentliche Merge in `main` erfordert weiterhin eine manuelle Freigabe.

## Quellenprüfung für main

Der Workflow `.github/workflows/verify-pr-source.yml` verhindert, dass Pull Requests von anderen Branches als `staging` nach `main` geöffnet werden. PRs aus `main` selbst (Rücksync) laufen gegen `staging` und werden durch `pr-staging-ci.yml` abgedeckt.

## Synchronisation staging mit main

Der Workflow `.github/workflows/sync-staging-with-main.yml` startet nach jedem Push auf `main` und erstellt einen PR `main -> staging`, falls `staging` hinter `main` zurückliegt. Dies hält die Release-Tags und History auf `staging` konsistent. Der Sync-PR sollte mit "Create a merge commit" gemergt werden.

## Required Status Checks und Auto-Merge

![Ablaufdiagramm der drei PR-Phasen (PR → staging, PR → main, PR Backmerge) mit ihren Checks; required sind verify-source, release gate und ci gate](../images/pr-pipeline-checks.svg)

Drei Status-Checks werden in der Branch Protection als *required* hinterlegt (Maintainer-Schritt, siehe unten) — alle anderen Checks laufen zwar, blockieren aber keinen Merge:

- **`main`:** `verify-source` (`.github/workflows/verify-pr-source.yml`) — prüft, dass der Kopf-Branch des PR `staging` ist — sowie `release gate` (Job `release-gate` in `staging-ci.yml`).
- **`staging`:** nur `ci gate` (Job `ci-gate` in `pr-staging-ci.yml`).

Der Eintrag ist ein Maintainer-Schritt in den Repository-Einstellungen (Settings → Branches → Branch protection rules); der einzutragende Kontextname ist der `name:`-Wert des Gate-Jobs. Er sollte erst erfolgen, nachdem die Gate-Jobs auf echten Läufen mindestens einmal Status gemeldet haben — GitHub listet required Check-Kontexte nur zuverlässig, wenn sie bereits gesehen wurden. Existiert zum Aktivierungszeitpunkt eine offene Promotion-PR, deren Head-SHA noch keinen `release gate`-Status trägt, bleibt der Kontext auf „Expected" und blockiert; Abhilfe ist ein erneuter `staging-ci`-Lauf auf diesem SHA (Push auf `staging` oder Workflow-Re-Run).

`release gate` läuft nicht im PR gegen `main` selbst — die automatisch erzeugte Promotion-PR (`staging-to-main-promotion.yml`) hat `staging` als Kopf-Branch, also denselben Commit-SHA, für den `staging-ci.yml` beim vorausgegangenen Push auf `staging` bereits gelaufen ist. GitHub ordnet Status-Checks dem SHA zu, nicht dem auslösenden Workflow-Lauf, daher erscheint `release gate` trotzdem auf der Promotion-PR.

`static checks`, `build & test`, `no pending backmerge`, `version` und `prerelease` sind bewusst **nicht** einzeln required: die Jobs hängen an `detect-backmerge` bzw. `version.outputs.changed` und werden für einen Backmerge-PR (`main` → `staging`) beziehungsweise einen Push ohne Versionserhöhung per `if:` übersprungen. Ein direkt auf einen dieser Jobs gerichteter required Check würde in diesen Fällen nie einen Status melden und den Merge (inklusive Auto-Merge) dauerhaft auf „Expected" blockieren.

`ci-gate` löst das, indem er `if: always()` setzt — das hebt das implizite `success()`-Gate von `needs:` auf; der Job läuft also immer, unabhängig davon, ob seine Vorgänger erfolgreich waren, fehlschlugen oder übersprungen wurden:

| Fall | `static checks`/`build & test`/`no pending backmerge` | `ci-gate` | Ergebnis |
|---|---|---|---|
| Feature-PR, alle drei grün | `success` | läuft | prüft Ergebnisse → alle `success` → **passt** |
| Feature-PR, einer schlägt fehl | `failure` | läuft | prüft Ergebnisse → nicht `success` → **exit 1** |
| Backmerge-PR | `skipped` | läuft | erkennt `is_backmerge == true` → **passt trivial** |

`browser tests` ist bewusst **nicht** Teil der `needs:` von `ci-gate` — der Job ist best-effort (`continue-on-error: true`, bis zu ~45 Minuten Laufzeit, siehe [Umgebungssensitive Tests](os-interface-tests.md)) und darf Auto-Merge nicht zusätzlich auf seine Laufzeit warten lassen. Ein roter `browser tests`-Check bleibt auf dem PR sichtbar, blockiert aber nicht.

`release-gate` (in `staging-ci.yml`) folgt demselben Prinzip, unterscheidet aber zusätzlich den Fall, dass `version`/`prerelease` nicht nur für Backmerge-Pushes übersprungen werden, sondern auch dann, wenn Semantic Release keine Versionserhöhung ermittelt (`version.outputs.changed != 'true'`, z. B. bei reinen `docs:`/`chore:`-Commits). Ein fehlendes Pre-Release ist in diesem Fall kein Fehler. Zusätzlich wird `version.result` explizit auf `success` geprüft — sonst würde ein fehlgeschlagener `version`-Job über das dann leere `changed`-Output als „nichts zu releasen" grün durchgehen:

| Fall | `static checks`/`build & test`/`version` | `version.changed` | `prerelease` | `release-gate` |
|---|---|---|---|---|
| Backmerge-Push | `skipped` | — | `skipped` | **passt trivial** |
| Push ohne release-relevante Commits | `success` | `false` | `skipped` | **passt** (nichts zu gaten) |
| Push mit release-relevanten Commits, Pre-Release gelingt | `success` | `true` | `success` | **passt** |
| Push mit fehlschlagendem Vorgänger (`static checks`, `build & test`, `version` oder — bei `changed == 'true'` — `prerelease` nicht `success`) | `failure`/`skipped` | beliebig | `failure`/`skipped` | **exit 1** |

Restrisiko: `cancel-in-progress: true` in den `concurrency`-Gruppen kann auch einen laufenden `staging-ci`- beziehungsweise PR-Lauf auf `cancelled` setzen, sodass der Push-SHA — und damit eine Promotion-PR — ohne `release gate`-Status bleibt beziehungsweise der required Check blockiert, bis der nächste Lauf (Push/PR-Update oder Workflow-Re-Run) einen neuen Status meldet. Schlägt `detect-backmerge` selbst fehl, bleibt `is_backmerge` leer, alle Downstream-Jobs werden `skipped` und die Gates werten `skipped != success` als Fehlschlag — fail-safe, kein stilles Durchwinken.

## Zeitgesteuerte Review-Workflows

Drei Workflows erzeugen zu festen Intervallen Review-Issues, deren Body mit einer `@softwarewerkstatt`-Erwähnung beginnt; die Erwähnung stößt die externe Analyse- und Bearbeitungsautomatik des Accounts an. Die Workflows führen die Reviews nicht selbst durch.

| Workflow | Zeitplan (UTC) | Typ-Label | Zweck |
|---|---|---|---|
| `.github/workflows/review-architecture-security.yml` | `'0 6 1 * *'` — monatlich am 1., 06:00 | `review-architecture-security` | Architektur- und Sicherheitsreview |
| `.github/workflows/review-nuget-packages.yml` | `'0 5 * * 2'` — wöchentlich dienstags, 05:00 | `review-nuget-check` | NuGet-Paketprüfung |
| `.github/workflows/review-compliance.yml` | `'0 7 1 1 *'` — jährlich am 1. Januar, 07:00 | `review-compliance` | Compliance- und Copyright-Review |

Alle drei Workflows nutzen die gemeinsame Composite Action `.github/actions/create-review-issue`, damit die Sequenz „Label sicherstellen → Duplikatprüfung → Issue erzeugen" nur einmal existiert. Der Ablauf pro Lauf:

- Das Typ-Label wird idempotent per `gh label create ... --force` angelegt (Muster der `automated-*`-Labels).
- `gh issue list --state open --label <Typ-Label>` prueft auf offene Issues desselben Review-Typs. Bei einem Treffer wird kein neues Issue angelegt; der Lauf endet erfolgreich mit einer protokollierten Nicht-Erstellung (Duplikatvermeidung). Erst wenn der Vorgänger geschlossen ist, erzeugt der nächste Zyklus ein neues Issue.
- Das erzeugte Issue trägt einen Titel mit Zyklus-Datum (`[Review] <Bezeichnung> – <Datum>`), das Typ-Label und als Body den jeweiligen Prüfauftrag mit `@softwarewerkstatt` als erster Zeile.

Die Stunden sind gestaffelt, weil am 1. Januar Monats- und Jahreslauf zusammenfallen; der wöchentliche Lauf liegt auf Dienstag, gestaffelt zum bestehenden wöchentlichen Vulnerability-Scan `.github/workflows/security-scan.yml` (montags 04:00 UTC, `schedule` + `workflow_dispatch`), der ebenfalls zeitgesteuert läuft und bisher der einzige Cron-Workflow war.

Alle drei Workflows bieten zusätzlich `workflow_dispatch` für manuelle Anläufe. Wichtig: `schedule`- und `workflow_dispatch`-Trigger wirken nur auf dem Default-Branch `main` — die Workflows werden erst nach der Promotion `staging -> main` aktiv; die Verifikation erfolgt danach per `workflow_dispatch`-Probelauf (erster Lauf erzeugt Label und Issue, ein sofortiger Zweitlauf protokolliert die Duplikatvermeidung).

## Release-Build

Der Workflow `.github/workflows/release.yml` startet bei jedem Push auf `main` sowie bei gepushten Tags im Muster `v*.*.*` — in der `1.x`-Kopie des Workflows zusätzlich bei Push auf `1.x` (siehe Abschnitt „Branch-Modell"). Da nur PRs aus `staging` nach `main` gelangen, entspricht ein Push auf `main` faktisch dem Merge des Promotion-PRs. `scripts/resolve-release-version.mjs` klassifiziert den Lauf anschließend als automatisches Release (Branch-Push), manuelles Release (Tag-Push) oder Asset-Reparatur.

Der Release-Job checkt den Merge-Commit aus, baut die Anwendung sowie beide Testprojekte und fuehrt die Tests aus. Die Composite Action `.github/actions/build-and-package` publisht `Rezepte.Web` anschließend self-contained für `net11.0` je einmal für `linux-x64` und `win-x64` (jeweils inklusive `plugins/`-Ausgabe mit je einem `plugin-manifest.json` pro Plugin-Verzeichnis sowie `release-metadata.json`) und erstellt daraus die Artefakte `release-linux-x64.zip` und `release-win-x64.zip` sowie das `update.json`-Update-Manifest mit SHA-256-, Größen- und Asset-URL-Angaben. Zusätzlich erzeugt `scripts/Export-ImportContract.ps1` ein separates Import-Contract-ZIP mit `contract-export.json`, Dateihashes, ZIP-SHA-256-Metadaten und ApiCompat-Baseline-DLLs. Release-ZIPs, `update.json` und Contract-ZIP werden als getrennte GitHub-Actions-Artefakte hochgeladen.

Vor den Browser-Tests installiert der Release-Workflow die Playwright-Abhängigkeiten für Chromium über das beim Build von `Rezepte.Tests.Browser` erzeugte `playwright.ps1`-Skript. Ausserdem wird `Rezepte.Web` vorab ohne runtime-spezifisches Ausgabeziel veröffentlicht, damit die Browser-Testfixture den erwarteten Publish-Output findet.

Die Release-Tests werden projektweise gestartet:

- `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build`
- `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build`

Der Release-Workflow übergibt keine gebauten Testassemblies als freie Argumente an den Testrunner. Dadurch bleibt der Testaufruf mit dem .NET-11-Testrunner kompatibel und `Rezepte.Tests.Browser.dll` wird nicht als ungültiges Kommandozeilenargument interpretiert.

Das Contract-ZIP ist für externe Import-Plugin-Repositories credential-frei abrufbar, sobald es als Release-Asset veröffentlicht wurde. Die Release-Notizen nennen `contractVersion`, `sourceCommit`, ZIP-SHA-256, den Contract-Assetnamen und die konkrete URL `https://github.com/<owner>/<repo>/releases/download/<tag>/rezepte-import-contract-<contractVersion>.zip`. Dieselbe URL wird in der als Release-Asset veröffentlichten `contract-export.metadata.json` als `artifactUrl` ergaenzt. Actions-Artefakte aus nicht taggenden Merges bleiben CI-Artefakte und sind nicht der dokumentierte credential-freie Plugin-Importpfad. Ein normaler Plugin-Build laedt diesen Stand nicht automatisch herunter; Updates werden im Plugin-Repository manuell mit konkreter Artefakt-URL und erwartetem ZIP-SHA-256 ausgefuehrt.

## Versionierung

Die Versionierung basiert auf Git-Tags im Format `vMAJOR.MINOR.PATCH`.

- Wenn noch kein passender Tag existiert, wird `1.0.0` verwendet.
- `feat:` erhoeht die Minor-Version.
- `fix:` erhoeht die Patch-Version.
- `type!:` oder `BREAKING CHANGE:` erhoeht die Major-Version.
- Andere Commit-Typen erzeugen keinen neuen SemVer-Tag.

Bei einer neuen SemVer-Version erstellt der Workflow zusätzlich einen GitHub Release mit `release-linux-x64.zip`, `release-win-x64.zip`, `update.json`, dem Import-Contract-ZIP und `contract-export.metadata.json` als Assets. Für nicht SemVer-relevante Merges werden trotzdem Actions-Artefakte mit Version und Merge-Commit im Namen abgelegt.

## GitHub Pages

Der Workflow `.github/workflows/pages.yml` baut die statische Präsentationsseite (Quellen unter `site/`, assembliert durch `scripts/Build-Site.ps1` nach `artifacts/pages`) und liefert sie über GitHub Pages unter `https://martin-stromberg.github.io/Rezepte/` aus.

| Trigger | Verhalten |
|---|---|
| `pull_request` -> `staging`/`main` | Job `build` (Assemblieren + `check-site.mjs`-Validierung + `upload-pages-artifact`). Kein Deploy – PRs deployen nie. |
| `push` -> `main` | `build` + `deploy` (deckungsgleich mit `release.yml`; die Seite folgt dem Release-Stand). |
| `workflow_dispatch` | Manuelles Re-Deploy auf `main`, u. a. als Recovery nach der Pages-Aktivierung. |

Ein `paths`-Filter auf `site/**`, `Docs/screenshots/**`, `Rezepte.Web/wwwroot/icons/**`, die beiden Skripte und die Workflow-Datei verhindert Laeufe bei seitenfremden Aenderungen.

Permissions sind gestaffelt: Top-Level `contents: read`; nur der `deploy`-Job deklariert `contents: read`, `pages: write` und `id-token: write` und läuft im Environment `github-pages`. `actions/configure-pages` wird bewusst nicht verwendet – die Action bräuchte die `pages`-Permission bereits im Build-Job und würde in PR-Läufen mit 403 scheitern, solange Pages nicht aktiviert ist.

**Einmalige Voraussetzung (Maintainer-Schritt):** In den Repository-Einstellungen muss unter Settings -> Pages -> Build and deployment die Source auf "GitHub Actions" stehen. War das beim ersten Lauf auf `main` noch nicht geschehen, schlägt `deploy-pages` mit "Pages site not found" fehl; Recovery = Settings-Schritt nachholen und den Workflow per `workflow_dispatch` erneut starten. Details und Pflegeprozess: [GitHub Page](../github-pages.md).
