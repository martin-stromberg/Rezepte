# Anforderung: Inkonsistente E-Mail-Semantik und unlokalisierte Erfolgsmeldungen in den Profileinstellungen

### Anforderungstyp
`Fehlerbericht`

- **Beobachtetes Fehlverhalten:**
  1. Im Profil (Profileinstellungen) lässt sich das E-Mail-Feld bei leerem Wert nicht speichern. Die Blazor-DataAnnotations-Validierung (`[EmailAddress]` auf `UserProfileViewModel.ProfileModel.Email`) meldet die englische Meldung „The Email field is not a valid e-mail address.“, obwohl die Registrierung das Feld als „E-Mail (optional)“ ausweist und `UpdateProfileRequest.Email` sowie `UserService.UpdateProfileAsync` leere Werte akzeptieren.
  2. Nach erfolgreichem Speichern des Profils erscheint „Profile saved.“, nach Passwortwechsel „Password changed.“ in der deutschen Oberfläche. Beide Texte sind in `UserProfileViewModel` hart codiert und nicht über `IStringLocalizer<UiStrings>` / `UiStrings.resx` lokalisiert.
- **Erwartetes Verhalten:**
  1. Ein leeres E-Mail-Feld im Profil ist zulässig und wird ohne Validierungsfehler gespeichert. Eine nicht leere, syntaktisch ungültige E-Mail-Adresse wird weiterhin abgelehnt, mit einer deutsch lokalisierten, verständlichen Meldung. Client- und Serververhalten widersprechen sich nicht.
  2. Die Erfolgsmeldungen erscheinen in der deutschen Oberfläche auf Deutsch (Vorschläge: „Profil gespeichert.“ und „Passwort geändert.“).
- **Erwartetes Verhalten nach Anwenderentscheidung vom 2026-12-28** (ersetzt Punkt 1 und erweitert Punkt 2):
  1. Die E-Mail-Adresse gibt es nicht mehr: weder in Registrierung, Profil und Admin-Benutzerverwaltung noch in API, Export oder Datenbank. Das Profil lässt sich ohne Validierungsfehler speichern. Eine E-Mail-Validierung und ihre Fehlermeldung entfallen.
  2. Bestandsinstallationen werden beim Start automatisch migriert; alle übrigen Benutzerdaten bleiben erhalten. Alte Exportdateien mit E-Mail lassen sich weiterhin wiederherstellen.
  3. Die Erfolgsmeldungen erscheinen auf Deutsch. Das gesamte Projekt wird auf weitere fehlende Übersetzungen geprüft, und die Befunde werden im festgelegten Umfang behoben.
  4. Ein Git-Hook erkennt neu hinzukommende, nicht übersetzte Oberflächentexte.

Fundstelle: Abnahme von Issue #288 am 2026-12-28 (`test-results.1.md`, Abschnitt „Gesammelte, auftragsfremde Befunde", F1–F3).

### Fachliche Zusammenfassung
Die E-Mail-Adresse wird vollständig aus der Anwendung entfernt, einschließlich der Spalte `Email` der Entity `User`. Die Meldungen in Profil und Admin-Benutzerverwaltung kommen aus `UiStrings.resx`. Ein projektweiter Audit ermittelt weitere fehlende Übersetzungen; die vorhandenen Git-Hooks werden erweitert, damit keine neuen hinzukommen.

Fachliche Grundlage: Anwenderentscheidung vom 2026-12-28. Sie ersetzt die frühere, aus FR-010 abgeleitete Annahme „E-Mail optional“.

### Fachlicher Scope
- **Verarbeitungseinheit:** Benutzerkonto (Registrierung, Profil, Admin-Benutzerverwaltung, Export und Wiederherstellung); Oberflächentexte in `Rezepte.Web`; Prüfung beim Commit.
- **Auslösende Ereignisse:** Registrieren, Profil speichern, Passwort ändern, Benutzer verwalten, Anwendungsstart nach einem Update, Wiederherstellung eines Exports, `git commit`.
- **Erwartete Wirkung:** Kein E-Mail-Feld und keine gespeicherte E-Mail; deutsche Meldungen; Bestandsdatenbanken und alte Exporte funktionieren weiter; neue fest eingetragene Texte werden beim Commit erkannt.
- **Umgang mit fehlenden Objekten:**
  - Gespeicherte E-Mail-Adressen: verwerfen.
  - Benutzer ohne E-Mail: unverändert weiterverwenden.
  - Feld `email` in alten Exportdateien: ignorieren.
- **Lokalisierungsaudit und Git-Hook:** Beides wird in diesem PR umgesetzt. Texte, die nach Commit `890af6b` hinzugekommen sind, müssen vollständig lokalisiert sein. Der Umfang für ältere Texte (Ausnahme A17 in `AGENTS.md`) ist im Plan begründet abgegrenzt.
- **Scope-Ausschlüsse** (vollständig mit Begründung und Status in [plan.md](plan.md)):
  - Änderung der Registrierungs-Zugangsregeln, der Benutzernamen-Regeln, der Passwortlogik und der Session-Invalidierung.
  - Übrige Alt-Texte aus A17, die bereits deutsch, aber fest eingetragen sind (Folge-Issue empfohlen; bestätigt (2026-12-28)).
  - Bereinigung vorhandener Backups und Exportdateien.
- **Nicht mehr ausgeschlossen** (seit 2026-12-28 im Scope): Admin-Benutzerverwaltung, Registrierungs-E-Mail, Lokalisierung über die zwei Erfolgsmeldungen hinaus.

### Betroffene Klassen und Komponenten
- **Datenmodell / DTOs:** Entity `User`, `RezepteDbContext` samt neuer Migration, `UserDtos.cs`, `AuthDtos.cs`, Request-Records in `AuthController` und `AdminUsersController`, `ExportUserDto`.
- **Services / Controller:** `UserService` mit `IUserService` (Signaturen ändern sich), `BaseService`, `ExportService`, `UsersController`, `AdminUsersController`, `AuthController`.
- **UI / ViewModels:** `UserProfileViewModel`, `UserAdminViewModel`, `UserProfile.razor`, `UserAdmin.razor`, `Register.razor` sowie weitere Fundorte des Audits.
- **Ressourcen:** `UiStrings.resx`, `UiStrings.cs`.
- **Git-Hooks:** `.githooks/razor-l10n-check.py`, `.githooks/translation-check.py`.
- **Tests:** `Rezepte.Tests/` und `Rezepte.Tests.Browser/`, einschließlich Migrations-, Alt-Export- und Hook-Tests.

### Implementierungsansatz
- E-Mail aus allen Schichten entfernen und die Spalte per EF-Core-Migration löschen; die Migration läuft beim Start.
- Texte über `IStringLocalizer<UiStrings>` ausgeben (R16).
- Vorhandene Hook-Skripte erweitern; der Altbestand aus A17 darf keine Meldungen auslösen, und englische Log- und Exception-Texte sind keine Treffer.
- Ausnahme A17 in `AGENTS.md` anpassen, soweit sie gegenstandslos wird.
- **Pflichtdokumentation:** `changes.log` und `Docs/RELEASE_NOTES.md` gemäß R27, FR-010 in `Docs/Anforderungskatalog.md`.

### Konfiguration
Keine Konfiguration vorgesehen. Die Entfernung der E-Mail-Adresse gilt für alle Installationen.

### Offene Fragen
Alle Fragen sind durch den Anwender beantwortet (2026-12-28).

| # | Frage | Antwort |
|---|-------|---------|
| 1 | Registrierungs-E-Mail speichern oder Folge-Issue? | Weder noch: Die E-Mail-Adresse wird ganz entfernt, einschließlich Datenbankspalte. |
| 2 | Umfang der Lokalisierung? | Das Projekt wird auf weitere fehlende Übersetzungen geprüft, und ein Git-Hook dafür wird ergänzt oder erweitert. Audit und Hook werden in diesem PR umgesetzt. |
| 3 | Ist „E-Mail optional“ korrekt? | Hinfällig, die E-Mail entfällt. |
| 4 | Admin-Benutzerverwaltung im selben Zug? | Ja, wird miterledigt. |
| 5 | Herkunft der Fehlermeldung bei ungültiger E-Mail? | Hinfällig, es gibt keine E-Mail-Validierung mehr. |
