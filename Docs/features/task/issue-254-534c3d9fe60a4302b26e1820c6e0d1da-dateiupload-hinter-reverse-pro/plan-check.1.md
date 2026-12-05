# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Ein typischer Foto-Upload für den Import/die Neuanlage eines Rezepts funktioniert unter `/rezepte` hinter dem dokumentierten Reverse-Proxy-Setup | In-Process-Umstellung des Import-Starts ist als primärer, diagnostisch abgesicherter Track beschrieben; die Verarbeitung des bestehenden Dialogs wird vollständig beschrieben | E2E-Happy-Path mit `PathBase` ist geplant, verwendet aber ausdrücklich ein Backup-ZIP statt einer typischen Foto-/Bilddatei; auch die manuelle Verifikation ist nur generisch als „Upload-Import" beschrieben | Lücke |
| Derselbe Ablauf funktioniert weiterhin ohne `PathBase` an der Domain-Wurzel | Dieselbe In-Process-Verarbeitung gilt unabhängig vom Pfad-Präfix; keine `PathBase`- oder Pipeline-Änderung geplant | E2E-Happy-Path ohne `PathBase` ist geplant, aber ebenfalls nur mit Backup-ZIP und ohne konkrete Foto-/Bilddatei-Verifikation | Lücke |
| Fachliche oder technische Ablehnungen werden als auswertbare API-Antwort mit Statuscode und aussagekräftigem Antwortbody bzw. in Logs sichtbar — nicht nur als `Connection reset by peer` | API-Vertrag bleibt erhalten; `InvalidModelStateResponseFactory`, erweiterte Request-/Controller-Logs und verbesserte Dialog-Fehleranzeige sind geplant | Integrationstests für fehlende/leere Datei und malformierten Multipart-Body sowie E2E-Fehlerfall mit nicht verarbeitbarer Datei sind konkret geplant | Abgedeckt |
| Die Ursache der frühen HTTP-`400`-Antwort ist identifiziert und dokumentiert | Verbindlicher Diagnoseablauf vor dem Fix mit erweitertem Logging, automatisierten Reproduktionstests, direkter Kestrel-/Caddy-`curl`-Reproduktion und dokumentierter Track-Entscheidung | Reproduktionstests und dokumentierter Verifikationsbericht im Issue/Plan sind vorgesehen | Abgedeckt |
| Regressionsschutz oder dokumentierte manuelle Verifikation existiert für beide Betriebsarten | Regressionstests in beiden Betriebsarten und zusätzliche manuelle Verifikation hinter echtem Caddy sind vorgesehen | Integrations- und E2E-Tests mit und ohne `PathBase` plus manuelle Caddy-Verifikation sind benannt | Abgedeckt |
| Beide Start-Varianten — ohne und mit Kochbuch-Kontext — gehören zur Verarbeitungseinheit | Service, Controller und Validierung berücksichtigen `targetCookbookId`; API-Integrationstests decken die Kochbuch-Variante ab | Für den interaktiven Dialogfluss aus einem Kochbuch-Kontext fehlt ein konkreter E2E-Test; die vorhandenen Nachweise testen nur die API-Variante bzw. Service-Details | Lücke |
| Fehlende Objekte: Die Import-Session wird durch den Upload selbst erzeugt; `PathBase` wird wiederverwendet | Scope-Klärung und Akzeptanzszenarien nennen ausdrücklich, dass keine Import-Session vorab existiert und `PathBase` Betriebsvoraussetzung ist | Ausgangszustand im Happy-Path-E2E ist beschrieben | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] Konkreter Nachweis des Akzeptanzkriteriums „typischer Foto-Upload": Mindestens einer der beiden Happy-Path-Nachweise (E2E oder verbindlich beschriebene manuelle Verifikation) muss eine typische Foto-/Bilddatei und das erwartete importierte Rezept benennen oder nachvollziehbar festlegen, welche gleichwertige Bilddatei-/Plugin-Prüfkette den Foto-Import ohne externe API-Abhängigkeit abdeckt. Das aktuell geplante Backup-ZIP prüft zwar Multipart-/Import-Infrastruktur, aber nicht den benannten Foto-Importfall.
- [ ] Konkreter E2E-Test für die Kochbuch-Kontext-Variante des interaktiven Uploads: Setup mit vorhandenem eigenem Kochbuch, Öffnen/Starten des Create-Recipe-Dialogs in diesem Kontext, Dateiimport und sichtbares Ergebnis im Zielkochbuch. Unit-/Integrationstests der API-Variante reichen für diesen Benutzerfluss nicht aus.
- [ ] Konkreter automatisierter Test für die sichtbare Blockade bei fehlender/nicht auflösbarer Benutzer-ID im Dialog. Der Plan nennt hier nur „Service-Test + manuelle Prüfung; ggf. Komponententest", ohne einen verbindlichen Test in der Tests-Tabelle; zudem liegt die Benutzer-ID-Auflösung im Dialog und nicht im Service.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Happy Path mit `PathBase`: Login → Create-Recipe-Dialog → Datei wählen → Import → sichtbares Rezept | `Rezepte.Tests.Browser.ImportFileUploadPathBaseTests` mit Backup-ZIP und Padding | Lücke, weil keine typische Foto-/Bilddatei oder gleichwertig begründete Foto-Import-Prüfkette vorgesehen ist |
| Happy Path ohne `PathBase` an der Domain-Wurzel | `Rezepte.Tests.Browser.ImportFileUploadTests` mit demselben Ablauf | Lücke, weil keine typische Foto-/Bilddatei oder gleichwertig begründete Foto-Import-Prüfkette vorgesehen ist |
| Import-Upload im Kochbuch-Kontext (`api/cookbooks/{cookbookId}/import-session/start-file` bzw. entsprechender In-Process-Dialogaufruf) | Kein konkreter UI-E2E-Test benannt | Lücke |
| Fachliche Ablehnung einer nicht verarbeitbaren Datei mit verständlicher UI-Meldung | E2E-Fehlerfall in `ImportFileUploadPathBaseTests` | Abgedeckt |
| Sehr kleine Datei als Größen-Edge-Case | Als empfohlener E2E-Test in `ImportFileUploadPathBaseTests` genannt | Abgedeckt |
| Fehlende/nicht auflösbare Benutzer-ID beim Import-Start | Kein verbindlicher konkreter Test benannt | Lücke |
| Geometrische Assertions für Dialoge/Overlays | Nicht erforderlich, da kein neuer Dialog/kein neues Overlay und keine Layoutstruktur geändert wird; diese Begründung ist im Plan enthalten | Nicht erforderlich mit Begründung |

## Fehlende oder unvollständige Planbestandteile

- [ ] Querschnittsentscheidung korrigieren/präzisieren: `Rezepte.Web/Components/Settings/BackupRestore.razor:323` wird in der Querschnittsliste als „kleiner JSON-/GET-Self-Call ohne Multipart-Body" begründet, obwohl die Bestandsaufnahme diese Stelle ausdrücklich als zweiten serverseitigen Multipart-Self-Call identifiziert. Die Entscheidung „bewusst unverändert" kann bestehen bleiben, benötigt aber eine sachlich richtige Begründung (z. B. Verweis auf Scope-Ausschluss 6: technisch ähnlicher Multipart-Restore, aber nicht Gegenstand der Meldung).

## Hinweise

- Die `Scope-Klärung` ist vollständig gefüllt; alle Scope-Ausschlüsse besitzen Begründung und Status.
- Der Abschnitt `Akzeptanzszenarien` enthält vollständige Happy Paths vom Nutzer-Auslöser bis zur sichtbaren Wirkung und benennt fehlende Ausgangsobjekte.
- Die Querschnittsliste ist mengenmäßig vollständig: Alle 172 eindeutigen tabellarischen Fundstellen aus `inventory/querschnitt.md` erscheinen auch im Plan. Die oben genannte Lücke betrifft die Richtigkeit einer einzelnen Begründung, nicht das Fehlen der Fundstelle.
- Die bedingte Track-Struktur (Diagnose vor In-Process-Fix bzw. In-Pipeline-Fallback) ist mit der vorgegebenen Reihenfolge „Diagnose vor Fix" vereinbar.
- Für den URL-Import und die unveränderten Status-/Confirm-Self-Calls sind Seiteneffekte benannt. Eine explizite Regressionssicherung des URL-Imports ist nicht verbindlich geplant, kann bei der Nachplanung als zusätzliche Absicherung erwogen werden, wurde aber wegen des Scope-Ausschlusses nicht als eigene Lücke gezählt.
