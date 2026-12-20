import { cva, type VariantProps } from 'class-variance-authority';
import type { ReactNode } from 'react';

const badgeVariants = cva(
  'inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium',
  {
    variants: {
      tone: {
        success: 'bg-green-500/15 text-green-700 dark:text-green-400',
        warning: 'bg-amber-500/15 text-amber-700 dark:text-amber-400',
        danger: 'bg-red-500/15 text-red-700 dark:text-red-400',
        neutral: 'bg-slate-500/15 text-slate-700 dark:text-slate-300',
        primary: 'bg-primary/15 text-accent-foreground',
      },
    },
    defaultVariants: { tone: 'neutral' },
  },
);

export type StatusTone = NonNullable<VariantProps<typeof badgeVariants>['tone']>;

interface StatusBadgeProps {
  tone?: StatusTone;
  children: ReactNode;
}

export function StatusBadge({ tone, children }: StatusBadgeProps) {
  return <span className={badgeVariants({ tone })}>{children}</span>;
}
