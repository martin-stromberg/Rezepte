# Usability-Review

Iteration 2. Das vorherige Review steht in `review-usability.1.md`.

## unbewiesen

- Die Fehlerleiste im Seitenrahmen wurde nur als Text im Seitenquelltext geprüft, nicht durch einen ausgelösten Fehler.
- Die Fehlerseite wurde über die Adresse `/Error` geöffnet, nicht durch einen echten Fehler ausgelöst.
- Das Verhalten hinter einem Reverse-Proxy mit Pfad-Präfix wurde nicht geprüft. Das betrifft auch den neuen Link „Anmelden“.
- Der Start mit einer Bestandsdatenbank wurde mit einem kleinen, selbst erzeugten Datenbestand geprüft, nicht mit echten Bestandsdaten.
- Die Smartphone-Ansicht wurde mit passenden Fenstergrößen in Chromium geprüft, nicht auf einem echten Gerät.

## kaputt

- Auf dem Smartphone zeigt „Passwort ändern“ bei einer Ablehnung keine sichtbare Reaktion (Befund 1).
- Zwischen „Passwort geändert.“ und der automatischen Abmeldung scheitert jede weitere Aktion ohne Angabe des Grundes (Befund 2).
- In einer langen Benutzerliste bleibt die Meldung nach „Speichern“ außerhalb des sichtbaren Bereichs (Befund 3).

## unbekannt

- Ob das Entfernen der E-Mail-Adresse Bestandsanwendern in der Oberfläche angekündigt werden soll, regelt die Anforderung nicht.
- Ob es in echten Installationen Benutzernamen gibt, die den heutigen Namensregeln widersprechen, ist nicht bekannt (siehe Hinweise).

## Ergebnis

**Status:** Befunde vorhanden

Drei Befunde: einer mit mittlerer und zwei mit niedriger Priorität, keiner mit hoher. Alle sechs Befunde des vorherigen Reviews sind im Browser nachgeprüft und behoben; von Befund 4 bleibt ein Rest (jetzt Befund 2).

Die Kernforderung ist erfüllt: Registrierung, Profil und Benutzerverwaltung zeigen kein E-Mail-Feld mehr, das Profil lässt sich ohne E-Mail-Fehler speichern, und alle ausgelösten Meldungen sind deutsch.

Die Ursachen der drei Befunde bestanden schon vor dem Branch. Sie stehen hier, weil sie genau die Meldungen und Aufgaben betreffen, die die Anforderung nennt.

### Nachprüfung der Befunde aus Iteration 1

| Nr. | Befund | Beobachtung jetzt | Status |
|---|---|---|---|
| 1 | Profil speichern ohne Fehlergrund | `bert` → „Der Benutzername ist bereits vergeben.“; `ab` → „… muss 3 bis 20 Zeichen lang sein.“; `Änna` → Hinweis auf Umlaute; auch `admin`, `support-team` und `max.mustermann` mit eigenem Text | behoben |
| 2 | Passwort ändern ohne Fehlergrund | falsches Passwort → „Das aktuelle Passwort ist nicht korrekt.“ | behoben |
| 3 | Benutzer anlegen ohne Fehlergrund | zu kurzes Passwort, vergebener, zu kurzer und reservierter Name sowie `Jürgen` jeweils mit eigenem Text; die Eingaben bleiben stehen | behoben |
| 4 | Abmeldung nach Passwortwechsel ohne Hinweis und Link | Hinweis steht unter der Schaltfläche; nach 35 Sekunden erschien „Bitte anmelden. Anmelden“, der Link führt zum Anmeldeformular, die Anmeldung mit dem neuen Passwort gelingt | behoben, Rest siehe Befund 2 |
| 5 | Alte Erfolgsmeldung bleibt neben neuen Fehlern stehen | Meldung verschwindet bei ungültigem Absenden, in beiden Formularen geprüft | behoben |
| 6 | Text zu Umlauten ungenau | „… nur die Buchstaben A–Z (keine Umlaute, kein ß), Zahlen, Unterstriche und Bindestriche enthalten.“ | behoben |

## Befunde

### UserProfile.razor (Einstellungen → Profil)

- **Wirkungslose Aktion** (Befund 1, Priorität mittel) — Betroffen ist „Passwort ändern“ auf dem Smartphone. Dort stehen die Karten „Profil“ und „Passwort ändern“ untereinander, die Meldung erscheint aber ganz oben über beiden. Beobachtet bei 390 × 664 und 390 × 844 Pixeln mit falschem aktuellem Passwort: Die Meldung liegt vollständig oberhalb des sichtbaren Bereichs. Sichtbar bleiben nur drei grün umrandete Felder und die Schaltfläche. Die Anwenderin muss glauben, dass der Klick nichts bewirkt oder alles in Ordnung ist. „Passwort geändert.“ steht an derselben Stelle. Bei 820 und 1280 Pixeln Breite sowie bei „Profil speichern“ ist die Meldung sichtbar.

  Empfehlung: Die Meldung in der Karte des Formulars anzeigen, das sie ausgelöst hat, direkt über oder unter dessen Schaltfläche. Dafür braucht das ViewModel zwei getrennte Meldungen oder eine Angabe, zu welchem Formular die Meldung gehört. Alternativ nach dem Absenden zur Meldung scrollen.

### UserProfileViewModel.cs / UserAdminViewModel.cs (Einstellungen → Profil und Benutzer)

- **Unerklärte Blockade** (Befund 2, Priorität niedrig) — Betroffen ist die Zeit zwischen „Passwort geändert.“ und der automatischen Abmeldung, mit Standardeinstellung bis zu etwa einer Minute. Die Seite sieht in dieser Zeit normal aus, die Anmeldung gilt aber schon nicht mehr. Beobachtet: „Profil speichern“ → „Das Profil konnte nicht gespeichert werden.“, erneuter Passwortwechsel → „Das Passwort konnte nicht geändert werden.“, Bereich „Benutzer“ → „Die Benutzer konnten nicht geladen werden.“. Wer Passwort und Benutzernamen nacheinander ändern will, trifft genau diesen Fall. Der Hinweis unter der Schaltfläche sagt nicht, dass die Abmeldung verzögert kommt.

  Ursache: Der Server antwortet mit Status 401 ohne Text. `LoadAsync` im Profil wertet 401 bereits aus, `SaveProfileAsync`, `ChangePasswordAsync` und die Methoden der Benutzerverwaltung nicht.

  Empfehlung: Bei Status 401 überall einen eigenen Text zeigen, zum Beispiel „Du bist nicht mehr angemeldet. Bitte melde dich neu an.“, mit Link zur Anmeldung. Zusätzlich direkt bei „Passwort geändert.“ einen Link „Jetzt neu anmelden“ anbieten. Die Sitzungslogik bleibt unverändert.

### UserAdmin.razor (Einstellungen → Benutzer)

- **Wirkungslose Aktion** (Befund 3, Priorität niedrig) — Betroffen ist „Speichern“ in einer langen Benutzerliste. Beobachtet mit 28 Konten bei 1280 × 800 Pixeln: Nach „Speichern“ bei `gast24` steht „Benutzer gespeichert.“ weit oberhalb des sichtbaren Bereichs. In der Zeile ändert sich nichts. Fehlermeldungen zu „Speichern“ und „Löschen“ stehen an derselben Stelle und blieben ebenso unbemerkt; ausgelöst wurde das in der langen Liste nicht. Bei wenigen Konten tritt das nicht auf.

  Empfehlung: Die Meldung beim Scrollen am oberen Rand sichtbar halten, in der betroffenen Zeile anzeigen oder nach der Aktion zur Meldung scrollen. Am einfachsten ist dieselbe Lösung wie bei Befund 1.

## Hinweise außerhalb der Anforderung

Diese Punkte bestanden schon vor dem Branch. Sie zählen nicht als Befunde; ein Folge-Issue genügt.

- **Wiederhergestellte Konten ohne Passwort:** Ein alter Export mit E-Mail lässt sich wiederherstellen, und die Konten erscheinen in der Benutzerliste. Neu angelegte Konten daraus haben aber kein Passwort: `greta` konnte sich danach nicht anmelden. Die Oberfläche sagt das nicht, und die Benutzerverwaltung bietet keine Möglichkeit, ein Passwort zu setzen. Von diesen Hinweisen ist das der wichtigste.
- **Benutzer löschen ohne Rückfrage:** Ein Klick auf „Löschen“ entfernt das Konto sofort. Die Schaltfläche liegt direkt neben „Speichern“.
- **Alte Benutzernamen:** Hat ein Bestandskonto einen heute unzulässigen Namen, lässt sich das Admin-Recht nicht ändern. Mit einem direkt in die Datenbank eingetragenen `Jürgen` erschien die Meldung zu den Umlauten, obwohl nur das Kästchen geändert wurde und der Name in der Tabelle nicht bearbeitbar ist. Das Kästchen bleibt danach gesetzt, obwohl nichts gespeichert wurde.
- **Benutzersuche:** Die Liste filtert erst nach Verlassen des Suchfelds, nicht beim Tippen.
- **Registrierung:** Nach jedem Fehler ist der eingegebene Benutzername gelöscht. Die Regeln für Name und Passwort stehen nicht am Formular.
- **Schmale Bildschirme:** Bei 390 Pixeln Breite ragt das Formular zum Anlegen eines Benutzers samt „+ Anlegen“ aus der Seite.
- **Doppelte Validierungstexte:** Im Profil steht jede Meldung in der Zusammenfassung und noch einmal am Feld.
- **Fehlerseite:** „Request ID:“ ist weiterhin englisch. Die Texte zum Entwicklungsmodus sind jetzt deutsch, richten sich aber an Entwickler und helfen einer Anwenderin nicht weiter.

## Geprüfte Interaktionen

- Registrieren → unauffällig; kein E-Mail-Feld, alle ausgelösten Fehlermeldungen deutsch und konkret
- Profil speichern → unauffällig; Ausnahme direkt nach einem Passwortwechsel (Befund 2)
- Passwort ändern → Befund vorhanden (1, 2)
- Benutzer anlegen (Admin) → unauffällig
- Admin-Recht setzen und speichern (Admin) → Befund vorhanden (3)
- Benutzer löschen (Admin) → unauffällig im Sinne der Anforderung, siehe Hinweise
- Benutzer suchen (Admin) → unauffällig im Sinne der Anforderung, siehe Hinweise
- Anwendungsstart nach einem Update → unauffällig; eine Datenbank des Basisstands mit E-Mail-Adresse startete ohne Zutun, Anmeldung, Kochbücher und Konten waren vorhanden, die Spalte `Email` war entfernt
- Wiederherstellung eines alten Exports mit E-Mail → unauffällig im Sinne der Anforderung, siehe Hinweise
- Deutsche Oberfläche → alle Einstellungsbereiche sowie Startseite, Kochbücher, Kalender, Einkaufsliste und Suche im leeren Zustand durchgesehen; keine englischen Sätze gefunden, übrig sind Fachbegriffe in `security.txt` und Plugins sowie „Request ID:“ auf der Fehlerseite
- Prüfung beim `git commit` → nicht anwendbar, richtet sich an Entwickler

Interne Kennungen muss die Anwenderin an keiner geprüften Stelle eingeben. Benutzer werden über ihren Namen gefunden.

## Geprüfte Dateien

- `Rezepte.Web/Components/Layout/MainLayout.razor`
- `Rezepte.Web/Components/Pages/Error.razor`
- `Rezepte.Web/Components/Pages/Register.razor`
- `Rezepte.Web/Components/Pages/Settings.razor`
- `Rezepte.Web/Components/Settings/UserAdmin.razor`
- `Rezepte.Web/Components/Settings/UserProfile.razor`
- `Rezepte.Web/ViewModels/UserAdminViewModel.cs`
- `Rezepte.Web/ViewModels/UserProfileViewModel.cs`
- `Rezepte.Web/Resources/UiStrings.resx` (Änderungen im Branch)

Zum Verständnis zusätzlich gelesen: `AuthController.cs`, `UsersController.cs`, `AdminUsersController.cs`, `UserService.cs`, `UserErrorMessages.cs`, `UsernameValidator.cs`, `Login.razor`, `BackupRestore.razor`.

## Nachweisumgebung

Basisbranch `origin/staging`, Merge-Base `9cc7651`. `plan.md`, `review.md`, `review.1.md` und `review-code.md` wurden nicht gelesen. Nach dem Test wurden die Quellen in `Rezepte.Web/` mit der Arbeitskopie verglichen; sie waren identisch.

Zuordnung: Bestandsdatenbank und `Jürgen` → S3; Wiederherstellung → S2 mit einem Export aus S1; alle übrigen Beobachtungen → S2.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | Basisstand `9cc7651`, Release-Publish in isolierter Kopie | .NET SDK 11.0.101, Windows, Chromium headless über Playwright 1.66.1 | Umgebung `Production`, angehobenes Anmelde-Limit | keine | neue SQLite-Datenbank mit Demo-Daten, zwei Konten, eines mit E-Mail-Adresse | Administrator | kein Reverse-Proxy, kein TLS | laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, 2026-12-28 |
| S2 | Commit `c30c8b6` plus nicht committete Arbeitskopie, Release-Publish in isolierter Kopie | wie S1; 1280 × 800, 820 × 1180, 390 × 844 und 390 × 664 Pixel | wie S1, Standardwert `AuthCookie:ValidationInterval` 1 Minute | keine | neue SQLite-Datenbank, während des Tests angelegte Konten | Administrator | wie S1, keine echten Bestandsdaten | wie S1 |
| S3 | wie S2 | wie S1 | wie S2 | keine | Datenbank aus S1, ergänzt um ein direkt eingetragenes Konto `Jürgen` | Administrator, normaler Benutzer | wie S2 | wie S1 |

Betriebsvertrag: Pflichtstufe 3. Geprüft wird die Bedienung einer Oberfläche ohne Hintergrundbetrieb; Kettenmatrix, Fehler-Injektionen und Kalenderzeit-Gatter sind für dieses Review nicht anwendbar.
