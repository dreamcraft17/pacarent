import { Link } from 'react-router-dom';
import { ShieldCheck, UserCheck, Users } from 'lucide-react';
import HeroDiscoveryPreview from './HeroDiscoveryPreview';

const TRUST = [
  { icon: ShieldCheck, label: 'Khusus 18+' },
  { icon: UserCheck, label: 'Badge Verified untuk profil yang lolos cek' },
  { icon: Users, label: 'Ketemuan di tempat umum' },
];

export default function Hero({ showRegister }: { showRegister: boolean }) {
  return (
    <section className="pr-hero" aria-labelledby="hero-title">
      <div className="pr-wrap pr-hero-grid">
        <div className="pr-hero-copy">
          <p className="pr-eyebrow">COMPANION BOOKING</p>
          <h1 id="hero-title">Males jalan sendirian? Cari teman kencanmu di PacaRent.</h1>
          <p className="pr-hero-lead">
            Temukan companion yang cocok untuk menemani dinner, nonton, jalan-jalan, atau aktivitas favoritmu.
            Discover → chat → atur date → ketemu. Soal harga: diskusi antar kalian di chat — PacaRent tidak ikut urus.
          </p>
          <div className="pr-hero-cta">
            <a className="pr-btn pr-btn--primary pr-btn--lg" href="#hasil">
              Cari Teman Kencan
            </a>
            <Link className="pr-btn pr-btn--ghost pr-btn--lg" to="/#cara-kerja">
              How It Works
            </Link>
          </div>
          <ul className="pr-trust" aria-label="Komitmen keamanan PacaRent">
            {TRUST.map(({ icon: Icon, label }) => (
              <li key={label}>
                <Icon size={16} aria-hidden /> {label}
              </li>
            ))}
          </ul>
          {showRegister && (
            <p className="pr-hero-note">
              Belum punya akun? <Link to="/register">Daftar gratis (Early Access)</Link>
            </p>
          )}
        </div>

        <div className="pr-hero-visual">
          <HeroDiscoveryPreview />
        </div>
      </div>
    </section>
  );
}
