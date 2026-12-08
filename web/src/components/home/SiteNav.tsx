import { useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { Menu, X } from 'lucide-react';
import { useAuth } from '../../auth/AuthContext';
import { productCopy } from '../../copy/productCopy';

type NavItem = { label: string; to: string; match: (path: string, hash: string) => boolean };

const NAV: NavItem[] = [
  { label: 'Explore', to: '/', match: (p, h) => p === '/' && (h === '' || h === '#hasil' || h === '#profil') },
  { label: 'Cara Kerja', to: '/#cara-kerja', match: (p, h) => p === '/' && h === '#cara-kerja' },
  { label: 'Keamanan', to: '/#keamanan', match: (p, h) => p === '/' && h === '#keamanan' },
  { label: 'FAQ', to: '/#faq', match: (p, h) => p === '/' && h === '#faq' },
];

export default function SiteNav({ admin }: { admin: boolean }) {
  const { me, logout, loading } = useAuth();
  const { pathname, hash } = useLocation();
  const [open, setOpen] = useState(false);

  useEffect(() => {
    setOpen(false);
  }, [pathname, hash]);

  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setOpen(false);
    };
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [open]);

  const link = (item: NavItem) => (
    <Link
      key={item.label}
      to={item.to}
      className="pr-nav-link"
      aria-current={item.match(pathname, hash) ? 'page' : undefined}
    >
      {item.label}
    </Link>
  );

  const companionLink =
    !me || me.role !== 'Partner' ? (
      <Link
        to="/mitra/daftar"
        className="pr-nav-link"
        aria-current={pathname === '/mitra/daftar' ? 'page' : undefined}
      >
        {productCopy.topNav.becomeCompanion}
      </Link>
    ) : null;

  const authActions = loading ? (
    <span className="pr-nav-muted" aria-live="polite">
      …
    </span>
  ) : me ? (
    <>
      {me.role === 'Admin' && (
        <Link to="/admin" className="pr-nav-link">
          Admin
        </Link>
      )}
      <Link to="/membership" className="pr-nav-link">
        {productCopy.membership.navLabel}
      </Link>
      <Link to="/chat" className="pr-nav-link">
        Chat
      </Link>
      <Link to="/profile" className="pr-nav-link">
        Profil
      </Link>
      <button type="button" className="pr-btn pr-btn--ghost pr-btn--sm" onClick={logout}>
        Keluar
      </button>
    </>
  ) : (
    <>
      <Link to="/login" className="pr-nav-link pr-nav-login">
        Masuk
      </Link>
      <Link to="/register" className="pr-btn pr-btn--primary pr-btn--sm">
        Daftar gratis
      </Link>
    </>
  );

  return (
    <header className={`pr-nav${admin ? ' pr-nav--admin' : ''}`}>
      <div className="pr-nav-inner">
        <Link to="/" className="pr-nav-brand" aria-label="PacaRent, ke beranda">
          <img className="pr-nav-logo" src="/pacarent-logo.png" alt="PacaRent" width={1200} height={395} />
        </Link>

        {admin ? (
          <div className="pr-nav-actions">
            <span className="admin-nav-badge">
              <span className="admin-live-dot" aria-hidden /> Internal admin
            </span>
            <Link to="/" className="pr-nav-link">
              Kembali ke aplikasi
            </Link>
            {me && (
              <button type="button" className="pr-btn pr-btn--ghost pr-btn--sm" onClick={logout}>
                Keluar admin
              </button>
            )}
          </div>
        ) : (
          <>
            <nav className="pr-nav-links" aria-label="Menu utama">
              {NAV.map(link)}
              {companionLink}
            </nav>
            <div className="pr-nav-actions pr-nav-actions--desktop">{authActions}</div>
            {!me && (
              <Link to="/register" className="pr-btn pr-btn--primary pr-btn--sm pr-nav-cta-mobile">
                Daftar gratis
              </Link>
            )}
            <button
              type="button"
              className="pr-nav-toggle"
              aria-expanded={open}
              aria-controls="pr-nav-sheet"
              aria-label={open ? 'Tutup menu' : 'Buka menu'}
              onClick={() => setOpen((v) => !v)}
            >
              {open ? <X size={22} aria-hidden /> : <Menu size={22} aria-hidden />}
            </button>
          </>
        )}
      </div>

      {!admin && open && (
        <div className="pr-nav-sheet" id="pr-nav-sheet">
          <nav aria-label="Menu seluler">
            {NAV.map(link)}
            {companionLink}
          </nav>
          <div className="pr-nav-sheet-actions">{authActions}</div>
        </div>
      )}
    </header>
  );
}
