export function formatDate(value: string): string {
  return new Date(value).toLocaleDateString('de-DE');
}

export function formatDateTime(value: string | null): string {
  return value ? new Date(value).toLocaleString('de-DE') : '–';
}
