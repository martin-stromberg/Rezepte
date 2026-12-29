# Usability-Review

## unbewiesen

- Der Anwendungsstart mit einer Bestandsdatenbank, die E-Mail-Adressen enthält, wurde hier nicht durchgespielt. Geprüft wurde nur eine neu angelegte Datenbank.
- Die Wiederherstellung einer alten Exportdatei mit E-Mail wurde nicht über die Oberfläche ausgeführt. Die Seite „Sicherung“ ist im Branch unverändert.
- Die Fehlerseite `/Error` wurde nicht im Browser gesehen. Ein direkter Aufruf ohne Anmeldung führt zur Anmeldeseite. Ihre Texte wurden nur im Quelltext gelesen.
- Die Fehlerleiste im Seitenrahmen wurde nur als Text im Seitenquelltext geprüft, nicht durch einen ausgelösten Fehler.
- Das Verhalten hinter einem Reverse-Proxy mit Pfad-Präfix wurde nicht geprüft.

## kaputt

- Profil, Passwortwechsel und Benutzerverwaltung nennen bei abgelehnten Eingaben keinen Grund (Befunde 1 bis 3).
- Nach „Passwort geändert.“ wird die Anwenderin ohne Ankündigung abgemeldet und landet auf einer Seite ohne Anmeldemöglichkeit (Befund 4).

## unbekannt

- Ob das Entfernen der E-Mail-Adresse Bestandsanwendern in der Oberfläche angekündigt werden soll, regelt die Anforderung nicht. Der Hinweis steht nur in den Release Notes.

## Ergebnis

**Status:** Befunde vorhanden

Sechs Befunde: drei mit hoher, einer mit mittlerer und zwei mit niedriger Priorität. Die Kernforderung ist erfüllt: Registrierung, Profil und Benutzerverwaltung zeigen kein E-Mail-Feld mehr, das Profil lässt sich ohne E-Mail-Fehler speichern, und alle beobachteten Meldungen sind deutsch.

Die Ursachen der Befunde 1 bis 5 bestanden schon vor dem Branch. Sie stehen hier, weil sie genau die Aufgaben und Meldungen betreffen, die die Anforderung nennt.

## Befunde

### UserProfile.razor / UserProfileViewModel.cs (Einstellungen → Profil)

- **Unerklärte Blockade** (Befund 1, Priorität hoch) — Betroffen ist „Profil speichern“. Ist der neue Benutzername vergeben, zu kurz oder enthält er einen Umlaut, erscheint immer nur „Das Profil konnte nicht gespeichert werden.“. Beobachtet mit `bert` (vergeben), `ab` (zu kurz) und `Änna` (Umlaut). Das Feld bleibt dabei grün umrandet, also scheinbar gültig. Eine Laiin kann nicht erkennen, ob sie den Namen ändern, warten oder Hilfe holen soll. Die Registrierung erklärt dieselben Fälle seit diesem Branch verständlich auf Deutsch.

  Ursache: `ReadErrorAsync` liest die Antwort als `Dictionary<string, object?>` und prüft `v is string`. Der Wert ist dort ein `JsonElement`, die Prüfung schlägt immer fehl, und es bleibt der allgemeine Text.

  Empfehlung: Die Fehlerursachen wie in `AuthController.TranslateRegistrationError` auf Ressourcenschlüssel abbilden und diese Zuordnung gemeinsam nutzen. Die Schlüssel `UsernameTaken`, `UsernameLengthInvalid`, `UsernameCharactersInvalid`, `UsernameReserved`, `UsernameBlocked` und `UsernameIsIpOrDomain` sind vorhanden. Nicht nur `ReadErrorAsync` reparieren: Dann erschiene der englische Servertext, zum Beispiel „The username is already taken.“. Der allgemeine Text bleibt als Rückfall für unbekannte Fehler.

- **Unerklärte Blockade** (Befund 2, Priorität hoch) — Betroffen ist „Passwort ändern“. Bei falschem aktuellem Passwort erscheint nur „Das Passwort konnte nicht geändert werden.“. Das ist der häufigste Fehler bei dieser Aufgabe. Die Anwenderin erfährt nicht, dass sie nur das erste Feld korrigieren muss, und sucht den Fehler vermutlich beim neuen Passwort. Die Ursache ist dieselbe wie bei Befund 1.

  Empfehlung: Neuen Schlüssel anlegen, zum Beispiel `CurrentPasswordIncorrect` mit „Das aktuelle Passwort ist nicht korrekt.“, und bei dieser Ursache anzeigen.

- **Unerklärte Blockade** (Befund 4, Priorität mittel) — Betroffen ist „Passwort ändern“ im Erfolgsfall. Nach „Passwort geändert.“ endet die eigene Sitzung. Im Test ersetzte innerhalb von 45 Sekunden ohne Zutun die Meldung „Bitte anmelden.“ die gesamte Einstellungsseite. Dort gibt es keinen Link zur Anmeldung, und die Kopfzeile zeigt weiter das Benutzersymbol statt „Anmelden“. Die Anwenderin muss vermuten, dass etwas schiefgegangen ist. Erst ein Klick auf einen anderen Menüpunkt führt zur Anmeldeseite. Beim Benutzernamen gibt es bereits einen Hinweis auf die erneute Anmeldung, beim Passwort fehlt er.

  Empfehlung: Unter der Schaltfläche „Passwort ändern“ einen Hinweis nach dem Muster von `UsernameChangeHint` ergänzen, zum Beispiel „Hinweis: Nach der Änderung wirst du abgemeldet. Bitte melde dich dann mit dem neuen Passwort an.“. Die Meldung „Bitte anmelden.“ in `Settings.razor` sollte zusätzlich auf `login` verlinken. Die Sitzungslogik selbst ist laut Anforderung ausgeschlossen und muss dafür nicht geändert werden.

- **Erreichbarkeit** (Befund 5, Priorität niedrig) — Betroffen sind die Erfolgsmeldungen. Wer das Profil speichert und danach das Passwortformular unvollständig absendet, sieht oben weiter grün „Profil gespeichert.“ und darunter rote Fehlermeldungen. Der alte Erfolg wirkt wie eine Bestätigung der neuen Aktion. Die Meldung wird nur bei gültigem Absenden zurückgesetzt.

  Empfehlung: Die Meldung auch bei ungültigem Absenden beider Formulare zurücksetzen (`OnInvalidSubmit`) oder je Formular in dessen Karte anzeigen.

### UserAdmin.razor / UserAdminViewModel.cs (Einstellungen → Benutzer)

- **Unerklärte Blockade** (Befund 3, Priorität hoch) — Betroffen ist „Benutzer verwalten“, hier Anlegen. Beobachtet: Ein Passwort mit drei Zeichen, ein vergebener Name und ein Name mit Umlaut (`Jürgen`) führen alle zu „Der Benutzer konnte nicht angelegt werden.“. Weder die Mindestlänge von 6 Zeichen noch die Namensregeln stehen irgendwo auf der Seite. Die Administratorin kann nur raten. Beim Speichern eines Benutzers gilt derselbe Codepfad; dort wurde im Test kein Fehler ausgelöst.

  Empfehlung: Dieselbe Zuordnung wie bei Befund 1 verwenden. Für das zu kurze Passwort ist `PasswordTooShort` vorhanden; die Länge am besten schon vor dem Absenden prüfen, wie es für leere Felder bereits geschieht.

### UiStrings.resx (Registrierung, Schlüssel `UsernameCharactersInvalid`)

- **Unerklärte Blockade** (Befund 6, Priorität niedrig, neu in diesem Branch) — Betroffen ist „Registrieren“. Bei `Müller` erscheint „Der Benutzername darf nur Buchstaben, Zahlen, Unterstriche und Bindestriche enthalten.“. Für deutschsprachige Anwender ist „ü“ ein Buchstabe, der Name erfüllt die genannte Regel also scheinbar. Abgelehnt werden aber alle Umlaute und „ß“. Mit der Umsetzung der Befunde 1 und 3 erschiene der Text auch dort.

  Empfehlung: Text präzisieren, zum Beispiel „Der Benutzername darf nur die Buchstaben A–Z (keine Umlaute, kein ß), Zahlen, Unterstriche und Bindestriche enthalten.“. Die Namensregeln selbst bleiben unverändert.

## Hinweise außerhalb der Anforderung

Diese Punkte bestanden schon vor dem Branch oder sind kosmetisch. Sie zählen nicht als Befunde; ein Folge-Issue genügt.

- **Benutzer löschen ohne Rückfrage:** Ein Klick auf „Löschen“ entfernt das Konto sofort. Rezepte, Exportdateien und Terminserien fragen vorher nach. Die Schaltfläche liegt direkt neben „Speichern“. Von diesen Hinweisen ist das der wichtigste.
- **Benutzersuche:** Die Liste filtert erst nach Verlassen des Suchfelds, nicht beim Tippen. Ohne Treffer bleibt die Tabelle leer, ohne Erklärung.
- **Registrierung:** Nach jedem Fehler ist der eingegebene Benutzername gelöscht. Die Regeln für Name und Passwort stehen nicht am Formular.
- **Schmale Bildschirme:** Bei 390 Pixeln Breite ragt das Formular zum Anlegen eines Benutzers samt „+ Anlegen“ aus der Seite. Ohne das E-Mail-Feld ist es bereits schmaler als zuvor.
- **Doppelte Validierungstexte:** Im Profil steht jede Meldung in der Zusammenfassung und noch einmal am Feld.
- **Fehlerseite:** Der Satz „Die Entwicklungsumgebung sollte für bereitgestellte Anwendungen nicht aktiviert sein.“ wird seit diesem Branch nicht mehr angezeigt; der Schlüssel `DevEnvironmentWarning` ist ungenutzt. „Request ID:“ ist weiterhin englisch.

## Geprüfte Interaktionen

- Registrieren → Befund vorhanden (6); kein E-Mail-Feld mehr, alle ausgelösten Fehlermeldungen deutsch
- Profil speichern → Befund vorhanden (1, 5); Speichern ohne E-Mail gelingt, Meldung „Profil gespeichert.“
- Passwort ändern → Befund vorhanden (2, 4, 5); Meldung „Passwort geändert.“, abweichende Bestätigung und zu kurzes Passwort werden verständlich erklärt
- Benutzer anlegen (Admin) → Befund vorhanden (3)
- Benutzer suchen, Admin-Recht setzen und speichern, löschen (Admin) → unauffällig im Sinne der Anforderung, siehe Hinweise
- Anwendungsstart nach einem Update → nicht geprüft, keine eigene Bedienung
- Wiederherstellung eines alten Exports → nicht geprüft, Seite im Branch unverändert
- Prüfung beim `git commit` → nicht anwendbar, richtet sich an Entwickler

Interne Kennungen muss die Anwenderin an keiner geprüften Stelle eingeben. Benutzer werden über ihren Namen gefunden.

## Geprüfte Dateien

- `Rezepte.Web/Components/Layout/MainLayout.razor`
- `Rezepte.Web/Components/Pages/Error.razor`
- `Rezepte.Web/Components/Pages/Register.razor`
- `Rezepte.Web/Components/Settings/UserAdmin.razor`
- `Rezepte.Web/Components/Settings/UserProfile.razor`
- `Rezepte.Web/ViewModels/UserAdminViewModel.cs`
- `Rezepte.Web/ViewModels/UserProfileViewModel.cs`
- `Rezepte.Web/Resources/UiStrings.resx`

Zum Verständnis zusätzlich gelesen: `AuthController.cs`, `UsersController.cs`, `AdminUsersController.cs`, `UserService.cs`, `UsernameValidator.cs`, `Settings.razor`, `Login.razor`.

## Nachweisumgebung

Basisbranch `origin/staging`, Merge-Base `9cc7651`. Alle Beobachtungen beziehen sich auf Snapshot S1. Nach dem Test wurden die geprüften Quellen in `Rezepte.Web/` mit der Arbeitskopie verglichen; sie waren identisch. `plan.md`, `review.md` und `review-code.md` wurden nicht gelesen.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | Commit `06adf46` plus nicht committete Arbeitskopie, Release-Publish in isolierter Kopie | .NET SDK 11.0.101, Windows, Chromium headless über Playwright 1.66.1, 1280 × 800 und 390 × 844 Pixel | Umgebung `Production`, Standardwert `AuthCookie:ValidationInterval` 1 Minute, angehobenes Anmelde-Limit | keine | neue SQLite-Datenbank, während des Tests angelegte Konten | Administrator | kein Reverse-Proxy, kein TLS, keine Bestandsdaten | laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, 2026-12-28 |

Betriebsvertrag: Pflichtstufe 3. Geprüft wird die Bedienung einer Oberfläche ohne Hintergrundbetrieb; Kettenmatrix, Fehler-Injektionen und Kalenderzeit-Gatter sind für dieses Review nicht anwendbar.
