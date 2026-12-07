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
            <Sparkles size={12} aria-hidden /> EARLY ACCESS
          </p>
          <h1 id="hero-title" className="pr-hero-title">
            <span className="pr-hero-title-line">Momen sederhana,</span>
            <span className="pr-hero-title-accent">lebih seru berdua.</span>
          </h1>
          <p className="pr-hero-lead">
            Temukan companion buat ngopi, nonton, jalan-jalan, atau sekadar ngobrol. Kenalan dulu, lalu
            atur momen seru bareng.
          </p>
          <div className="pr-hero-cta">
            <a className="pr-btn pr-btn--primary pr-btn--lg" href="#hasil">
              Temukan Companion
            </a>
            <Link className="pr-btn pr-btn--ghost pr-btn--lg" to="/#cara-kerja">
              Cara Kerjanya
            </Link>
          </div>
          <p className="pr-hero-early">
            Gratis bergabung selama <strong>Early Access</strong>.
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
