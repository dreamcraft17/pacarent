import { Link } from 'react-router-dom';
import { Heart, ShieldCheck, UserCheck, Users } from 'lucide-react';

const TRUST = [
  { icon: ShieldCheck, label: '18+ aja, bocil minggir' },
  { icon: UserCheck, label: 'Centang Verified = udah lolos cek' },
  { icon: Users, label: 'Ketemuan di tempat rame, no sepi-sepi' },
];

export default function Hero({ showRegister }: { showRegister: boolean }) {
  return (
    <section className="pr-hero" aria-labelledby="hero-title">
      <div className="pr-wrap pr-hero-grid">
        <div className="pr-hero-copy">
          <p className="pr-eyebrow">LAGI GABUT? SINI.</p>
          <h1 id="hero-title">Males jalan sendirian? Cari temen aja.</h1>
          <p className="pr-hero-lead">
            Kondangan, dinner, atau butuh yang dengerin curhat lo? Scroll, chat, kalau cocok baru atur sendiri. Gratis dulu selama Early Access, santuy.
          </p>
          <div className="pr-hero-cta">
            <a className="pr-btn pr-btn--primary pr-btn--lg" href="#profil">
              Cari Temen
            </a>
            <Link className="pr-btn pr-btn--ghost pr-btn--lg" to="/#cara-kerja">
              Gimana sih?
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
              Belum punya akun? <Link to="/register">Daftar gratis, buruan</Link>
            </p>
          )}
        </div>

        <div className="pr-hero-visual" aria-hidden={false}>
          <img className="pr-hero-art" src="/home/hero-cafe.webp" alt="Dua teman ngobrol santai di kafe. Label: Coffee date, Kondangan, Dinner." width={730} height={540} fetchPriority="high" />
          <Heart className="pr-heart pr-heart--a" size={22} aria-hidden fill="currentColor" />
          <Heart className="pr-heart pr-heart--b" size={16} aria-hidden fill="currentColor" />
        </div>
      </div>
    </section>
  );
}
