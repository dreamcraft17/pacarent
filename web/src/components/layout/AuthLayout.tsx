import type { LucideIcon } from 'lucide-react';
import type { ReactNode } from 'react';

export type AuthCard = { icon: LucideIcon; title: string; sub: string };

type Props = {
  kicker?: string;
  title: string;
  lead: string;
  bullets: string[];
  art?: string;
  cards?: AuthCard[];
  children: ReactNode;
};

export default function AuthLayout({ kicker, title, lead, bullets, art, cards, children }: Props) {
  const aside = (
      <aside className="v3-auth-aside" aria-label="Manfaat akun">
        {kicker && <p className="v3-kicker">{kicker}</p>}
        <h2>{title}</h2>
        <p className="v3-auth-lead">{lead}</p>
        <ul>
          {bullets.map((b) => (
            <li key={b}>{b}</li>
          ))}
        </ul>
      </aside>
  );
  if (art && cards) {
    return (
      <div className="v3-auth v3-auth--panel">
        <div className="v3-auth-left">
          <a className="v3-auth-logo" href="/" aria-label="PacaRent, ke beranda">
            <img src="/pacarent-logo.png" alt="PacaRent" width={1200} height={395} />
          </a>
          {aside}
          <ul className="v3-auth-cards">
            {cards.map(({ icon: Icon, title: t, sub }) => (
              <li key={t}>
                <span className="v3-auth-card-ico"><Icon size={22} aria-hidden /></span>
                <span><strong>{t}</strong><small>{sub}</small></span>
              </li>
            ))}
          </ul>
          <img className="v3-auth-art" src={art} alt="" width={392} height={342} loading="eager" />
        </div>
        <div className="v3-auth-main">{children}</div>
      </div>
    );
  }
  if (art) {
    return (
      <div className="v3-auth v3-auth--art">
        <img className="v3-auth-art" src={art} alt="" width={382} height={494} loading="eager" />
        <div className="v3-auth-body">
          {aside}
          <div className="v3-auth-main">{children}</div>
        </div>
      </div>
    );
  }
  return (
    <div className="v3-auth">
      {aside}
      <div className="v3-auth-main">{children}</div>
    </div>
  );
}
