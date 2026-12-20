import type { PayloadFormat } from '@/types/api';

export type TokenKind = 'key' | 'string' | 'number' | 'literal' | 'tag' | 'comment' | 'plain';

export interface Token {
  kind: TokenKind;
  text: string;
}

// Die Inhalte stammen von fremden Absendern. Deshalb passt jedes Muster auch auf offene Enden (fehlendes
// Anführungszeichen usw.): So wird nie zurückgesprungen und die Laufzeit bleibt linear.
const json =
  /(?<string>"(?:[^"\\]|\\[\s\S]?)*"?)|(?<number>-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|(?<word>[A-Za-z_]+)/g;

const xml =
  /(?<comment><!--[\s\S]*?(?:-->|$)|<\?[\s\S]*?(?:\?>|$)|<!\[CDATA\[[\s\S]*?(?:\]\]>|$))|(?<tag><\/?[\w:.-]+|\/?>)|(?<word>[\w:.-]+)|(?<string>(?<==)(?:"[^"]*"?|'[^']*'?))/g;

const jsonKeyEnd = /\s*:/y;
const xmlKeyEnd = /=["']/y;

/** Zerlegt JSON oder XML zum Einfärben. Aneinandergehängt ergeben die Teile immer genau den Eingabetext. */
export function tokenize(format: PayloadFormat, text: string): Token[] {
  const isXml = format === 'Xml';
  const keyEnd = isXml ? xmlKeyEnd : jsonKeyEnd;
  const tokens: Token[] = [];
  let plainStart = 0;
  for (const match of text.matchAll(isXml ? xml : json)) {
    const end = match.index + match[0].length;
    const { word, string, number, tag } = match.groups ?? {};
    let kind: TokenKind;
    keyEnd.lastIndex = end;
    if ((isXml ? word : string) !== undefined && keyEnd.test(text)) kind = 'key';
    else if (word !== undefined) {
      if (isXml || !/^(?:true|false|null)$/.test(word)) continue; // gehört zum einfachen Text
      kind = 'literal';
    } else if (string !== undefined) kind = 'string';
    else if (number !== undefined) kind = 'number';
    else kind = tag === undefined ? 'comment' : 'tag';

    if (match.index > plainStart) {
      tokens.push({ kind: 'plain', text: text.slice(plainStart, match.index) });
    }
    tokens.push({ kind, text: match[0] });
    plainStart = end;
  }
  if (plainStart < text.length) tokens.push({ kind: 'plain', text: text.slice(plainStart) });
  return tokens;
}
