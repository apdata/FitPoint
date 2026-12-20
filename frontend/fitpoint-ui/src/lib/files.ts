import type { AttachmentLimit, SendAttachment } from '@/types/api';

/** Grenzen wie in der API (SendMessageRequestValidator). */
export const MAX_ATTACHMENT_TOTAL_BYTES = 50 * 1024 * 1024;
export const MAX_ATTACHMENT_COUNT = 50;

/** Grenzen von FitPoint, verschärft durch die von FIT-Connect, soweit bekannt. */
export function effectiveLimit(limit: AttachmentLimit | undefined): AttachmentLimit {
  const own = {
    maxCount: MAX_ATTACHMENT_COUNT,
    maxFileBytes: MAX_ATTACHMENT_TOTAL_BYTES,
    maxTotalBytes: MAX_ATTACHMENT_TOTAL_BYTES,
  };
  if (!limit) return own;
  return {
    maxCount: Math.min(own.maxCount, limit.maxCount),
    maxFileBytes: Math.min(own.maxFileBytes, limit.maxFileBytes),
    maxTotalBytes: Math.min(own.maxTotalBytes, limit.maxTotalBytes),
  };
}

export function formatSize(bytes: number): string {
  if (bytes < 1024) return `${String(bytes)} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / 1024 / 1024).toFixed(1)} MB`;
}

/** Dateiinhalt als Base64 (ohne „data:…;base64,“-Präfix). */
function readAsBase64(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      const url = typeof reader.result === 'string' ? reader.result : ''; // readAsDataURL liefert Text
      resolve(url.slice(url.indexOf(',') + 1));
    };
    reader.onerror = () =>
      reject(reader.error ?? new Error(`„${file.name}“ konnte nicht gelesen werden.`));
    reader.readAsDataURL(file);
  });
}

/** Liest gewählte Dateien in der Form, in der die API Anhänge erwartet. */
export function readAttachments(files: File[]): Promise<SendAttachment[]> {
  return Promise.all(
    files.map(async (f) => ({
      fileName: f.name,
      mimeType: f.type || null,
      content: await readAsBase64(f),
    })),
  );
}

/** Macht aus gespeicherten Anhängen wieder Dateien, z. B. beim Öffnen eines Entwurfs. */
export function toFiles(attachments: SendAttachment[]): File[] {
  return attachments.map((a) => {
    const bytes = Uint8Array.from(atob(a.content), (c) => c.charCodeAt(0));
    return new File([bytes], a.fileName, { type: a.mimeType ?? '' });
  });
}

/**
 * Verhindert, dass eine außerhalb einer Ablagefläche fallengelassene Datei die Seite ersetzt
 * (WebView2 würde sie sonst öffnen).
 */
export function preventFileNavigation(): void {
  const block = (e: DragEvent) => {
    if (e.dataTransfer?.types.includes('Files')) e.preventDefault();
  };
  window.addEventListener('dragover', block);
  window.addEventListener('drop', block);
}
