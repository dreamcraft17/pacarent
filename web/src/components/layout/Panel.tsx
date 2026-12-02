import type { ReactNode } from 'react';
import type { LucideIcon } from 'lucide-react';

type Props = {
  title?: string;
  icon?: LucideIcon;
  children: ReactNode;
  className?: string;
};

export default function Panel({ title, icon: Icon, children, className = '' }: Props) {
  return (
    <section className={`v3-panel ${className}`.trim()}>
      {title && (
        <h2 className="v3-panel-title">
          {Icon && <span className="v3-panel-icon" aria-hidden><Icon size={18} /></span>}
          {title}
        </h2>
      )}
      {children}
    </section>
  );
}
