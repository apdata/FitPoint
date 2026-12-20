import type { PayloadFormat } from '@/types/api';

/** Format anhand von Dateiendung oder Inhalt erkennen. */
export function detectFormat(fileName: string, content: string): PayloadFormat {
  if (/\.xml$/i.test(fileName)) return 'Xml';
  if (/\.json$/i.test(fileName)) return 'Json';
  return content.trimStart().startsWith('<') ? 'Xml' : 'Json';
}

export type FormatResult = { ok: true; text: string } | { ok: false; error: string };

/** Für die Anzeige eingerückt; ungültiges JSON und XML bleiben unverändert, damit nichts verfälscht wird. */
export function prettyPrint(content: string, format: PayloadFormat | null): string {
  const result = format === 'Json' ? formatJson(content) : null;
  return result?.ok ? result.text : content;
}

/** Rückt JSON bzw. XML ein. Der Inhalt bleibt fachlich gleich; ungültige Eingaben werden nicht verändert. */
export function formatPayload(format: PayloadFormat, content: string): FormatResult {
  return format === 'Xml' ? formatXml(content) : formatJson(content);
}

function formatJson(content: string): FormatResult {
  try {
    return { ok: true, text: JSON.stringify(JSON.parse(content), null, 2) };
  } catch (e) {
    return {
      ok: false,
      error: `Kein gültiges JSON: ${e instanceof Error ? e.message : String(e)}`,
    };
  }
}

function formatXml(content: string): FormatResult {
  const doc = new DOMParser().parseFromString(content, 'application/xml');
  const error = doc.querySelector('parsererror');
  if (error) return { ok: false, error: `Kein wohlgeformtes XML: ${error.textContent ?? ''}` };

  const declaration = /^\s*(<\?xml[^?]*\?>)/.exec(content)?.[1];
  const lines: string[] = declaration ? [declaration] : [];
  doc.childNodes.forEach((node) => writeNode(node, 0, lines));
  return { ok: true, text: lines.join('\n') };
}

function writeNode(node: Node, depth: number, lines: string[]): void {
  const indent = '  '.repeat(depth);
  if (node.nodeType === Node.ELEMENT_NODE) {
    const element = node as Element;
    const attributes = Array.from(element.attributes)
      .map((a) => ` ${a.name}="${escape(a.value, true)}"`)
      .join('');
    const children = Array.from(element.childNodes).filter(
      (c) => !(c.nodeType === Node.TEXT_NODE && (c.textContent ?? '').trim() === ''),
    );
    if (children.length === 0) {
      lines.push(`${indent}<${element.tagName}${attributes}/>`);
    } else if (children.every((c) => c.nodeType === Node.TEXT_NODE)) {
      // Reiner Textinhalt bleibt in einer Zeile und unverändert.
      const text = children.map((c) => escape(c.textContent ?? '', false)).join('');
      lines.push(`${indent}<${element.tagName}${attributes}>${text}</${element.tagName}>`);
    } else {
      lines.push(`${indent}<${element.tagName}${attributes}>`);
      children.forEach((c) => writeNode(c, depth + 1, lines));
      lines.push(`${indent}</${element.tagName}>`);
    }
  } else if (node.nodeType === Node.TEXT_NODE) {
    lines.push(indent + escape((node.textContent ?? '').trim(), false));
  } else if (node.nodeType === Node.CDATA_SECTION_NODE) {
    lines.push(`${indent}<![CDATA[${node.textContent ?? ''}]]>`);
  } else if (node.nodeType === Node.COMMENT_NODE) {
    lines.push(`${indent}<!--${node.textContent ?? ''}-->`);
  } else if (node.nodeType === Node.PROCESSING_INSTRUCTION_NODE) {
    const pi = node as ProcessingInstruction;
    lines.push(`${indent}<?${pi.target} ${pi.data}?>`);
  }
}

function escape(value: string, attribute: boolean): string {
  const text = value.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  return attribute ? text.replace(/"/g, '&quot;') : text;
}

/** Bietet Text als Datei zum Speichern an. */
export function downloadText(text: string, fileName: string, format: PayloadFormat): void {
  const type = format === 'Xml' ? 'application/xml' : 'application/json';
  downloadBlob(new Blob([text], { type }), fileName);
}

/** Bietet Bytes als Datei zum Speichern an. */
export function downloadBlob(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}
