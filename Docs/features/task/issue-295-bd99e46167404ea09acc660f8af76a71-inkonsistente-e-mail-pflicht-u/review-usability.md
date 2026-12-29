# Usability-Review

Iteration 3. Die vorherigen Reviews stehen in `review-usability.1.md` und `review-usability.2.md`.

## unbewiesen

- Die Smartphone-Ansicht wurde mit passenden Fenstergrößen in Chromium und mit einem iPhone-Profil in WebKit geprüft, nicht auf einem echten Gerät. Im Mobilmodus von Chromium ließ sich „+ Anlegen“ nicht automatisiert antippen; dieser Ablauf ist dort nicht belegt.
- Die Fehlerleiste im Seitenrahmen wurde nur als Text im Seitenquelltext geprüft, nicht durch einen ausgelösten Fehler.
- Die Fehlerseite wurde über die Adresse `/Error` geöffnet, nicht durch einen echten Fehler ausgelöst.
- Das Verhalten hinter einem Reverse-Proxy mit Pfad-Präfix wurde nicht geprüft.
- Update und Wiederherstellung wurden mit kleinen, selbst erzeugten Datenbeständen geprüft, nicht mit echten Bestandsdaten.

## kaputt

- Auf dem Smartphone ist die Meldung nach „+ Anlegen“ nicht lesbar; nach Erfolg erscheint nur ein leerer grüner Kasten (Befund 1).
- Nach einem Passwortwechsel nennt „Benutzer anlegen“ weiterhin nicht den Grund der Ablehnung, und „Nicht angemeldet.“ sagt nicht, was zu tun ist (Befund 2).

## unbekannt

- Ob der englische Dialog bei Verbindungsverlust („Rejoining the server...“) zum festgelegten Umfang des Lokalisierungsaudits gehört. Der Umfang steht im Plan, der für dieses Review bewusst nicht gelesen wurde (siehe Hinweise).
- Ob das Entfernen der E-Mail-Adresse Bestandsanwendern in der Oberfläche angekündigt werden soll, regelt die Anforderung nicht.

## Ergebnis

**Status:** Befunde vorhanden

Zwei Befunde: einer mit mittlerer und einer mit niedriger Priorität, keiner mit hoher.

Die Kernforderung ist erfüllt: Registrierung, Profil und Benutzerverwaltung zeigen kein E-Mail-Feld mehr, das Profil lässt sich ohne E-Mail-Fehler speichern, und alle ausgelösten Meldungen sind deutsch.

Befund 1 stand im vorherigen Review nur als Hinweis zur Breite des Formulars. Jetzt ist belegt, dass dadurch auch die Meldung unlesbar wird. Die Ursache bestand schon vor dem Branch; das Formular war wegen des E-Mail-Felds damals sogar breiter.

### Nachprüfung der Befunde aus Iteration 2

| Nr. | Befund | Beobachtung jetzt | Status |
|---|---|---|---|
| 1 | Meldung nach „Passwort ändern“ auf dem Smartphone nicht sichtbar | Bei 390 × 844 und 390 × 664 Pixeln steht die Meldung in der Karte „Passwort ändern“ über den Feldern und ist vollständig sichtbar: falsches Passwort, abweichende Bestätigung und „Passwort geändert.“. In WebKit mit falschem Passwort gleiches Ergebnis. Meldungen zum Benutzernamen erscheinen in der Karte „Profil“ | behoben |
| 2 | Kein Grund genannt zwischen „Passwort geändert.“ und der automatischen Abmeldung | Profil speichern, erneuter Passwortwechsel, Benutzer laden, speichern und löschen → „Nicht angemeldet.“; Benutzer anlegen → „Der Benutzer konnte nicht angelegt werden.“ | teilweise behoben, Rest siehe Befund 2 |
| 3 | Meldung in langer Benutzerliste nicht sichtbar | Mit 28 Konten bei 1280 × 800, 820 × 1180, 390 × 844 und 390 × 664 Pixeln sowie in WebKit: Die Meldung bleibt beim Scrollen am oberen Rand stehen, auch bei „Löschen“ und bei der Ablehnung „Nicht angemeldet.“ | behoben |

## Befunde

### UserAdmin.razor (Einstellungen → Benutzer)

- **Erreichbarkeit** (Befund 1, Priorität mittel) — Betroffen ist „Benutzer anlegen“ auf dem Smartphone. Benutzername, Passwort, Admin-Kästchen und „+ Anlegen“ stehen in einer Zeile, die nicht umbricht. Bei 390 Pixeln Breite ragt sie 204 Pixel aus der Seite. Zu Beginn sind nur der Benutzername und der Anfang des Passwortfelds sichtbar; Kästchen und Schaltfläche fehlen ohne jeden Hinweis. Die Anwenderin muss die ganze Seite seitlich verschieben.

  Danach liegt die Meldung großenteils links außerhalb des Bildschirms. Beobachtet in Chromium und WebKit: Aus „Der Benutzername ist bereits vergeben.“ wird in Chromium „bereits vergeben.“, und nach erfolgreichem Anlegen erscheint ein leerer grüner Kasten, weil „Benutzer angelegt.“ vollständig außerhalb steht. Die Anwenderin erfährt also nicht, ob das Konto angelegt wurde. Die klebende Positionierung hilft hier nicht, weil sie nur senkrecht wirkt.

  Gemessen ragt das Formular bei 320 bis 600 Pixeln Breite heraus, bei 768 Pixeln noch um 28 und bei 820 um 2 Pixel.

  Empfehlung: Die Zeile umbrechen lassen, zum Beispiel mit `flex-wrap` am inneren Container, und die festen Breiten von `12rem` auf schmalen Bildschirmen durch volle Breite ersetzen. Dann entfällt das seitliche Verschieben, und die vorhandene Meldung ist ohne weitere Änderung lesbar.

### UserAdminViewModel.cs / UserProfileViewModel.cs (Einstellungen → Benutzer und Profil)

- **Unerklärte Blockade** (Befund 2, Priorität niedrig) — Betroffen ist die Zeit zwischen „Passwort geändert.“ und der automatischen Abmeldung, mit Standardeinstellung bis zu etwa einer Minute. Zwei Punkte sind offen:

  1. „Benutzer anlegen“ meldet in dieser Zeit weiterhin nur „Der Benutzer konnte nicht angelegt werden.“. Die Anwenderin sucht den Fehler bei Name oder Passwort des neuen Kontos. `CreateAsync` wertet den Status 401 nicht aus, `LoadAsync`, `SaveAsync` und `DeleteAsync` dagegen schon.
  2. „Nicht angemeldet.“ nennt keinen nächsten Schritt und enthält keinen Link. Die Seite zeigt dabei weiter die normale Oberfläche einer angemeldeten Person. Im Profil steht der erklärende Hinweis unter „Passwort ändern“, im Bereich „Benutzer“ fehlt er.

  Die Folgen sind begrenzt: Neuladen führt sofort zur Anmeldung, und spätestens nach der automatischen Abmeldung (beobachtet nach 55 Sekunden) erscheint „Bitte anmelden. Anmelden“ mit funktionierendem Link.

  Empfehlung: Status 401 auch in `CreateAsync` auswerten. Den Text ergänzen, zum Beispiel „Du bist nicht mehr angemeldet. Bitte melde dich neu an.“, und möglichst den vorhandenen Link „Anmelden“ daneben anbieten.

## Hinweise außerhalb der Befunde

Diese Punkte bestanden schon vor dem Branch. Sie zählen nicht als Befunde; ein Folge-Issue genügt.

- **Englischer Dialog bei Verbindungsverlust:** Bricht die Verbindung zum Server ab, legt sich ein Dialog mit „Rejoining the server...“ und später „Rejoin failed... trying again in 1 second“ über die Seite. Beobachtet durch Beenden der eigenen Testinstanz. Der Text stammt aus dem Blazor-Framework und steht deshalb in keiner Datei des Projekts. Ein solcher Abbruch ist zum Beispiel bei einem Neustart des Servers zu erwarten. Von diesen Hinweisen betrifft er die Anforderung am ehesten; ob er zum vereinbarten Umfang gehört, ist zu entscheiden.
- **Fehlerseite:** „Request ID:“ ist weiterhin englisch.
- **Benutzer löschen ohne Rückfrage:** Ein Klick auf „Löschen“ entfernt das Konto sofort. Auf dem Smartphone steht die Schaltfläche direkt unter „Speichern“.
- **Registrierung:** Nach jedem Fehler ist der eingegebene Benutzername gelöscht. Die Regeln für Name und Passwort stehen nicht am Formular.
- **Doppelte Validierungstexte:** Im Profil steht jede Meldung in der Zusammenfassung und noch einmal am Feld.

Aus dem vorherigen Review übernommen und nicht erneut geprüft: Durch eine Wiederherstellung neu angelegte Konten haben kein Passwort, und die Oberfläche sagt das nicht. Bei Konten mit heute unzulässigem Namen lässt sich das Admin-Recht nicht ändern.

## Geprüfte Interaktionen

- Registrieren → unauffällig; kein E-Mail-Feld, fünf Fehlerfälle mit deutscher, konkreter Meldung, auch bei 390 Pixeln sichtbar
- Profil speichern → unauffällig; Ausnahme direkt nach einem Passwortwechsel (Befund 2)
- Passwort ändern → unauffällig; Ausnahme direkt nach einem Passwortwechsel (Befund 2)
- Neu anmelden nach dem Passwortwechsel → unauffällig
- Benutzer anlegen (Admin) → Befund vorhanden (1, 2); am Desktop unauffällig
- Admin-Recht setzen und speichern (Admin) → unauffällig; Ausnahme direkt nach einem Passwortwechsel (Befund 2)
- Benutzer löschen (Admin) → unauffällig im Sinne der Anforderung, siehe Hinweise; Ausnahme direkt nach einem Passwortwechsel (Befund 2)
- Benutzer suchen (Admin) → unauffällig
- Anwendungsstart nach einem Update → unauffällig; eine Datenbank des Basisstands mit E-Mail-Spalte startete ohne Zutun, Anmeldung, Kochbücher und alle drei Konten waren vorhanden, die Spalte `Email` war entfernt
- Wiederherstellung eines alten Exports mit E-Mail → unauffällig; Erfolgsmeldung erschien, das Konto `hugo` aus dem Export stand in der Benutzerliste
- Deutsche Oberfläche → alle Einstellungsbereiche sowie Startseite, Kochbücher, Kalender, Einkaufsliste und Suche im leeren Zustand durchgesehen; keine englischen Sätze gefunden, übrig sind Fachbegriffe in `security.txt`, „Request ID:“ und der Dialog bei Verbindungsverlust (siehe Hinweise)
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

Zum Verständnis zusätzlich gelesen: `UserErrorMessages.cs`, `Login.razor` sowie `UserAdmin.razor` im Basisstand.

## Nachweisumgebung

Basisbranch `origin/staging`, Merge-Base `9cc7651`. `plan.md`, `review.md`, `review.1.md` und `review-code.md` wurden nicht gelesen. Nach dem Test wurden die gebauten Quellen mit der Arbeitskopie verglichen; sie waren identisch.

Zuordnung: Update einer Bestandsdatenbank und Verbindungsverlust → S2; alle übrigen Beobachtungen → S1.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | Commit `c30c8b6` plus nicht committete Arbeitskopie, Release-Publish in isolierter Kopie | .NET SDK 11.0.101, Windows; Chromium headless (Playwright 1.62.0) bei 1280 × 800, 820 × 1180, 390 × 844 und 390 × 664 Pixeln, Breitenmessung von 320 bis 1024; WebKit 27.2 headless mit iPhone-14-Profil (Playwright 1.66.1) | Umgebung `Production`, angehobenes Anmelde-Limit, Standardwert `AuthCookie:ValidationInterval` 1 Minute | keine | neue SQLite-Datenbank, während des Tests angelegte Konten; Export des Basisstands mit E-Mail-Adressen | Administrator | kein Reverse-Proxy, kein TLS, keine echten Bestandsdaten | laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, 2026-12-29 |
| S2 | wie S1 | wie S1, nur Chromium bei 1280 × 800 Pixeln | wie S1 | keine | Datenbank des Basisstands `9cc7651` mit E-Mail-Spalte und drei Konten | Administrator | wie S1 | wie S1 |

Betriebsvertrag: Pflichtstufe 3. Geprüft wird die Bedienung einer Oberfläche ohne Hintergrundbetrieb; Kettenmatrix, Fehler-Injektionen und Kalenderzeit-Gatter sind für dieses Review nicht anwendbar.
