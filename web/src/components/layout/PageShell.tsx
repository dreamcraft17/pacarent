import type { ReactNode } from 'react';

type Props = {
  title?: string;
  kicker?: string;
  dek?: string;
  children: ReactNode;
  className?: string;
  width?: 'default' | 'narrow' | 'content' | 'wide';
};

export default function PageShell({
  title,
  kicker,
  dek,
  children,
  className = '',
  width = 'default',
}: Props) {
  return (
    <div className={`v3-page v3-page--${width} ${className}`.trim()}>
      {(title || dek) && (
        <header className="v3-page-head">
          {kicker && <p className="v3-kicker">{kicker}</p>}
          {title && <h1>{title}</h1>}
          {dek && <p className="v3-page-dek">{dek}</p>}
        </header>
      )}
      {children}
    </div>
  );
}
