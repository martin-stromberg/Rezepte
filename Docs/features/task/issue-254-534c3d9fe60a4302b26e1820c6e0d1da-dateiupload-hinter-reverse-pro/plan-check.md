# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Typischer Foto-Upload für den Import/die Neuanlage funktioniert unter `/rezepte` hinter dem dokumentierten Reverse-Proxy-Setup | Primärer In-Process-Start nach diagnostischer Track-Entscheidung; Diagnose mit produktionsgleichem lokalem Caddy-Setup; Real-Kestrel-/Browser-Nachweis mit `PathBase=/rezepte` und credential-freier Foto-Plugin-Prüfkette | E2E `ImportFileUploadPathBaseTests.FileUploadImport_WithPathBase_CreatesRecipeFromPhoto` plus dokumentierte manuelle Verifikation hinter echtem Caddy | Abgedeckt |
| Derselbe Ablauf funktioniert weiterhin ohne `PathBase` an der Domain-Wurzel | Dieselbe Importstrecke wird ohne `PathBase` mit eigener Fixture und App-Konfiguration abgesichert | E2E `ImportFileUploadTests.FileUploadImport_WithoutPathBase_CreatesRecipeFromPhoto`; Integrationstests ohne Präfix | Abgedeckt |
| Beide Start-Varianten — ohne und mit Kochbuch-Kontext — gehören zur Verarbeitungseinheit | Controller-Endpunkte bleiben für beide Varianten bestehen; Dialog erhält den Kochbuchkontext über den vorhandenen `Show(Id)`-Fluss; Service prüft Kochbuchbesitz | Integrationstests beider Endpunkte mit und ohne `PathBase`; E2E `FileUploadImport_InCookbookContext_ShowsRecipeInTargetCookbook` bis zum sichtbaren Rezept im Zielkochbuch | Abgedeckt |
| Fachliche oder technische Ablehnungen werden als auswertbare API-Antwort mit Statuscode und aussagekräftigem Antwortbody bzw. in Logs sichtbar — nicht nur als `Connection reset by peer` | API-Vertrag der `start-file`-Endpunkte bleibt unverändert; `InvalidModelStateResponseFactory`, erweiterte Request- und Controller-Logs sowie verbesserte clientseitige Fehlerauswertung; UI-Fehlerbilder für Service-Ergebnisse | Integrationstests für fehlende/leere Datei und malformierten Multipart-Body; E2E-Fehlerfall mit nicht verarbeitbarer Datei; manuelle Verifikation mit Log-Ausschnitt | Abgedeckt |
| Die Ursache der frühen HTTP-`400`-Antwort ist identifiziert und dokumentiert | Verbindlicher Diagnose-vor-Fix-Ablauf: erweiterte Logs, Reproduktionstests gegen unveränderten Code, `curl` direkt gegen Kestrel und hinter lokalem Caddy mit kleiner und mehrere MB großer PNG, anschließende dokumentierte Track-Entscheidung | Dokumentierter Verifikationsbericht im Issue/Plan als Akzeptanzszenario 6 | Abgedeckt |
| Nachvollziehbarer Regressionsschutz oder dokumentierte manuelle Verifikation für beide Betriebsarten | Automatisierte Integrations- und Browser-E2E-Tests für beide Betriebsarten; zusätzlich manuelle Caddy-Verifikation und Checkliste in `Docs/install.md` | E2E Happy Paths mit/ohne `PathBase`, Kochbuch-Kontext-E2E, API-Integrationstests beider Betriebsarten, manuelle Verifikationscheckliste | Abgedeckt |
| Scope-Ausschlüsse: kein Rezeptbild-Upload, keine proxy-seitige Primärlösung, keine reine Symptomglättung, keine unbegründete Architekturänderung | Alle sechs Ausschlüsse sind mit Begründung und Status `bestätigt` geführt; der In-Process-Track ist ausdrücklich von der Diagnose abhängig und besitzt einen In-Pipeline-Fallback | Scope-/Designentscheidungen, Umsetzungsreihenfolge Schritte 3 und 8 | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine — Status `Plan vollständig`.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Login über `/rezepte` → Create-Recipe-Dialog öffnen → `photo-import-test.png` wählen → Import und Plugin-Verarbeitung → sichtbares Rezept | `ImportFileUploadPathBaseTests.FileUploadImport_WithPathBase_CreatesRecipeFromPhoto` mit `PathBaseImportAppFixture` | Abgedeckt |
| Login an der Domain-Wurzel → denselben Foto-Import bis zum sichtbaren Rezept ausführen | `ImportFileUploadTests.FileUploadImport_WithoutPathBase_CreatesRecipeFromPhoto` mit `ImportPhotoAppFixture` | Abgedeckt |
| Kochbuch öffnen → Dialog im Kochbuchkontext starten → Foto importieren → Rezept im Zielkochbuch sehen | `ImportFileUploadPathBaseTests.FileUploadImport_InCookbookContext_ShowsRecipeInTargetCookbook` inklusive `CookbookSeedHelper` | Abgedeckt |
| Upload einer fachlich nicht verarbeitbaren Datei → verständliche sichtbare Fehlermeldung statt transportnahem Abbruch als einziger Information | E2E-Fehlerfall in `ImportFileUploadPathBaseTests` | Abgedeckt |
| Sehr kleine gültige PNG als Größen-Edge-Case desselben Benutzerflusses | E2E Edge Case mit `CreateSmallPhotoPng` in `ImportFileUploadPathBaseTests` | Abgedeckt |
| Blockade bei authentifiziertem Circuit ohne auflösbaren `NameIdentifier`-Claim | Kein Browser-E2E als primärer Nachweis, weil dieser interne Authentication-State im realen Browserlauf nicht kontrolliert herstellbar ist; verbindlicher bUnit-Dialogtest `CreateRecipeDialogTests.OnFileChange_ShouldShowLoginError_WhenUserIdMissing` | Nicht erforderlich mit Begründung |
| Geometrische Assertions für Dialog-/Overlay-Grenzen | Kein neuer Dialog und keine Layout-/Geometrieänderung; der Eingriff betrifft ausschließlich die Verarbeitungslogik des bestehenden Dialogs | Nicht erforderlich mit Begründung |

## Fehlende oder unvollständige Planbestandteile

Keine — Status `Plan vollständig`.

## Hinweise

- Die automatisierten Browser-E2E-Tests bildeten bewusst echten Browser- und Kestrel-Betrieb mit `PathBase` ab, aber keinen Reverse-Proxy; der produktive Caddy-Pfad ist zusätzlich über die geplante manuelle Verifikation mit produktionsgleicher `Caddyfile` abgedeckt.
- Die Querschnittsliste wurde stichprobenartig und vollständig maschinell abgeglichen: Alle 177 gelisteten Fundstellenzeilen aus `inventory/querschnitt.md` erscheinen im Plan mit Entscheidung und Begründung; es gibt keine fehlenden oder zusätzlichen Fundstellen.
- Die verbindliche Reihenfolge „Diagnose vor Fix" muss bei der Umsetzung eingehalten werden. Bei widerlegender Diagnose ist der im Plan vorgesehene Fallback-Schritt 8 inklusive Plan-Update auszuführen.
