import logoUrl from '@/assets/logo.svg';

interface LogoProps {
  /** symbol: nur das Zeichen; wordmark: Zeichen mit Schriftzug. */
  variant: 'symbol' | 'wordmark';
  className?: string;
}

export function Logo({ variant, className }: LogoProps) {
  return (
    <svg
      viewBox={variant === 'symbol' ? '0 0 398 448' : '0 0 1017 306'}
      role="img"
      aria-label="FitPoint"
      className={className}
    >
      <use href={`${logoUrl}#${variant}`} />
    </svg>
  );
}
