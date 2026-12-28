# Lizenzprüfung der Abhängigkeiten

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Projektlizenz und Vertriebsmodell

- Projektlizenz: MIT (Quelle: `LICENSE`, zusätzlich bestätigt durch `README.md`-Badge und `<PackageLicenseExpression>`-übliche Angabe in den `.csproj`-Dateien, die keine abweichende Lizenz setzen)
- Vertriebsmodell: Weitergabe / Open-Source-Release (Quelle: `README.md` — öffentliches GitHub-Repository `github.com/martin-stromberg/Rezepte`, GitHub Page mit Download-Links, self-contained Release-Artefakte über `release.yml`/`install.md`; keine SaaS-/Netzwerkdienst-Betriebsform erkennbar, keine Hinweise auf kommerziellen Vertrieb oder Lizenzverkauf). Kein Netzwerkdienst-Betrieb durch das Projekt selbst, daher AGPL-Fallstricke nicht einschlägig.

Dies ist der zweite Durchlauf der Lizenzprüfung für Issue #287. Seit Iteration 1 (siehe `license-check.1.md`) sind 5 weitere Commits hinzugekommen (Code-Review-Fixes, Kalender-/Demo-Seeding-Fix, Dokumentation). Projektlizenz und Vertriebsmodell sind unverändert gegenüber Iteration 1.

## Diff-Prüfung (Basis: `origin/staging`)

`git diff --name-only --diff-filter=AM $(git merge-base HEAD origin/staging) -- "**/*.csproj" "**/package.json" "**/package-lock.json" "**/packages.config" "**/Directory.Packages.props"` (Merge-Base weiterhin `956353d`, unverändert seit Iteration 1) liefert genau einen Treffer: `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj`.

Der konkrete Diff dieser Datei gegenüber dem Merge-Base enthält ausschließlich eine zusätzliche `<Compile Include>`-Verlinkung auf `../Rezepte.Tests/TestHelpers/CustomDestinationsProfileMatcher.cs` (verlinkte Quelldatei für den in Iteration 2 gehärteten Guard-Test, siehe Commit `238a109`). Es wurde **keine** `<PackageReference>` hinzugefügt, entfernt oder in der Version geändert. `package.json`/`package-lock.json` sind im gesamten Branch unverändert (kein Treffer im Diff-Befehl). Damit bleibt die Abhängigkeitsliste aus Iteration 1 vollständig und unverändert gültig; es gibt keine neuen oder versionsgeänderten Pakete, die gesondert zu prüfen wären.

## Abhängigkeiten

Da seit Iteration 1 keine Paketreferenz hinzugekommen, entfernt oder versionsgeändert wurde, wird die vollständige, bereits in Iteration 1 erhobene und geprüfte Abhängigkeitsliste unverändert übernommen (Ermittlung dort über `dotnet list Rezepte.sln package --include-transitive` für alle 11 `.csproj`-Projekte sowie `npm view <paket> license` für die 5 npm-`devDependencies`). Die vollständige Tabelle mit allen direkten und transitiven NuGet-Paketen, npm-`devDependencies` und vendorisierten Frontend-Assets ist in `license-check.1.md` dokumentiert und wird hier nicht erneut abgeschrieben, um Divergenz zwischen zwei Ständen derselben, unveränderten Liste zu vermeiden. Alle dort gelisteten Pakete sind weiterhin „Neu/geändert in diesem Branch" = **Nein** und weiterhin **Unauffällig**.

Einzige Änderung seit Iteration 1: eine zusätzliche projektinterne Quelldatei (`CustomDestinationsProfileMatcher.cs`) wird per `<Compile Include>` in `Rezepte.Tests.Browser` eingebunden — keine Drittanbieter-Abhängigkeit, daher keine Lizenzprüfung erforderlich.

## Unstimmigkeiten

Keine. (Unverändert gegenüber Iteration 1: `FluentAssertions` und `QuestPDF` sind formal source-available/proprietär lizenziert, aber nach den jeweiligen Lizenztexten für dieses Projekt — öffentliches, MIT-lizenziertes Open-Source-Projekt ohne erkennbaren kommerziellen Vertrieb — kostenlos nutzbar; Begründung siehe `license-check.1.md`. Beide Einstufungen beruhen auf Selbstzertifizierung gegenüber dem jeweiligen Lizenzgeber und sollten neu bewertet werden, falls sich Rechtsform, Umsatzmodell oder Open-Source-Status des Projekts ändern.)

## Einschränkungen der Prüfung

- Wie in Iteration 1: Transitive npm-Abhängigkeiten wurden **nicht** geprüft, da `node_modules` in dieser Umgebung nicht installiert ist; betrifft ausschließlich Build-/Release-Tooling (`semantic-release` und Plugins), nicht die ausgelieferte Anwendung.
- Diese Iteration hat sich auf den Nachweis beschränkt, dass seit Iteration 1 keine Paketreferenz hinzukam, entfernt oder versionsgeändert wurde (vollständiger Diff gegen den unveränderten Merge-Base `956353d`); eine vollständige Neuerhebung aller Lizenzmetadaten war daher nicht erforderlich und wurde nicht wiederholt.
- Keine rechtliche Prüfung durch eine Juristin/einen Juristen; reine technische Sichtung der Lizenzmetadaten.
