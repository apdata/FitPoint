/** Begriffe, die auf mehreren Seiten vorkommen. */
export const glossary = {
  fitConnect: {
    term: 'FIT-Connect',
    text: 'Zustelldienst der öffentlichen Verwaltung. Er nimmt verschlüsselte Nachrichten entgegen und hält sie bereit, bis der Empfänger sie abholt.',
  },
  deliveryPoint: {
    term: 'Zustellpunkt (Destination)',
    text: 'Elektronischer Briefkasten bei FIT-Connect. Er hat eine eindeutige Destination-ID und wird im Self-Service-Portal angelegt.',
  },
  types: {
    term: 'Typ A und Typ C',
    text: 'Typ A ist ein Zustellpunkt der Verwaltung: Er empfängt Einreichungen und beantwortet sie. Typ C ist ein Onlinedienst: Er sendet Einreichungen und empfängt Antworten.',
  },
  submission: {
    term: 'Einreichung (Submission)',
    text: 'Eine Nachricht an die Verwaltung, zum Beispiel ein Antrag. Sie besteht aus Fachdaten, Metadaten und Anhängen und hat eine Submission-ID.',
  },
  case: {
    term: 'Vorgang (Case-ID)',
    text: 'Klammer um eine Einreichung und alles, was dazugehört, zum Beispiel die Antworten. Alle Nachrichten eines Vorgangs haben dieselbe Case-ID.',
  },
  service: {
    term: 'Leistung (URN)',
    text: 'Kennung der Verwaltungsleistung, um die es geht. Sie endet auf den 14-stelligen Leistungsschlüssel aus dem Leistungskatalog (LeiKa), zum Beispiel urn:de:fim:leika:leistung:99129052261001.',
  },
  schema: {
    term: 'Schema',
    text: 'Bauplan der Fachdaten. Er legt fest, welche Felder es gibt und welche Werte erlaubt sind. Das Schema wird durch eine Adresse (URI) benannt und muss beim Empfänger für die Leistung hinterlegt sein.',
  },
  payload: {
    term: 'Fachdaten',
    text: 'Der eigentliche Inhalt der Nachricht als JSON oder XML, aufgebaut nach dem Schema.',
  },
  replyChannel: {
    term: 'Rückkanal',
    text: 'Weg, auf dem der Empfänger antworten darf. Beim Rückkanal „FIT-Connect“ kommt die Antwort verschlüsselt in FitPoint an. Der Empfänger muss ihn für die Leistung anbieten.',
  },
  accept: {
    term: 'Annehmen und Ablehnen',
    text: 'Annehmen bestätigt, dass die Nachricht vollständig und lesbar angekommen ist. Das ist keine Entscheidung über den Antrag. Nach dem Annehmen oder Ablehnen verlässt die Nachricht die Warteschlange bei FIT-Connect; beides lässt sich nicht rückgängig machen.',
  },
  credentials: {
    term: 'Zugangsdaten (Client-ID und Client-Secret)',
    text: 'Benutzername und Kennwort des Programms bei FIT-Connect. Sie gelten nur in einer Umgebung.',
  },
  environments: {
    term: 'TEST, STAGE und PROD',
    text: 'Getrennte Umgebungen von FIT-Connect. TEST und STAGE sind zum Ausprobieren, PROD ist der echte Betrieb mit echten Empfängern.',
  },
  mock: {
    term: 'Mock-Modus',
    text: 'FitPoint simuliert FIT-Connect auf dem eigenen Rechner. Nachrichten verlassen den Rechner nicht.',
  },
  keys: {
    term: 'Schlüssel',
    text: 'Mit dem öffentlichen Schlüssel verschlüsseln Absender ihre Nachrichten, nur der private Schlüssel kann sie öffnen. Ein zweites Schlüsselpaar unterschreibt Annahmen und Ablehnungen. Private Schlüssel gehören niemals ins Portal.',
  },
  codeList: {
    term: 'Codeliste',
    text: 'Verzeichnis erlaubter Werte mit Klartext, zum Beispiel 001 = Bohrgreifer. In den Fachdaten steht nur der Schlüssel. Die Listen veröffentlicht das FIM-Portal (Föderales Informationsmanagement).',
  },
  portal: {
    term: 'Self-Service-Portal',
    text: 'Webseite von FIT-Connect, auf der Zustellpunkte, Schlüssel und Zugangsdaten verwaltet werden.',
  },
} satisfies Record<string, { term: string; text: string }>;

export type GlossaryKey = keyof typeof glossary;
