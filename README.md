# FitPoint: FIT-Connect-Client für Windows

FitPoint ist ein kostenloses Windows-Programm für FIT-Connect, die Schnittstelle für digitale Anträge an die öffentliche Verwaltung. Es empfängt, prüft, beantwortet und versendet Einreichungen über beliebig viele Zustellpunkte, ohne dass dafür ein eigener Server nötig ist. Alle Daten liegen in einer lokalen Datenbank auf dem Rechner.

*FitPoint is a free, open-source Windows desktop client for FIT-Connect, the German government gateway for digital applications (OZG). The user interface is in German.*

**[Herunterladen](https://github.com/apdata/FitPoint/releases)** · [Features](#features) · [Ablauf mit Bildern](#so-läuft-eine-einreichung) · [Installation](#installation) · [Selbst bauen](#selbst-bauen) · [☕ Kauf mir einen Kaffee](https://buymeacoffee.com/apdata)

![Dashboard mit Kennzahlen, Verbindung und letzten Nachrichten](docs/screenshots/01-dashboard.png)

## Features

**Zustellpunkte**

- Mehrere Zustellpunkte und Zugangsdaten verwalten, für die Umgebungen TEST, STAGE und PROD
- Assistent für neue Verwaltungs-Zustellpunkte: erzeugt Schlüssel und selbst signierte Zertifikate (für die Testumgebung), legt den Zustellpunkt direkt bei FIT-Connect an oder hilft beim Eintragen im Self-Service-Portal und prüft das Ergebnis
- Name, Status und Ansprechpartner eines Zustellpunkts direkt bei FIT-Connect ändern
- Anhangsgrenzen eines Zustellpunkts abrufen und andere beantragen
- Verbindungstest, der Status, Typ, Leistungen und hinterlegte Schlüssel mit FIT-Connect vergleicht
- Schlüssel erneuern, ohne dass wartende Einreichungen unlesbar werden

**Empfang**

- Einreichungen samt Anhängen abrufen, von Hand oder automatisch im eingestellten Abstand
- Warteschlange ansehen: Status und Protokoll einer Einreichung, ohne sie abzurufen
- Annehmen, mit Hinweisen annehmen oder mit Gründen ablehnen
- Inbox mit Suche, Filtern und Archiv
- Fachdaten lesbar anzeigen: Feldnamen aus dem Schema, Katalogwerte im Klartext, soweit das Schema Codelisten nennt
- Windows-Benachrichtigung bei neuen Nachrichten, auf Wunsch läuft FitPoint im Infobereich weiter

**Versand**

- Einreichungen mit Anhängen senden, Dateien per Drag & Drop
- Zuständigen Empfänger nach Leistung und Ort suchen
- Leistung, Schema und Region aus der Konfiguration des Empfängers übernehmen
- Vorschau, Entwürfe, erneutes Senden und Statusverfolgung
- Antworten über FIT-Connect senden und empfangen, andere Antwortkanäle angeben (E-Mail, ELSTER, DeutschlandID, FINK)

**Fachnachrichten**

- Nachrichtentypen mit Schema und wiederverwendbare Fachnachrichten verwalten
- JSON- und XML-Fachdaten laden, formatieren und gegen JSON Schema oder XSD prüfen
- Schemas und Codelisten aus dem FIM-Portal laden und lokal hinterlegen

**Allgemein**

- Simulation ohne Netzwerk zum Ausprobieren (Standard nach der Installation)
- Secrets und private Schlüssel sind mit dem Windows-Konto verschlüsselt gespeichert
- Export einzelner Nachrichten als ZIP, Sicherung der Datenbank von Hand oder täglich
- Helles und dunkles Design, Hilfe auf jeder Seite

## So läuft eine Einreichung

Das Beispiel zeigt einen Antrag auf Einleiten aus einer Kleinkläranlage (FIM-Datenschema S17000403) in der Testumgebung von FIT-Connect. Alle Personen und Angaben sind erfunden, die IDs sind durch Platzhalter ersetzt.

### 1. Zustellpunkt anlegen

FitPoint erzeugt die Schlüssel. Die privaten Schlüssel bleiben auf dem Rechner.

![Assistent: Schlüssel erzeugen](docs/screenshots/02-schluessel-erzeugen.png)

Haben die Zugangsdaten das Recht „Zustellpunkte verwalten und erstellen“, legt FitPoint den Zustellpunkt direkt bei FIT-Connect an. Ohne dieses Recht trägt man die öffentlichen Schlüssel im Self-Service-Portal ein.

![Zustellpunkt direkt bei FIT-Connect anlegen](docs/screenshots/04-direkt-anlegen.png)

Ein neuer Zustellpunkt ist noch nicht aktiv. Auch das Einschalten geht aus FitPoint.

![Zustellpunkt bei FIT-Connect aktivieren](docs/screenshots/06-zustellpunkt-aktivieren.png)

Der Verbindungstest bestätigt, dass alles zusammenpasst.

![Verbindungstest erfolgreich](docs/screenshots/07-verbindung-geprueft.png)

### 2. Fachnachricht vorbereiten

Die Fachdaten kommen aus einer Datei und werden gegen das Schema geprüft.

![Fachnachricht, gültig nach Schema](docs/screenshots/10-fachnachricht-validiert.png)

### 3. Versenden

Leistung, Schema und Region übernimmt FitPoint vom Empfänger.

![Versand: Empfänger und Leistung](docs/screenshots/11-versand-empfaenger.png)

Die Vorschau zeigt vor dem Senden alles, was an den Empfänger geht.

![Versand: Vorschau mit Fachdaten und Anhängen](docs/screenshots/13-versand-vorschau.png)

### 4. Abholen

Die Einreichung wartet bei FIT-Connect. Ihr Protokoll lässt sich ansehen, ohne sie abzurufen.

![Wartende Einreichung mit Protokoll](docs/screenshots/16-wartende-einreichung.png)

Nach dem Abruf liegt sie samt Anhängen in der Inbox und wird angenommen oder abgelehnt.

![Inbox: Einreichung bestätigen](docs/screenshots/19-einreichung.png)

Die Fachdaten erscheinen mit den Feldnamen aus dem Schema.

![Fachdaten in lesbarer Ansicht](docs/screenshots/20-fachdaten-lesbar.png)

Der Absender sieht, dass seine Einreichung angenommen wurde.

![Status und Verlauf beim Absender](docs/screenshots/22-status-beim-absender.png)

## Installation

1. Unter [Releases](https://github.com/apdata/FitPoint/releases) die Datei `FitPoint-<Version>.msi` herunterladen und ausführen. Administratorrechte sind nicht nötig. Das Setup ist nicht signiert, daher kann Windows vor einem unbekannten Herausgeber warnen.
2. FitPoint starten und eine Datenbank anlegen.
3. FitPoint startet in der Simulation. Für die echte Anbindung unter *Einstellungen → Verbindung zu FIT-Connect* umschalten.

Voraussetzung ist Windows 10 oder 11. Die .NET-Laufzeit ist enthalten, die WebView2-Laufzeit wird bei Bedarf installiert. Für die echte Anbindung braucht es einen Zugang zum [Self-Service-Portal von FIT-Connect](https://docs.fitko.de/fit-connect/docs/).

## Selbst bauen

Benötigt werden das .NET SDK in der Version aus `global.json` und Node.js 22 mit npm.

```powershell
dotnet tool restore
cd frontend/fitpoint-ui; npm ci; cd ../..
dotnet build FitPoint.slnx
```

Das Programm liegt danach unter `src/FitPoint.Desktop/bin/Debug/net10.0-windows/FitPoint.exe`. Das Setup baut `installer/build.ps1`.

## Unterstützen

FitPoint ist kostenlos. Wenn es dir hilft, freue ich mich über einen Kaffee:

**[☕ Kauf mir einen Kaffee](https://buymeacoffee.com/apdata)**

Fehler und Wünsche bitte als [Issue](https://github.com/apdata/FitPoint/issues) melden.

## Lizenz

FitPoint steht unter der [European Union Public Licence 1.2 (EUPL-1.2)](LICENSE). Die Lizenzen der mitgelieferten Bibliotheken stehen in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

## Technologie-Stack

- C# und .NET 10, WPF mit WebView2
- ASP.NET Core als lokale API, nur auf dem eigenen Rechner erreichbar
- Entity Framework Core mit SQLite
- FIT-Connect-SDK für .NET (`Fitko.FitConnect.Client`)
- React, TypeScript, Vite, Tailwind CSS und shadcn/ui
- FluentValidation, JsonSchema.Net, Serilog
- WiX Toolset für das Setup

## Stichworte

FIT-Connect, FITKO, Onlinezugangsgesetz, OZG, OZG-Umsetzung, Verwaltungsdigitalisierung, E-Government, EfA (Einer für Alle), Zustellpunkt, Onlinedienst, Fachverfahren, Antrag, Bescheid, Submission API, XÖV, FIM, Ende-zu-Ende-Verschlüsselung, JWE, JWS, öffentliche Verwaltung, Behörde, Sachbearbeitung, Posteingang, Windows, .NET 10, WPF, Open Source, Desktop-Client, German public administration, government gateway client.

## Hinweis

FitPoint ist ein unabhängiges Open-Source-Projekt und steht in keiner Verbindung zur FITKO (Föderale IT-Kooperation), zum Projekt FIT-Connect oder zu einer Behörde. Es wird von diesen weder betrieben noch unterstützt, freigegeben oder geprüft. „FIT-Connect", „FITKO" und weitere genannte Bezeichnungen gehören ihren jeweiligen Inhabern und werden hier ausschließlich beschreibend verwendet, um die unterstützte Schnittstelle zu benennen.
