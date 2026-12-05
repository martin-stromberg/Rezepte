# Übersetzte Anforderung: Dateiupload hinter Reverse-Proxy mit Unterordnern (Issue #254)

## Fachliche Zusammenfassung

Beim Betrieb der Anwendung hinter einem pfadbasierten Reverse-Proxy (Pfad-Präfix `/rezepte`, in der Anwendung als `PathBase` konfiguriert) schlägt der dateibasierte Rezeptimport über den Endpunkt `POST api/cookbooks/import-session/start-file` fehl. Der Server beendet den Request nach ca. 36 ms mit HTTP `400`, während der serverseitige Blazor-`HttpClient` den Multipart-Requestbody noch schreibt; clientseitig sichtbar wird nur die transportnahe `HttpRequestException: Error while copying content to a stream` / `Connection reset by peer`. Zu beheben ist die Ursache der frühen `400`-Ablehnung, sodass der Import-Upload hinter dem dokumentierten Reverse-Proxy-Setup genauso funktioniert wie an der Domain-Wurzel — ohne Regression für den Betrieb ohne Pfad-Präfix.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein Import-Upload, d. h. der Upload einer einzelnen Foto-/Importdatei im Ablauf „neues Rezept anlegen" über `CreateRecipeDialog.razor` an den Endpunkt `api/cookbooks/import-session/start-file` (sowie die Variante mit Kochbuch-Kontext `api/cookbooks/{cookbookId}/import-session/start-file`). Nicht zum Scope gehört der normale Rezeptbild-Upload (`api/recipes/{id}/image`).
- **Auslösende Ereignisse:** Nutzeraktion im Browser: Auswahl einer Datei im Create-Recipe-Dialog und Start des dateibasierten Imports. Technisch: Der Browser überträgt die Datei an den Blazor-Server; der serverseitige `HttpClient` sendet sie erneut als `MultipartFormDataContent` über die öffentliche URL (Reverse-Proxy inklusive Pfad-Präfix) an die eigene API (Self-Call).
- **Erwartete Wirkung:**
  - Ein typischer Foto-Upload für den Import/die Neuanlage eines Rezepts funktioniert unter `/rezepte` hinter dem dokumentierten Reverse-Proxy-Setup.
  - Derselbe Ablauf funktioniert weiterhin ohne `PathBase` an der Domain-Wurzel.
  - Fachliche oder technische Ablehnungen des Uploads werden als auswertbare API-Antwort mit Statuscode und aussagekräftigem Antwortbody sichtbar (für Client/UI oder Logs) — nicht allein als `Connection reset by peer`-Exception.
  - Die Ursache der frühen HTTP-`400`-Antwort ist identifiziert und dokumentiert.
  - Es existiert ein nachvollziehbarer Regressionsschutz oder zumindest eine dokumentierte manuelle Verifikation für beide Betriebsarten.
- **Umgang mit fehlenden Objekten:** Die Import-Session wird durch den Upload selbst erzeugt (`import-session/start-file`); es ist kein vorbestehendes Objekt erforderlich. Die `PathBase`-Konfiguration ist Betriebsvoraussetzung und wird wiederverwendet, nicht neu erzeugt.
- **Scope-Ausschlüsse:**
  - Keine Behandlung des normalen Rezeptbild-Uploads (`api/recipes/{id}/image`) — der Stacktrace betrifft ausschließlich den Import-Upload.
  - Keine Anpassung der Reverse-Proxy-Konfiguration als primäre Lösung: Produktiv ist Caddy `v2.11.9` mit `handle /rezepte* { reverse_proxy localhost:5004 }` im Einsatz (kein `handle_path`, kein proxy-seitiges Stripping — entspricht der dokumentierten Erwartungskonfiguration), und es sind **keine** Request-Size- oder Timeout-Directives gesetzt. Ein proxy-seitiges Größen-/Timeout-Limit als Ursache ist damit unwahrscheinlich.
  - Keine reine Symptomglättung (bloßes Abfangen der `HttpRequestException`), solange die frühe `400`-Ablehnung unverändert besteht.
  - Architekturänderungen (z. B. in-process-Ausführung der Importlogik statt Self-Call über die öffentliche URL) sind kein Selbstzweck und nur nach Diagnose begründet.

## Betroffene Klassen und Komponenten

Voraussichtlich betroffene oder zu prüfende Artefakte:

- **UI / Aufrufstrecke:**
  - `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor` — liest Datei vollständig in einen `MemoryStream`, baut `MultipartFormDataContent`, sendet per `Api.Http.PostAsync()` an `api/cookbooks/import-session/start-file`; Fehlerbehandlung, die den `400`-Antwortbody verlieren kann.
  - `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` — setzt die `BaseAddress` des serverseitigen API-`HttpClient` auf `NavigationManager.BaseUri` (Self-Call über öffentliche URL).
  - `Rezepte.Web/Services/AntiForgeryHandler.cs` — Delegating Handler in der HttpClient-Pipeline (im Stacktrace sichtbar).
- **API / Server:**
  - `Rezepte.Web/Controllers/CookbooksController.cs` — Endpunkt `POST api/cookbooks/import-session/start-file` mit `[FromForm(Name = "file")] IFormFile? file`; antwortet bei fehlender/leerer Datei selbst mit `400` (Model-Binding-/Validierungsverhalten rund um das Formfeld `file` ist Hauptverdacht).
  - `Rezepte.Web/Program.cs` — `UsePathBase()`-Registrierung und Middleware-Reihenfolge.
  - `Rezepte.Web/Middleware/RequestLoggingMiddleware.cs` — Request-/Response-Logging; ggf. zu erweitern um Antwortbody-/Model-State-Diagnose.
- **Tests:** Regressionstest oder dokumentierte manuelle Verifikation für beide Betriebsarten (`PathBase` gesetzt / nicht gesetzt); ggf. Integrationstest des Import-Upload-Endpunkts mit Multipart-Body.
- Keine neuen Datenmodellklassen, Interfaces oder Enums sind aus der Anforderung ableitbar (Annahme: reine Fehlerbehebung plus Diagnose-/Fehlerbehandlungsverbesserung).

## Implementierungsansatz

Aus der Anforderung ableitbare Schritte (Reihenfolge verbindlich: Diagnose vor Fix):

1. **Reproduzierbare Diagnose:** Upload mit kleiner und großer Testdatei reproduzieren; erweitertes Logging für Model Binding, Content-Type, Content-Length, Model-State und vollständigen `400`-Antwortbody. Eingrenzen, ob die `400`-Antwort vom Controller selbst, vom Model Binding, von einer Pipeline-Komponente oder doch von einer Infrastrukturkomponente stammt.
2. **Fehlerbehandlung/Diagnosierbarkeit verbessern:** Client- und UI-seitig den `400`-Antwortbody erfassen und anzeigen bzw. loggen, bevor transportnahe Exceptions das Fehlerbild dominieren; serverseitig aussagekräftige Ablehnungsdetails loggen.
3. **Gezielte Behebung der identifizierten Ursache** der frühen Ablehnung (abhängig vom Diagnoseergebnis — z. B. Multipart-/Form-Binding-Konfiguration, Request-Limits in Kestrel/ASP.NET, Self-Call-Besonderheiten).
4. **Regressionsschutz:** Test oder dokumentierte manuelle Verifikation für beide Betriebsarten (mit und ohne `PathBase`); Bezug zu den abgeschlossenen Reverse-Proxy-/PathBase-Issues #198, #206, #209 und #214 berücksichtigen (#254 ist keine Wiederholung der root-absoluten URL-Problematik aus #209).

Relevante Erweiterungspunkte: Middleware-Pipeline in `Program.cs` (Reihenfolge von `UsePathBase()`, Logging, Routing), `MultipartFormDataContent`-Serialisierung im `HttpClient`, Form-Options/Request-Size-Limits von ASP.NET Core. Abhängigkeit zu bestehender Konvention: `PathBase` wird von der Anwendung selbst entfernt (`UsePathBase()`), der Proxy reicht den vollen Pfad unverändert weiter — das ist durch den neuesten Issue-Kommentar für das Produktivsetup bestätigt.

## Konfiguration

Kein neuer Konfigurationsbedarf aus der Anforderung ableitbar. Bestehende relevante Konfiguration: Anwendungseinstellung `PathBase`. Falls die Diagnose Request-Size-/Timeout-Limits als Ursache ergibt, wären ggf. serverseitige Limits (Kestrel/`FormOptions`) anzupassen — das ist abhängig vom Diagnoseergebnis und derzeit eine Annahme.

## Offene Fragen

Die folgenden Punkte sind trotz des neuesten Kommentars weiterhin unbeantwortet, da sie Reproduktion oder Melderangaben erfordern (vom Melder bewusst nicht beantwortet):

- Welche Anwendungsversion bzw. welcher Commit/Build war betroffen?
- Wie groß ist die hochgeladene Datei, welcher Dateityp und welcher Dateiname werden verwendet?
- Tritt der Fehler auch mit einer sehr kleinen Testdatei auf?
- Tritt der Fehler nur ohne Kochbuch-Kontext (`api/cookbooks/import-session/start-file`) oder auch bei `api/cookbooks/{cookbookId}/import-session/start-file` auf?
- Funktioniert derselbe Upload ohne Pfad-Präfix bzw. direkt gegen die Anwendung am Loopback-Port (`localhost:5004`)?
- Welchen vollständigen Antwortbody liefert die HTTP-`400`-Antwort (Proxy-Trace, erweitertes Server-Logging, reproduzierbarer `curl`-/Test-Request)?
- Gibt es weitere Server- oder Proxy-Logeinträge zu Content-Type, Content-Length, Model-State, Request-Limits oder abgebrochenen Uploads?
- Tritt der Fehler reproduzierbar bei jedem Upload oder nur bei bestimmten Dateien, Browsern oder Netzwerkpfaden auf?

Zusätzlich intern zu klären:

- Ist die Ursache reproduzierbar, ohne dass weitere Melderangaben nötig sind (Testdatei-Upload hinter gleichwertigem Caddy-Setup)?
- Soll — unabhängig vom eigentlichen Fix — der serverseitige Import-Start langfristig direkt im Prozess statt über den öffentlichen Self-Call erfolgen (Architekturentscheid, kein Scope dieser Anforderung)?

## Bereits beantwortete Randbedingungen (aus dem neuesten Issue-Kommentar)

- Reverse-Proxy: Caddy `v2.11.9`.
- Produktive `Caddyfile` (relevanter Ausschnitt):

  ```
  redir /rezepte /rezepte/ 308

  handle /rezepte* {
      reverse_proxy localhost:5004
  }
  ```

- `handle` statt `handle_path`: der Präfix `/rezepte` wird **nicht** proxy-seitig gestrippt; die Anwendung erhält den vollen Pfad und entfernt ihn selbst über `PathBase` — erwartete/dokumentierte Konfiguration.
- Im `handle`-Block sind keine Request-Size- oder Timeout-Directives gesetzt (kein `request_body max_size`, keine abweichenden Timeouts); es gelten Caddy-Standardwerte. Die Hypothese eines proxy-seitigen Größen-/Timeout-Limits als Ursache der frühen `400`-Antwort ist damit deutlich geschwächt.
