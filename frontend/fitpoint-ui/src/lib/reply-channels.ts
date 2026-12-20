import type { ExternalReplyChannel, ExternalReplyChannelType } from '@/types/api';

/** Bezeichnungen wie in `PublicServiceInfo.replyChannels`. */
export const FIT_CONNECT_CHANNEL = 'FIT-Connect';
export const externalChannelNames: Record<ExternalReplyChannelType, string> = {
  Email: 'E-Mail',
  DeMail: 'De-Mail',
  Elster: 'ELSTER',
  Fink: 'FINK',
  IdBundDeMailbox: 'DeutschlandID-Postfach',
};

export function describeChannel(channel: ExternalReplyChannel): string {
  const name = externalChannelNames[channel.type];
  return `${name}${channel.pgpPublicKey ? ' (mit PGP)' : ''}: ${channel.address}`;
}
