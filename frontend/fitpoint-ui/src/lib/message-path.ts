import type { MessageListItem } from '@/types/api';

/** Detailseite einer Nachricht; Empfangenes liegt unter Inbox, Gesendetes unter Versand. */
export function messagePath(message: Pick<MessageListItem, 'id' | 'direction'>): string {
  return `/${message.direction === 'Incoming' ? 'inbox' : 'compose'}/${message.id}`;
}
