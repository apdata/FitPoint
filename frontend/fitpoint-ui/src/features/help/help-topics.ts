import type { GlossaryKey } from '@/features/help/glossary';

export interface HelpField {
  name: string;
  text: string;
  example?: string;
  /** Fehlt bei reinen Anzeigen und Filtern. */
  need?: 'Pflicht' | 'Optional';
  /** Woher der Wert kommt. */
  source?: string;
}

export interface HelpTopic {
  title: string;
  purpose: string;
  steps?: string[];
  fields: HelpField[];
  terms: GlossaryKey[];
}

const PORTAL = 'Self-Service-Portal';

const serviceField: HelpField = {
  name: 'Leistung (URN)',
  text: 'Verwaltungsleistung, um die es in der Nachricht geht. Der Empfänger muss sie anbieten.',
  example: 'urn:de:fim:leika:leistung:99129052261001',
  need: 'Pflicht',
  source: 'Prüfung des Empfängers oder Leistungskatalog (LeiKa)',
};

const schemaField: HelpField = {
  name: 'Schema der Fachdaten (URI)',
  text: 'Adresse des Schemas, nach dem die Fachdaten aufgebaut sind. Sie muss mit der Angabe des Empfängers übereinstimmen.',
  example: 'https://schema.fim.fitko.net/…',
  need: 'Pflicht',
  source: 'Prüfung des Empfängers oder Betreiber des Schemas',
};

const destinationField: HelpField = {
  name: 'Destination-ID',
  text: 'Eindeutige Kennung des Zustellpunkts.',
  example: '00000000-0000-0000-0000-000000000000',
  need: 'Pflicht',
  source: `${PORTAL}, Seite des Zustellpunkts`,
};

const credentialField: HelpField = {
  name: 'Zugangsdaten',
  text: 'Zugang, mit dem FitPoint diesen Zustellpunkt bei FIT-Connect nutzt. Er muss im Portal dem Zustellpunkt zugeordnet sein und legt die Umgebung fest.',
  need: 'Pflicht',
  source: 'Seite „Zugangsdaten“ in FitPoint',
};

const formatField: HelpField = {
  name: 'Format',
  text: 'JSON oder XML, passend zum Schema.',
  need: 'Pflicht',
};

const dashboard: HelpTopic = {
  title: 'Dashboard',
  purpose:
    'Überblick über neue und gesendete Nachrichten, die Verbindung zu FIT-Connect und Meldungen des Programms.',
  fields: [
    { name: 'Ungelesen', text: 'Eingegangene Nachrichten, die noch niemand geöffnet hat.' },
    {
      name: 'Zu bestätigen',
      text: 'Abgerufene Nachrichten, die Sie noch annehmen oder ablehnen müssen. Bis dahin liegen sie auch noch bei FIT-Connect.',
    },
    { name: 'Empfangen und Versendet', text: 'Anzahl der Nachrichten in dieser Datenbank.' },
    {
      name: 'Fehlgeschlagen',
      text: 'Nachrichten, deren Versand gescheitert ist. Sie lassen sich in der Detailansicht erneut senden.',
    },
    {
      name: 'Verbindung',
      text: 'Ergebnis der letzten Synchronisierung. „Nicht konfiguriert“ heißt: Es gibt noch keinen aktiven Zustellpunkt oder es wurde noch nie abgerufen.',
    },
    { name: 'Systemmeldungen', text: 'Hinweise und Fehler aus dem Abruf, neueste zuerst.' },
  ],
  terms: ['fitConnect', 'deliveryPoint', 'accept', 'mock', 'environments'],
};

const inbox: HelpTopic = {
  title: 'Inbox',
  purpose: 'Hier liegen alle abgerufenen Einreichungen und Antworten.',
  steps: [
    'Neue Nachrichten von FIT-Connect abrufen.',
    'Nachricht anklicken und prüfen.',
    'Nachricht annehmen oder ablehnen.',
  ],
  fields: [
    {
      name: 'Suche',
      text: 'Findet Nachrichten nach Betreff, Leistung oder Zustellpunkt. Submission-ID und Case-ID müssen vollständig eingegeben werden.',
    },
    { name: 'Zustellpunkt', text: 'Zeigt nur Nachrichten an diesen Zustellpunkt.' },
    {
      name: 'Status',
      text: '„Zu bestätigen“ wartet auf Ihre Entscheidung. „Angenommen“ und „Abgelehnt“ sind erledigt.',
    },
    { name: 'Nachrichtentyp', text: 'Zeigt nur Nachrichten zu dieser Leistung.' },
    { name: 'Nur ungelesene', text: 'Blendet bereits geöffnete Nachrichten aus.' },
    {
      name: 'Eingang und Archiv',
      text: 'Archivierte Nachrichten verschwinden aus dem Eingang, bleiben aber gespeichert.',
    },
  ],
  terms: ['submission', 'case', 'accept', 'service'],
};

const catalogs: HelpTopic = {
  title: 'Schemas und Kataloge',
  purpose:
    'Hier liegen Schemas und Codelisten, mit denen FitPoint Fachdaten prüft und lesbar anzeigt, auch ohne Internet.',
  fields: [
    {
      name: 'Adresse des Schemas (URI)',
      text: 'Adresse, unter der Nachrichten das Schema nennen. „Von der Adresse laden“ holt es aus dem Internet. Beim Laden aus einer Datei darf das Feld leer sein, wenn die JSON-Datei eine $id enthält.',
      need: 'Pflicht',
      source: 'Angabe des Empfängers im Versand unter „Prüfen“ oder im Self-Service-Portal',
    },
    {
      name: 'Herkunft',
      text: 'Hinterlegte Schemas nutzt auch das FIT-Connect-SDK beim Senden und Empfangen. Automatisch geladene dienen nur der Prüfung und Anzeige in FitPoint. Das Symbol „Neu laden“ holt das Schema erneut und hinterlegt es.',
    },
    {
      name: 'Codelisten',
      text: 'Klartexte zu Schlüsseln wie „001“. „Codelisten laden“ fragt das FIM-Portal nach den Listen des Schemas; Ihre Fachdaten werden dabei nicht übertragen. Fehlt eine Liste, können Sie sie als Genericode-Datei importieren.',
    },
  ],
  terms: ['schema', 'codeList', 'payload'],
};

const message: HelpTopic = {
  title: 'Nachricht',
  purpose:
    'Zeigt eine Nachricht mit Fachdaten, Anhängen und Kenndaten. Eingegangene Nachrichten nehmen Sie hier an oder lehnen sie ab.',
  fields: [
    {
      name: 'Weitere Einreichung',
      text: 'Öffnet den Versand für denselben Vorgang, zum Beispiel um Unterlagen nachzureichen. Der Empfänger sieht beide Einreichungen unter derselben Case-ID.',
    },
    {
      name: 'Befunde (beim Ablehnen oder Annehmen mit Hinweisen)',
      text: 'Technische Gründe oder Hinweise für den Absender, auch mehrere zugleich und je mit eigener Erläuterung. Fachliche Rückfragen gehören in eine Antwort.',
      need: 'Pflicht',
    },
    {
      name: 'Lesbar / Original',
      text: '„Lesbar“ zeigt Feldnamen und Katalogwerte im Klartext, die Kennungen bleiben daneben stehen. „Original“ zeigt die Fachdaten unverändert. Kopieren, Speichern und Exportieren nehmen immer das Original.',
    },
    {
      name: 'Verlauf bei FIT-Connect',
      text: 'Zeigt alle Ereignisse mit Zeitpunkt und Aussteller: angelegt, übermittelt, angenommen oder abgelehnt, jeweils mit Befunden.',
    },
    {
      name: 'Schema der Antwort (URI)',
      text: 'Schema, das der Absender für Antworten akzeptiert. FitPoint schlägt die angebotenen Schemas vor.',
      need: 'Pflicht',
      source: 'Angabe des Absenders in der Einreichung',
    },
    {
      name: 'Fachdaten der Antwort',
      text: 'Inhalt der Antwort als JSON oder XML, passend zum gewählten Schema.',
      need: 'Pflicht',
    },
    {
      name: 'Lokaler Betreff',
      text: 'Steht nur in FitPoint und wird nicht übertragen.',
      example: 'Antwort: Anzeige Musterstraße',
      need: 'Optional',
    },
    {
      name: 'Befunde der Empfangsprüfung',
      text: 'Auffälligkeiten, die beim Abruf gefunden wurden, zum Beispiel Fachdaten, die nicht zum Schema passen.',
    },
    {
      name: 'Vorgang',
      text: 'Alle Nachrichten mit derselben Case-ID, also Einreichung und Antworten.',
    },
    {
      name: 'Exportieren',
      text: 'Speichert Fachdaten, Metadaten, Kenndaten und Anhänge als ZIP-Datei.',
    },
    { name: 'Löschen', text: 'Entfernt die Nachricht nur aus FitPoint, nicht bei FIT-Connect.' },
  ],
  terms: ['accept', 'submission', 'case', 'payload', 'schema', 'codeList', 'replyChannel'],
};

const compose: HelpTopic = {
  title: 'Versand',
  purpose: 'Hier erstellen und senden Sie Einreichungen an andere Zustellpunkte.',
  steps: [
    'Absender und Empfänger wählen und den Empfänger prüfen.',
    'Angebotene Leistung anklicken; Schema, Format und Region werden übernommen.',
    'Fachdaten eingeben oder laden und validieren.',
    'Mit „Vorschau“ kontrollieren und senden.',
  ],
  fields: [
    {
      name: 'Absender',
      text: 'Eigener Zustellpunkt, von dem gesendet wird. Darunter steht, ob die Nachricht nach TEST, STAGE oder PROD geht oder nur simuliert wird.',
      need: 'Pflicht',
      source: 'Seite „Zustellpunkte“',
    },
    {
      ...destinationField,
      name: 'Empfänger (Destination-ID)',
      text: 'Zustellpunkt, der die Nachricht erhält. Eigene Zustellpunkte stehen in der Liste. „Prüfen“ zeigt, welche Leistungen und Schemas der Empfänger annimmt.',
      source: 'Empfänger',
    },
    {
      name: 'Nach Leistung und Ort suchen',
      text: 'Findet über das Verzeichnis von FIT-Connect den Zustellpunkt, der für eine Leistung an einem Ort zuständig ist.',
      example: '99129052261001 und Hamburg',
    },
    {
      name: 'Nachrichtentyp',
      text: 'Füllt Leistung, Format und Schema aus einer gespeicherten Vorlage.',
      need: 'Optional',
      source: 'Seite „Fachnachrichten“, Reiter „Nachrichtentypen“',
    },
    {
      name: 'Gespeicherte Fachnachricht laden',
      text: 'Übernimmt gespeicherte Fachdaten in das Feld „Fachdaten“.',
      need: 'Optional',
      source: 'Seite „Fachnachrichten“',
    },
    serviceField,
    {
      name: 'Name der Leistung',
      text: 'Lesbare Bezeichnung, die der Empfänger sieht. Ohne Angabe wird die URN übertragen.',
      example: 'Anzeige Erdaufschluss',
      need: 'Optional',
    },
    {
      name: 'Region',
      text: 'Gebiet, für das die Leistung gilt: DE und der amtliche Regionalschlüssel.',
      example: 'DE02 (Hamburg)',
      need: 'Optional',
      source: 'Prüfung des Empfängers',
    },
    {
      name: 'Lokaler Betreff',
      text: 'Hilft beim Wiederfinden in FitPoint und wird nicht übertragen.',
      need: 'Optional',
    },
    formatField,
    schemaField,
    {
      name: 'Fachdaten',
      text: 'Inhalt der Nachricht als JSON oder XML. Eine Datei laden Sie mit „Datei laden“ oder ziehen sie auf das Feld; sie ersetzt den bisherigen Inhalt. „Validieren“ prüft ihn gegen das Schema, „Formatieren“ rückt ihn ein.',
      need: 'Pflicht',
      source: 'Fachverfahren, Datei oder gespeicherte Fachnachricht',
    },
    {
      name: 'Antwortkanal',
      text: 'Wie der Empfänger antworten kann. Über FIT-Connect kommen Antworten in die Inbox, das geht nur mit einem Onlinedienst (Typ C) als Absender. Bei E-Mail, De-Mail, ELSTER, FINK und DeutschlandID erhält der Empfänger nur die Adresse und antwortet außerhalb von FitPoint.',
      need: 'Optional',
    },
    {
      name: 'Öffentlicher PGP-Schlüssel',
      text: 'Damit kann der Empfänger seine E-Mail verschlüsseln. Tragen Sie nie den privaten Schlüssel ein.',
      need: 'Optional',
    },
    {
      name: 'Schema für Antworten (URI)',
      text: 'Schema, in dem Sie Antworten verarbeiten können. Nur beim Antwortkanal FIT-Connect nötig.',
      need: 'Pflicht',
      source: 'Prüfung des Empfängers',
    },
    {
      name: 'Anhänge',
      text: 'Dateien zur Nachricht. Sie lassen sich auf das Formular ziehen, außer auf das Feld „Fachdaten“. FitPoint zeigt, was Absender, Empfänger und FIT-Connect zulassen; mehr als 50 Dateien oder zusammen 50 MB gehen nicht.',
      need: 'Optional',
    },
    {
      name: 'Entwurf speichern',
      text: 'Speichert alles samt Anhängen, auch unvollständig. Nach dem Senden wird der Entwurf gelöscht.',
    },
  ],
  terms: ['deliveryPoint', 'types', 'service', 'schema', 'payload', 'replyChannel', 'environments'],
};

const deliveryPoints: HelpTopic = {
  title: 'Zustellpunkte',
  purpose: 'Liste der Zustellpunkte, mit denen FitPoint sendet und empfängt.',
  steps: [
    'Unter „Zugangsdaten“ Client-ID und Client-Secret hinterlegen.',
    'Zustellpunkt anlegen. Für einen neuen Zustellpunkt der Verwaltung hilft der Schlüssel-Assistent.',
    'Auf der Seite des Zustellpunkts die Verbindung testen.',
  ],
  fields: [
    { name: 'Suche', text: 'Findet Zustellpunkte nach Name oder Destination-ID.' },
    { name: 'Inaktive anzeigen', text: 'Zeigt auch Zustellpunkte, die nicht abgerufen werden.' },
    {
      name: 'Alle abrufen',
      text: 'Holt neue Nachrichten für alle aktiven Zustellpunkte und aktualisiert den Status gesendeter Nachrichten.',
    },
  ],
  terms: ['deliveryPoint', 'types', 'credentials', 'keys', 'portal'],
};

const deliveryPoint: HelpTopic = {
  title: 'Zustellpunkt bearbeiten',
  purpose: 'Stammdaten, Schlüssel und Verbindung eines Zustellpunkts.',
  fields: [
    {
      name: 'Name',
      text: 'Frei wählbar, erscheint nur in FitPoint.',
      example: 'Wasserbehörde Musterstadt',
      need: 'Pflicht',
    },
    destinationField,
    {
      name: 'Typ',
      text: 'Verwaltung (Typ A) empfängt Einreichungen, Onlinedienst (Typ C) sendet sie. Der Typ muss dem im Portal entsprechen.',
      need: 'Pflicht',
      source: PORTAL,
    },
    credentialField,
    {
      name: 'Aktiv',
      text: 'Nur aktive Zustellpunkte werden abgerufen und stehen beim Versand zur Auswahl.',
    },
    {
      name: 'Entschlüsselungsschlüssel (JWK)',
      text: 'Privater Schlüssel, mit dem FitPoint Einreichungen öffnet. Er braucht die Felder „kid“ und „d“ und muss zum öffentlichen Schlüssel im Portal passen. Nur für Typ A.',
      need: 'Pflicht',
      source: 'Schlüsseldatei oder Schlüssel-Assistent',
    },
    {
      name: 'Signaturschlüssel (JWK)',
      text: 'Privater Schlüssel, mit dem FitPoint Annahmen und Ablehnungen unterschreibt. Nur für Typ A.',
      need: 'Pflicht',
      source: 'Schlüsseldatei oder Schlüssel-Assistent',
    },
    {
      name: 'Zertifikat gültig bis',
      text: 'Ablauf des Zertifikats zum Schlüssel. Ab 60 Tagen vorher warnt das Dashboard. Ist das Datum unbekannt, liest „Verbindung testen“ es bei FIT-Connect nach.',
    },
    {
      name: 'Schlüssel erneuern',
      text: 'Öffnet den Assistenten für den Schlüsselwechsel. Der alte Entschlüsselungsschlüssel bleibt für ältere Einreichungen erhalten.',
    },
    {
      name: 'Verbindung testen',
      text: 'Liest die Konfiguration des Zustellpunkts von FIT-Connect. Dort wird nichts verändert.',
    },
    {
      name: 'Anhangsgrenzen',
      text: 'Wie viele und wie große Anhänge FIT-Connect zulässt. Eine andere Grenze lässt sich mit Begründung beantragen; FIT-Connect entscheidet darüber.',
    },
    {
      name: 'Warteschlange bei FIT-Connect',
      text: 'Einreichungen, die noch bei FIT-Connect liegen. „Ansehen“ zeigt Status und Protokoll, ohne die Einreichung abzurufen. Nicht lesbare können Sie hier bewusst ablehnen.',
    },
  ],
  terms: ['deliveryPoint', 'types', 'keys', 'credentials', 'accept', 'portal'],
};

const credentials: HelpTopic = {
  title: 'Zugangsdaten',
  purpose: 'Zugänge, mit denen sich FitPoint bei FIT-Connect anmeldet. Mehrere sind möglich.',
  fields: [
    {
      name: 'Name',
      text: 'Frei wählbar, hilft beim Unterscheiden.',
      example: 'Datenzugriff Test',
      need: 'Pflicht',
    },
    {
      name: 'Umgebung',
      text: 'Umgebung, in der der Zugang angelegt wurde. In einer anderen Umgebung funktioniert er nicht.',
      need: 'Pflicht',
      source: 'Portal, in dem der Zugang angelegt wurde',
    },
    { name: 'Client-ID', text: 'Kennung des Zugangs.', need: 'Pflicht', source: PORTAL },
    {
      name: 'Client-Secret',
      text: 'Geheimnis zum Zugang. FitPoint speichert es verschlüsselt und zeigt es nicht wieder an. Beim Bearbeiten leer lassen, wenn es gleich bleibt.',
      need: 'Pflicht',
      source: `${PORTAL}, beim Anlegen des Zugangs`,
    },
  ],
  terms: ['credentials', 'environments', 'portal'],
};

const portal: HelpTopic = {
  title: 'Zustellpunkte bei FIT-Connect',
  purpose:
    'Zeigt die Zustellpunkte, die bei FIT-Connect zu einem Zugang gehören. Sie lassen sich in FitPoint übernehmen und ohne Portal bearbeiten.',
  steps: [
    'Zugangsdaten wählen.',
    '„Übernehmen“ legt den Zustellpunkt in FitPoint an. Die privaten Schlüssel hinterlegen Sie danach dort.',
    '„Bearbeiten“ ändert Name, Status und Ansprechpartner sofort bei FIT-Connect.',
  ],
  fields: [
    {
      name: 'Zugangsdaten',
      text: 'Zum Anlegen und Bearbeiten braucht der Zugang Verwaltungsrecht.',
      need: 'Pflicht',
      source: 'Reiter „Zugangsdaten“',
    },
    {
      name: 'Status',
      text: 'Nur ein aktiver Zustellpunkt nimmt Einreichungen an. Stilllegen ist endgültig und geht nur im Portal.',
    },
    {
      name: 'Regionen',
      text: 'Amtliche Regionalschlüssel mit vorangestelltem DE. Mehrere durch Komma trennen.',
      example: 'DE02',
    },
  ],
  terms: ['deliveryPoint', 'types', 'credentials', 'keys', 'portal'],
};

const wizard: HelpTopic = {
  title: 'Schlüssel-Assistent',
  purpose:
    'Erzeugt die Schlüssel für einen neuen Zustellpunkt der Verwaltung und führt durch die Einrichtung. Über „Schlüssel erneuern“ tauscht er die Schlüssel eines bestehenden Zustellpunkts.',
  steps: [
    'Schlüssel erzeugen.',
    'Öffentliche Schlüssel im Self-Service-Portal eintragen.',
    'Destination-ID aus dem Portal und Zugangsdaten erfassen.',
    'Verbindung prüfen.',
  ],
  fields: [
    {
      name: 'Name im Zertifikat',
      text: 'Bezeichnung des Zustellpunkts, höchstens 40 Zeichen. Sie steht lesbar im Zertifikat.',
      example: 'Abfallbehörde Musterstadt',
      need: 'Pflicht',
    },
    {
      name: 'Organisation',
      text: 'Name der Behörde oder Firma im Zertifikat, höchstens 64 Zeichen.',
      example: 'Stadt Musterstadt',
      need: 'Optional',
    },
    { name: 'Name', text: 'Name des Zustellpunkts in FitPoint, frei wählbar.', need: 'Pflicht' },
    destinationField,
    credentialField,
    {
      name: 'Verschlüsselung und Signaturprüfung',
      text: 'Die beiden öffentlichen Schlüssel für das Portal. Sie dürfen weitergegeben werden; die privaten bleiben geschützt auf diesem Rechner.',
    },
  ],
  terms: ['keys', 'deliveryPoint', 'portal', 'credentials', 'environments'],
};

const businessMessages: HelpTopic = {
  title: 'Fachnachrichten',
  purpose: 'Sammlung gespeicherter Fachdaten, die Sie beim Versand als Vorlage laden können.',
  fields: [
    { name: 'Suche', text: 'Findet Fachnachrichten nach Name oder Nachrichtentyp.' },
    { name: 'Nachrichtentyp', text: 'Zeigt nur Fachnachrichten dieses Typs.' },
    { name: 'Import', text: 'Lädt Fachdaten aus einer JSON- oder XML-Datei.' },
  ],
  terms: ['payload', 'schema', 'service'],
};

const businessMessage: HelpTopic = {
  title: 'Fachnachricht bearbeiten',
  purpose: 'Fachdaten erfassen, prüfen und als Vorlage speichern.',
  fields: [
    {
      name: 'Name',
      text: 'Bezeichnung der Vorlage.',
      example: 'Anzeige Gartenbrunnen',
      need: 'Pflicht',
    },
    {
      name: 'Nachrichtentyp',
      text: 'Legt Leistung, Format und Schema fest. Ohne Typ prüft „Validieren“ nur den Aufbau als JSON oder XML.',
      need: 'Optional',
      source: 'Reiter „Nachrichtentypen“',
    },
    formatField,
    {
      name: 'Inhalt',
      text: 'Fachdaten als JSON oder XML. Auch unfertige Inhalte lassen sich speichern.',
      need: 'Pflicht',
      source: 'Eingabe oder Datei',
    },
    {
      name: 'Original exportieren',
      text: 'Speichert den Inhalt so, wie er importiert wurde, auch wenn Sie ihn danach geändert haben.',
    },
  ],
  terms: ['payload', 'schema', 'service'],
};

const messageTypes: HelpTopic = {
  title: 'Nachrichtentypen',
  purpose: 'Verbindet eine Leistung mit Format und Schema, damit Sie beides nur einmal angeben.',
  fields: [
    {
      name: 'Name',
      text: 'Bezeichnung des Typs.',
      example: 'Anzeige Erdaufschluss v3',
      need: 'Pflicht',
    },
    formatField,
    serviceField,
    {
      name: 'Name der Leistung',
      text: 'Lesbare Bezeichnung, wird beim Versand übernommen.',
      need: 'Optional',
    },
    { ...schemaField, need: 'Optional' },
    {
      name: 'Schema aus Datei oder „Schema laden“',
      text: 'Speichert das Schema in der Datenbank. Dann funktioniert die Prüfung auch ohne Internet.',
      need: 'Optional',
    },
    { name: 'Beschreibung', text: 'Eigene Notiz.', need: 'Optional' },
  ],
  terms: ['service', 'schema', 'payload'],
};

const settings: HelpTopic = {
  title: 'Einstellungen',
  purpose:
    'Einstellungen dieses Rechners. Sie gelten für alle Datenbanken und stehen nicht in der Datenbank.',
  fields: [
    { name: 'Darstellung', text: 'Hell, dunkel oder wie in Windows eingestellt.' },
    {
      name: 'Automatische Synchronisierung',
      text: 'Ruft Nachrichten regelmäßig ab, solange FitPoint läuft. Angenommen wird dabei nichts.',
    },
    {
      name: 'Synchronisierungsintervall',
      text: 'Abstand zwischen zwei Abrufen, 1 bis 1440 Minuten.',
      example: '15',
      need: 'Pflicht',
    },
    {
      name: 'Windows-Hinweis bei neuen Nachrichten',
      text: 'Meldet neue Einreichungen und Antworten aus dem automatischen Abruf. Der Hinweis nennt nur Anzahl und Zustellpunkt. Ein Klick öffnet FitPoint.',
    },
    {
      name: 'Beim Schließen im Infobereich weiterlaufen',
      text: 'FitPoint ruft dann auch ohne Fenster weiter ab. Öffnen und Beenden geht über das Symbol neben der Uhr.',
    },
    {
      name: 'Log-Level',
      text: 'Wie ausführlich FitPoint Protokoll schreibt. „Information“ genügt im Alltag, „Debug“ hilft bei der Fehlersuche.',
    },
    {
      name: 'Exportverzeichnis',
      text: 'Für spätere Funktionen vorgesehen und derzeit ohne Wirkung.',
      need: 'Optional',
    },
    {
      name: 'Datenbank täglich sichern',
      text: 'Legt einmal am Tag eine Kopie an und behält die letzten zehn automatischen Sicherungen.',
    },
    {
      name: 'Sicherungsverzeichnis',
      text: 'Ordner für Sicherungen. Leer bedeutet: Ordner „Sicherungen“ neben der Datenbank.',
      example: 'D:\\Sicherungen\\FitPoint',
      need: 'Optional',
    },
    {
      name: 'Echte Verbindung zu FIT-Connect',
      text: 'Aus: FitPoint simuliert nur. Ein: Nachrichten gehen wirklich an FIT-Connect. Verwenden Sie für beides getrennte Datenbanken.',
    },
    { name: 'Datenbank wechseln', text: 'Öffnet die Auswahl der Datenbank.' },
  ],
  terms: ['mock', 'environments', 'fitConnect'],
};

const setup: HelpTopic = {
  title: 'Datenbank auswählen',
  purpose:
    'FitPoint speichert Nachrichten, Zustellpunkte und Zugangsdaten in einer Datenbankdatei. Hier wählen Sie, mit welcher Sie arbeiten.',
  fields: [
    { name: 'Zuletzt geöffnet', text: 'Die letzten fünf Datenbanken. Ein Klick öffnet sie.' },
    {
      name: 'Neue Datenbank erstellen',
      text: 'Legt eine leere Datei an. Eine vorhandene Datei wird nie überschrieben.',
      example: 'C:\\Daten\\fitpoint.db',
    },
    {
      name: 'Bestehende Datenbank öffnen',
      text: 'Öffnet eine vorhandene FitPoint-Datenbank. Nach einem Programm-Update fragt FitPoint, bevor es sie aktualisiert.',
    },
    {
      name: 'Verbindung testen',
      text: 'Prüft, ob die Datei eine FitPoint-Datenbank ist. Dabei wird nichts verändert.',
    },
    {
      name: 'Anderer Rechner',
      text: 'Zugangsdaten und Schlüssel sind an Ihr Windows-Konto gebunden. Auf einem anderen Rechner müssen Sie sie neu eingeben.',
    },
  ],
  terms: ['deliveryPoint', 'credentials'],
};

const routes: [RegExp, HelpTopic][] = [
  [/^\/setup/, setup],
  [/^\/(inbox|compose)\/.+/, message],
  [/^\/inbox/, inbox],
  [/^\/compose/, compose],
  [/^\/delivery-points\/credentials/, credentials],
  [/^\/delivery-points\/wizard/, wizard],
  [/^\/delivery-points\/portal/, portal],
  [/^\/delivery-points\/.+/, deliveryPoint],
  [/^\/delivery-points/, deliveryPoints],
  [/^\/message-types\/types/, messageTypes],
  [/^\/message-types\/catalogs/, catalogs],
  [/^\/message-types\/.+/, businessMessage],
  [/^\/message-types/, businessMessages],
  [/^\/settings/, settings],
];

export function helpTopicFor(pathname: string): HelpTopic {
  return routes.find(([pattern]) => pattern.test(pathname))?.[1] ?? dashboard;
}
