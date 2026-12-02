import { Link } from 'react-router-dom';
import { ShieldCheck, UserCheck, Users } from 'lucide-react';
import HeroDiscoveryPreview from './HeroDiscoveryPreview';

const TRUST = [
  { icon: ShieldCheck, label: 'Khusus 18+' },
  { icon: UserCheck, label: 'Verified untuk yang lolos cek' },
  { icon: Users, label: 'Ketemuan di tempat umum' },
];

export default function Hero({ showRegister }: { showRegister: boolean }) {
  return (
    <section className="pr-hero" aria-labelledby="hero-title">
      <div className="pr-wrap pr-hero-grid">
        <div className="pr-hero-copy">
          <p className="pr-eyebrow">EARLY ACCESS • COMPANION DISCOVERY</p>
          <h1 id="hero-title">Momen sederhana, lebih seru berdua.</h1>
          <p className="pr-hero-lead">
            Temukan companion yang cocok buat ngopi, nonton, jalan-jalan, atau sekadar ngobrol.
            Kenalan dulu, atur aktivitasmu, dan ciptakan momen yang menyenangkan.
          </p>
          <div className="pr-hero-cta">
            <a className="pr-btn pr-btn--primary pr-btn--lg" href="#hasil">
              Temukan Companion
            </a>
            <Link className="pr-btn pr-btn--ghost pr-btn--lg" to="/#cara-kerja">
              Cara Kerjanya
            </Link>
          </div>
          <p className="pr-hero-early">Gratis bergabung selama Early Access.</p>
          <ul className="pr-trust" aria-label="Komitmen keamanan PacaRent">
            {TRUST.map(({ icon: Icon, label }) => (
              <li key={label}>
                <Icon size={16} aria-hidden /> {label}
              </li>
            ))}
          </ul>
          {showRegister && (
            <p className="pr-hero-note">
              Belum punya akun? <Link to="/register">Daftar gratis</Link>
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
