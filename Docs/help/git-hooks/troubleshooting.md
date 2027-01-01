← [Zurück zur Übersicht](../index.md)

# Git-Hooks — Fehlerbehebung

## Lokalisierungsfehler in `.razor`

**Symptom:** `razor-l10n-check.py` meldet hartkodierte UI-Texte.

**Ursache:** In einer Razor-Datei steht ein sichtbarer Text direkt oder in einem Attribut wie `title`, `placeholder`, `alt`, `aria-label`, `label` oder `tooltip`. Dies gilt unabhängig davon, ob der Text neu ist oder bereits vor der Änderung existierte.

**Lösung:**

1. Sicherstellen, dass `IStringLocalizer<UiStrings> Localizer` verfügbar ist.
2. Den Text durch `@Localizer["<EnglishKey>"]` ersetzen.
3. In `Rezepte.Web/Resources/UiStrings.resx` den Schlüssel und den deutschen Wert eintragen.
4. Bei BOM-betroffenen Dateien die UTF-8-BOM entfernen.

## Neu eingeführter unlokalisierter Text

**Symptom:** `razor-l10n-check.py` meldet `new unlocalized text in …` oder „möglicherweise hartcodierte UI-Strings“ in einer `.razor`-Datei oder unter `Rezepte.Web/ViewModels/*.cs`, obwohl die Datei schon vorher ähnlichen Text enthielt.

**Ursache:** Die Datei enthält gegenüber ihrer `HEAD`-Fassung (umbenennungssicher ermittelt) zusätzlichen, neuen Text — ein einzelnes Wort oder mehrzeiliger Text in einem Textknoten, eine Zeichenkette in einer Meldungszuweisung oder einem Aufruf in `@code`/ViewModel, oder ein Validierungsattribut (z. B. `[Required]`) ohne `ErrorMessageResourceType`/`ErrorMessageResourceName`. Der dokumentierte Altbestand (`AGENTS.md`-Ausnahme A17) wird dabei absichtlich nicht gemeldet; nur eine Zunahme zählt, reines Verschieben oder Einrücken einer Zeile nicht.

**Lösung:**

1. Den neuen Text wie im vorherigen Abschnitt über `@Localizer["<EnglishKey>"]` bzw. bei Validierungsattributen über `ErrorMessageResourceType`/`ErrorMessageResourceName` lokalisieren.
2. Besteht wirklich kein Lokalisierungsbedarf (z. B. ein rein interner Diagnosetext oder ein Attribut, dessen Eigenschaft nie in einem `EditForm` angezeigt wird), die betroffene Zeile mit einem Kommentar `l10n-ignore: <Grund>` versehen — ein Doppelpunkt und ein nicht leerer Grund sind erforderlich.
3. Den vollständigen Altbestand (auch außerhalb der eigenen Änderung) mit `python .githooks/razor-l10n-check.py --all` einsehen; der Exit-Code bleibt für diese neuen Regeln dabei 0 (reiner Bericht). Findet `--all` dagegen einen Treffer der bisherigen Regeln aus dem vorherigen Abschnitt, endet der Aufruf weiterhin mit Exit 1.

## Bekannte Grenzen von `razor-l10n-check.py`

**Symptom:** Ein Commit wird blockiert, obwohl der gemeldete Fund kein Anzeigetext ist; oder neuer hartcodierter Text wird vom Hook nicht gemeldet, obwohl er eigentlich lokalisiert werden müsste.

**Ursache:** Der Hook arbeitet regelbasiert, nicht mit einer vollständigen Razor-Syntaxanalyse, und kennt deshalb einige Grenzfälle:

- **Fälschliche Blockade:** Innerhalb von `@if`, `@foreach` und `@switch` behandelt die Textknoten-Regel alles zwischen `>` und `<` als Text. Eine C#-Anweisung zwischen zwei Markup-Tags — zum Beispiel `else if (…)`, `case …:` mit `break;`, ein `for`-Kopf ohne führendes `@`, oder ein Aufruf wie `ShowAsync<Dialog>()` innerhalb eines Attributs wie `@onclick` — wird dadurch wie sichtbarer Text gewertet und kann den Commit ohne sachlichen Grund blockieren. Im heutigen Bestand kommt keine dieser Formen blockierend vor (`--all` zeigt dazu keinen Treffer); es ist aber ein latentes Risiko für künftige Commits.
- **Übersehener neuer Text:** Der Hook erkennt nicht jede Form von neuem Text. Nicht erfasst werden unter anderem Text direkt nach `@:` (Zeilenweiser Text-Übergang in einem `@code`-Block), mehrere Markup-Zweige innerhalb eines `@switch`-Ausdrucks, und Text direkt nach einer schließenden geschweiften Klammer `}`. In diesen Fällen bleibt der Commit möglich, ohne dass der Hook den neuen Text bestätigt hat.

**Lösung:**

1. Bei einer fälschlichen Blockade durch eines der genannten Muster: Die gemeldete Zeile mit `l10n-ignore: <Grund>` kennzeichnen (Doppelpunkt und ein nicht leerer Grund sind erforderlich), z. B. `l10n-ignore: kein Anzeigetext, C#-Kontrollfluss zwischen Tags`. Das hebt die Blockade nur für diese Zeile auf, die übrigen Regeln bleiben wirksam.
2. Bei den übersehenen Formen lokalisiert der Hook nichts automatisch mit; neuen Text an diesen Stellen weiterhin von Hand über `@Localizer["<EnglishKey>"]` prüfen und ersetzen.
3. Eine vollständige Behebung (z. B. Attributwerte vor der Textknoten-Suche ausblenden, Köpfe von Kontrollstrukturen auch ohne `@` erkennen, `@:` und mehrzweigige `@switch`-Ausdrücke als eigene Fälle behandeln) ist eine größere strukturelle Erweiterung des regelbasierten Ansatzes und für ein Folge-Issue vorgesehen.

## Fehlender oder inkonsistenter Übersetzungsschlüssel

**Symptom:** `translation-check.py` meldet einen in Quelldateien verwendeten, aber in `UiStrings.resx` fehlenden Schlüssel, eine ungültige RESX-Kopfzeile oder einen Schlüssel, der nicht in allen Sprachvarianten vorhanden ist.

**Ursache:** Quelldateien unter `Rezepte.Web/` verweisen per `@Localizer["Schlüssel"]`, `Localizer["Schlüssel"]` oder `nameof(UiStrings.Schlüssel)` auf einen Schlüssel, der in `Rezepte.Web/Resources/UiStrings.resx` fehlt oder gelöscht wurde; oder eine Sprachvariante (`UiStrings.<Kultur>.resx`) hat nicht denselben Schlüsselbestand wie die neutrale Datei. Staged man ausschließlich eine `.resx`-Änderung, prüft das Skript zur Sicherheit alle Quelldateien unter `Rezepte.Web/`, nicht nur die gestagten.

**Lösung:**

1. Den fehlenden Schlüssel mit deutschem Wert in `UiStrings.resx` ergänzen, oder die nicht mehr verwendete Verweisstelle entfernen.
2. Bei einer ungültigen Kopfzeile die Elemente `resmimetype`, `version`, `reader` und `writer` gegen eine unveränderte `.resx`-Datei des Projekts abgleichen.
3. Bei fehlendem Gleichstand zwischen Sprachvarianten den Schlüssel in jeder vorhandenen `.resx`-Datei ergänzen.
4. Den vollständigen Bestand mit `python .githooks/translation-check.py --all` prüfen; der Exit-Code bleibt bei konsistentem Zustand 0.

## Fehlende XML-Dokumentation

**Symptom:** `csproj-xmldoc-check.py` meldet fehlende `/// <summary>` oder `<param>`-Elemente; Build bricht mit `CS1591` ab.

**Ursache:** Öffentliche oder `protected` Member sind nicht vollständig dokumentiert; das `.csproj` enthält nicht `<GenerateDocumentationFile>` oder `CS1591` nicht als Fehler.

**Lösung:**

1. Im zugehörigen `.csproj` folgende Eigenschaften einfügen:

   ```xml
   <PropertyGroup>
     <GenerateDocumentationFile>true</GenerateDocumentationFile>
     <WarningsAsErrors>CS1591</WarningsAsErrors>
   </PropertyGroup>
   ```

2. Für jeden öffentlichen Member einen `///`-Kommentar ergänzen.
3. Für Methoden auch `<param>`, `<returns>`, `<typeparam>` und ggf. `<response code="...">` verwenden.

## Throw-only Member

**Symptom:** `no-notimplemented-check.py` meldet Member, deren Body nur aus einem `throw` besteht.

**Ursache:** Stubs oder Fakes simulieren Fehler mit `throw new NotImplementedException(...)` oder `throw new InvalidOperationException(...)`.

**Lösung:**

1. Den Körper so umformen, dass er nicht ausschließlich aus einem `throw` besteht, z. B. durch eine lokale Variable, einen Aufrufzähler oder `Task.FromException(...)`.
2. Sicherstellen, dass die ursprüngliche Fehlersimulation unverändert bleibt, wenn sie Testzwecken dient.

## Fehlende Enum-Abdeckung in Tests

**Symptom:** `enum-coverage-check.py` meldet Enum-Werte, die in keinem Test referenziert sind.

**Ursache:** In `switch`-Ausdrücken oder Mappings werden nicht alle Werte eines Enums verwendet; die Tests nennen mindestens einen Wert nicht.

**Lösung:**

1. Im Testprojekt eine Methode ergänzen, die jeden fehlenden Enum-Wert mindestens einmal referenziert, z. B. über `Enum.GetValues<T>()` iterieren oder ihn in Assertions verwenden.

## Formatierungs- oder Kodierungsfehler

**Symptom:** `dotnet format --verify-no-changes` oder `check-encoding.ps1` schlägt fehl.

**Ursache:** C#- oder Razor-Code entspricht nicht der C#-Formatierungskonvention; Dateien enthalten UTF-8-BOM oder ASCII-Ersatzschreibungen wie `fuer` / `koennen` / `geloescht`.

**Lösung:**

1. `dotnet format Rezepte.sln` ausführen, um Formatierungsabweichungen zu korrigieren.
2. Dateien als reines UTF-8 ohne BOM speichern.
3. Umlaute in Benutzertexten, Kommentaren und Ressourcendateien korrekt verwenden; ASCII-Ersatzschreibungen vermeiden.
