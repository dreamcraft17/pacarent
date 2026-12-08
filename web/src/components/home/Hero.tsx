import { Link } from 'react-router-dom';
import { HeartHandshake, MapPin, ShieldCheck, Sparkles } from 'lucide-react';
import HeroDiscoveryPreview from './HeroDiscoveryPreview';

const TRUST = [
  { icon: ShieldCheck, label: 'Khusus 18+' },
  { icon: HeartHandshake, label: 'Saling menghargai' },
  { icon: MapPin, label: 'Ketemuan di tempat umum' },
];

export default function Hero({ showRegister: _showRegister }: { showRegister: boolean }) {
  return (
    <section className="pr-hero pr-hero--bold" aria-labelledby="hero-title">
      <div className="pr-wrap pr-hero-grid">
        <div className="pr-hero-copy">
          <p className="pr-early-pill">
            <Sparkles size={12} aria-hidden /> EARLY ACCESS · MASIH GRATIS
          </p>
          <h1 id="hero-title" className="pr-hero-title">
            <span className="pr-hero-title-line">Gabut sendirian?</span>
            <span className="pr-hero-title-accent">Gas bareng aja.</span>
          </h1>
          <p className="pr-hero-lead">
            Cari companion buat ngopi, nonton, kondangan, atau ngabisin weekend. Chat dulu, vibes cocok
            baru atur. No pressure.
          </p>
          <div className="pr-hero-cta">
            <a className="pr-btn pr-btn--primary pr-btn--lg" href="#hasil">
              Cari Companion
            </a>
            <Link className="pr-btn pr-btn--ghost pr-btn--lg" to="/#cara-kerja">
              Gimana caranya?
            </Link>
          </div>
          <p className="pr-hero-early">
            Early Access masih <strong>gratis</strong>.
          </p>
          <ul className="pr-trust pr-trust--inline" aria-label="Komitmen keamanan PacaRent">
            {TRUST.map(({ icon: Icon, label }) => (
              <li key={label}>
                <Icon size={15} aria-hidden /> {label}
              </li>
            ))}
          </ul>
        </div>

        <div className="pr-hero-visual">
          <HeroDiscoveryPreview />
        </div>
      </div>
    </section>
  );
}
