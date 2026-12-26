import { useEffect, useRef, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import {
  BadgeCheck,
  CalendarHeart,
  ChevronDown,
  ChevronRight,
  Coffee,
  Heart,
  IdCard,
  Lock,
  MapPin,
  MessageCircle,
  Play,
  Search,
  ShieldCheck,
  ShieldOff,
  Sparkles,
  Star,
  Users,
  X,
  Zap,
} from 'lucide-react';
import { apiAssetUrl } from '../../api/client';
import { SAMPLE_COMPANIONS } from '../../data/sampleCompanions';
import { trackBookingStarted, trackDiscoveryAction } from '../../lib/analytics';
import { setBookingSource } from '../../lib/viewport';
import type { Partner } from './TalentCard';

/* Homepage "ref" — mengikuti desain referensi (pink hero, explore, cara kerja pink, aman, FAQ, CTA).
   Gaya + animasi: styles/v3/12-home-ref.css (.hr-*). */

export type Filters = { category: string; city: string; gender: string };
type Option = { value: string; label: string };

/** Munculkan elemen pelan saat masuk viewport. */
function Reveal({ children, className = '', delay = 0 }: { children: ReactNode; className?: string; delay?: number }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const el = ref.current;
    if (!el) return;
    if (typeof IntersectionObserver === 'undefined') {
      el.classList.add('is-in');
      return;
    }
    const io = new IntersectionObserver(
      ([entry]) => {
        if (entry.isIntersecting) {
          el.classList.add('is-in');
          io.disconnect();
        }
      },
      { threshold: 0.15 },
    );
    io.observe(el);
    return () => io.disconnect();
  }, []);
  return (
    <div ref={ref} className={`hr-reveal ${className}`} style={{ transitionDelay: `${delay}ms` }}>
      {children}
    </div>
  );
}

/* ---------- Hero ---------- */

export function RefHero({ loggedIn }: { loggedIn: boolean }) {
  const [alya, raka, luna] = SAMPLE_COMPANIONS;
  return (
    <section className="hr-hero" aria-labelledby="hr-h1">
      <div className="hr-wrap hr-hero-grid">
        <div className="hr-hero-copy">
          <p className="hr-pill hr-rise" style={{ animationDelay: '0ms' }}>
            <Zap size={13} aria-hidden /> Early Access · Masih gratis
          </p>
          <h1 id="hr-h1" className="hr-h1 hr-rise" style={{ animationDelay: '80ms' }}>
            Gabut sendirian? Gas bareng aja.
          </h1>
          <p className="hr-lead hr-rise" style={{ animationDelay: '160ms' }}>
            Cari yang nemenin buat ngopi, nonton, kondangan, atau ngabisin weekend. Chat dulu, vibes cocok baru
            atur. No pressure, no drama.
          </p>
          <div className="hr-cta hr-rise" style={{ animationDelay: '240ms' }}>
            <a className="hr-btn hr-btn--white" href="#hasil">
              Gas cari companion <span aria-hidden>→</span>
            </a>
            <a className="hr-btn hr-btn--line" href="#cara-kerja">
              <Play size={14} fill="currentColor" aria-hidden /> Gimana caranya?
            </a>
          </div>
          <p className="hr-trust hr-rise" style={{ animationDelay: '320ms' }}>
            <span className="hr-avatars" aria-hidden>
              {[alya, raka, luna].map((s) => (
                <img key={s.id} src={s.moodImage} alt="" width={36} height={36} />
              ))}
            </span>
            <span>
              <strong>{loggedIn ? 'Welcome back' : '18+ only'}</strong>
              <small>Ketemu di tempat rame · Chat doang juga oke</small>
            </span>
          </p>
        </div>

        <div className="hr-stage" role="img" aria-label="Ilustrasi profil demo companion, bukan pengguna nyata">
          <div className="hr-card hr-card--l" aria-hidden>
            <img src={raka.moodImage} alt="" width={240} height={320} />
          </div>
          <div className="hr-card hr-card--r" aria-hidden>
            <img src={luna.moodImage} alt="" width={240} height={320} />
          </div>
          <div className="hr-phone" aria-hidden>
            <img src={alya.moodImage} alt="" width={320} height={460} />
            <div className="hr-phone-shade">
              <p className="hr-phone-name">
                {alya.displayName}, {alya.ageHint} <BadgeCheck size={20} fill="#ffb52e" color="#fff" />
              </p>
              <p className="hr-phone-city">
                <MapPin size={14} /> {alya.city}
              </p>
              <ul className="hr-tags">
                <li>Coffee</li>
                <li>Dinner</li>
                <li>Travel</li>
              </ul>
            </div>
            <div className="hr-actions">
              <span className="hr-act">
                <X size={20} />
              </span>
              <span className="hr-act hr-act--heart">
                <Heart size={26} fill="currentColor" />
              </span>
              <span className="hr-act hr-act--star">
                <Star size={20} />
              </span>
            </div>
          </div>
          <span className="hr-bubble" aria-hidden>
            <Coffee size={16} /> Ngopi yuk!
          </span>
          <span className="hr-spark" aria-hidden>
            <i />
            <i />
            <i />
          </span>
          <p className="hr-demo-note" aria-hidden>
            Preview doang, bukan orang beneran.
          </p>
        </div>
      </div>
    </section>
  );
}

/* ---------- Explore ---------- */

function LiveCard({ p }: { p: Partner }) {
  const src = apiAssetUrl(p.photoUrl);
  const tags = p.categories.slice(0, 2).map((c) => (c.toLowerCase() === 'sewa pacar' ? 'Teman jalan' : c));
  return (
    <Link
      className="hr-pcard"
      to={`/mitra/${p.id}`}
      onClick={() => {
        setBookingSource('browse');
        trackDiscoveryAction('profile_open');
        trackBookingStarted('browse', p.id);
      }}
    >
      {src ? <img src={src} alt="" loading="lazy" decoding="async" /> : <div className="hr-pcard-ph" aria-hidden />}
      <span className="hr-heart" aria-hidden>
        <Heart size={18} />
      </span>
      <div className="hr-pcard-shade">
        <h3>
          {p.fullName}
          {p.verified && <BadgeCheck size={18} fill="#ffb52e" color="#fff" aria-label="Verified" />}
        </h3>
        <p>
          <MapPin size={12} aria-hidden /> {p.city}
        </p>
        <ul className="hr-tags">
          {tags.map((t) => (
            <li key={t}>{t}</li>
          ))}
        </ul>
      </div>
    </Link>
  );
}

type ExploreProps = {
  filters: Filters;
  categoryOptions: Option[];
  cityOptions: Option[];
  genderOptions: Option[];
  partners: Partner[];
  loading: boolean;
  loadError: boolean;
  hasFilter: boolean;
  onChange: (next: Filters) => void;
  onReset: () => void;
  onRetry: () => void;
};

function Select({
  label,
  value,
  options,
  onChange,
  icon,
  dark,
}: {
  label: string;
  value: string;
  options: Option[];
  onChange: (v: string) => void;
  icon: ReactNode;
  dark?: boolean;
}) {
  return (
    <label className={`hr-select${dark ? ' hr-select--dark' : ''}`}>
      <span className="hr-sr">{label}</span>
      {icon}
      <select value={value} onChange={(e) => onChange(e.target.value)}>
        {options.map((o) => (
          <option key={o.value || 'all'} value={o.value}>
            {o.label}
          </option>
        ))}
      </select>
      <ChevronDown size={16} aria-hidden />
    </label>
  );
}

export function RefExplore(p: ExploreProps) {
  const { filters, onChange } = p;
  return (
    <section className="hr-explore" id="hasil" aria-labelledby="hr-explore-title">
      <div className="hr-wrap">
        <Reveal className="hr-explore-head">
          <div>
            <h2 id="hr-explore-title" className="hr-h2">
              Siapa yang vibes-nya nyambung?
            </h2>
            <p className="hr-sub">Scroll, pilih yang match, chat dulu. Fokus ke aktivitas &amp; vibe — bukan harga.</p>
          </div>
          <div className="hr-filters" id="profil">
            <Select
              dark
              label="Aktivitas"
              value={filters.category}
              options={p.categoryOptions}
              onChange={(v) => onChange({ ...filters, category: v })}
              icon={<Sparkles size={15} aria-hidden />}
            />
            <Select
              label="Kota"
              value={filters.city}
              options={p.cityOptions}
              onChange={(v) => onChange({ ...filters, city: v })}
              icon={<MapPin size={15} aria-hidden />}
            />
            <Select
              label="Gender"
              value={filters.gender}
              options={p.genderOptions}
              onChange={(v) => onChange({ ...filters, gender: v })}
              icon={<Users size={15} aria-hidden />}
            />
            <a className="hr-search" href="#hasil" aria-label="Cari" onClick={(e) => e.preventDefault()}>
              <Search size={17} aria-hidden />
            </a>
          </div>
        </Reveal>

        {p.loadError && (
          <div className="hr-alert" role="alert">
            <p>Servernya lagi nggak nyambung. Coba lagi ya.</p>
            <button type="button" className="hr-btn hr-btn--ink hr-btn--sm" onClick={p.onRetry}>
              Coba lagi
            </button>
          </div>
        )}

        {p.loading && (
          <div className="hr-grid" aria-busy="true" aria-label="Lagi muat profil">
            {[0, 1, 2, 3, 4].map((i) => (
              <div key={i} className="hr-skel" />
            ))}
          </div>
        )}

        {!p.loading && !p.loadError && p.partners.length > 0 && (
          <div className="hr-grid">
            {p.partners.map((x, i) => (
              <Reveal key={x.id} delay={Math.min(i, 4) * 70}>
                <LiveCard p={x} />
              </Reveal>
            ))}
          </div>
        )}

        {!p.loading && !p.loadError && p.partners.length === 0 && !p.hasFilter && (
          <>
            <div className="hr-grid">
              {SAMPLE_COMPANIONS.map((s, i) => (
                <Reveal key={s.id} delay={i * 70}>
                  <div className="hr-pcard hr-pcard--sample">
                    <img src={s.moodImage} alt="" loading="lazy" decoding="async" />
                    <span className="hr-demo-badge">Contoh tampilan</span>
                    <div className="hr-pcard-shade">
                      <h3>
                        {s.displayName}, {s.ageHint}
                      </h3>
                      <p>
                        <MapPin size={12} aria-hidden /> {s.city}
                      </p>
                      <ul className="hr-tags">
                        {s.activities.map((a) => (
                          <li key={a}>{a}</li>
                        ))}
                      </ul>
                    </div>
                  </div>
                </Reveal>
              ))}
            </div>
            <p className="hr-note" role="note">
              Ini preview doang. Belum ada companion live. Daftar dulu biar nanti bisa nemu yang match.
            </p>
          </>
        )}

        {!p.loading && !p.loadError && p.partners.length === 0 && p.hasFilter && (
          <div className="hr-empty">
            <h3>Belum ada yang match</h3>
            <p>Ganti filter atau reset, terus gas lagi.</p>
            <button type="button" className="hr-btn hr-btn--ink" onClick={p.onReset}>
              Reset filter
            </button>
          </div>
        )}
      </div>
    </section>
  );
}

/* ---------- Cara kerja ---------- */

const STEPS = [
  { icon: Search, title: 'Scroll & pilih' },
  { icon: MessageCircle, title: 'Chat dulu' },
  { icon: CalendarHeart, title: 'Atur bareng' },
  { icon: Star, title: 'Gas ketemu' },
];

export function RefSteps() {
  return (
    <section className="hr-steps" id="cara-kerja" aria-labelledby="hr-steps-title">
      <div className="hr-steps-deco" aria-hidden>
        <span className="hr-steps-blob hr-steps-blob--tl" />
        <span className="hr-steps-blob hr-steps-blob--br" />
        <Heart className="hr-steps-heart hr-steps-heart--lg" fill="currentColor" />
        <Heart className="hr-steps-heart hr-steps-heart--sm" fill="currentColor" />
        <Heart className="hr-steps-heart hr-steps-heart--r" fill="currentColor" />
      </div>
      <div className="hr-wrap hr-steps-grid">
        <Reveal>
          <h2 id="hr-steps-title" className="hr-steps-title">
            Gimana caranya?
            <span className="hr-steps-kicker">
              Simpel!
              <span className="hr-steps-burst" aria-hidden>
                <i />
                <i />
                <i />
              </span>
            </span>
          </h2>
          <p>Empat langkah. Chat dulu, ketemu kalau sama-sama gas. Nggak wajib.</p>
        </Reveal>
        <ol className="hr-steps-list">
          {STEPS.map((s, i) => (
            <li key={s.title}>
              <Reveal delay={i * 110}>
                <span className="hr-step-ico">
                  <s.icon size={28} strokeWidth={2.15} aria-hidden />
                  <b>{i + 1}</b>
                  {i === STEPS.length - 1 && (
                    <span className="hr-steps-burst hr-steps-burst--step" aria-hidden>
                      <i />
                      <i />
                      <i />
                    </span>
                  )}
                </span>
                <span className="hr-step-name">{s.title}</span>
                {i < STEPS.length - 1 && (
                  <span className="hr-step-link" aria-hidden>
                    <span className="hr-step-arrow">
                      <ChevronRight size={12} strokeWidth={2.6} />
                    </span>
                  </span>
                )}
              </Reveal>
            </li>
          ))}
        </ol>
      </div>
      <svg className="hr-steps-wave" viewBox="0 0 1440 56" preserveAspectRatio="none" aria-hidden>
        <path d="M0 22C160 54 340 56 520 34 700 12 860 0 1040 16c180 16 280 36 400 18V56H0Z" />
      </svg>
    </section>
  );
}

/* ---------- Keamanan ---------- */

const SAFE = [
  { icon: IdCard, title: 'Badge Verified', body: 'Yang lolos cek dapet badge. Bukan jaminan sempurna, tapi ada proses.' },
  { icon: Lock, title: 'Privasi lo dihormati', body: 'Chat & data nggak buat dijual. Nggak nyaman? Block / report.' },
  { icon: ShieldOff, title: 'Aturan jelas', body: 'No intim, no tipu-tipu, no toxic. Melanggar? Bisa kena banned.' },
];

export function RefSafety() {
  return (
    <section className="hr-safety" id="keamanan" aria-labelledby="hr-safety-title">
      <div className="hr-wrap hr-safety-grid">
        <Reveal className="hr-safety-intro">
          <span className="hr-shield" aria-hidden>
            <ShieldCheck size={44} />
          </span>
          <div>
            <h2 id="hr-safety-title" className="hr-h2">
              Safety dulu, baru vibes.
            </h2>
            <p>
              Seru boleh, tapi consent &amp; tempat rame non-negotiable. Nggak nyaman? Cabut aja.{' '}
              <Link to="/aturan">Baca aturan</Link>
            </p>
          </div>
        </Reveal>
        <ul className="hr-safe-cards">
          {SAFE.map((s, i) => (
            <Reveal key={s.title} delay={i * 100}>
              <li>
                <s.icon size={26} aria-hidden />
                <strong>{s.title}</strong>
                <span>{s.body}</span>
              </li>
            </Reveal>
          ))}
        </ul>
      </div>
    </section>
  );
}

/* ---------- FAQ ---------- */

const FAQS = [
  {
    q: 'PacaRent itu apa sih?',
    a: 'Tempat cari companion 18+ buat ngopi, nonton, kondangan, jalan, atau ngobrol. Chat dulu, atur bareng kalau vibes cocok.',
  },
  {
    q: 'Mau ketemu, caranya gimana?',
    a: 'Pilih profil, sapa di chat, spill rencana (ngapain / kapan / di mana). Kalau dua-duanya gas, ketemu di tempat rame.',
  },
  {
    q: 'Aman nggak?',
    a: '18+ only, first meet di tempat rame, ada report & block. Chat doang juga oke — nggak wajib ketemu.',
  },
  {
    q: 'Ada yang dilarang?',
    a: 'Ada. Layanan intim, pemaksaan, tipu-tipu, dan ilegal = banned. Melanggar bisa kena batasan akun.',
  },
  {
    q: 'Bayarannya gimana?',
    a: 'Early Access fitur inti gratis. Kita nggak proses bayar antar user dan nggak nentuin harga. Urusan uang? Antar kalian di luar app.',
  },
];

export function RefFaq() {
  return (
    <section className="hr-faq" id="faq" aria-labelledby="hr-faq-title">
      <div className="hr-wrap hr-faq-grid">
        <Reveal>
          <h2 id="hr-faq-title" className="hr-h2">
            FAQ biar nggak overthinking
          </h2>
          <p className="hr-sub">Jawaban singkat, tanpa basa-basi.</p>
        </Reveal>
        <div className="hr-faq-list">
          {FAQS.map((f, i) => (
            <Reveal key={f.q} delay={i * 60}>
              <details className="hr-faq-item" open={i === 0}>
                <summary>
                  <span>{f.q}</span>
                  <ChevronDown size={18} aria-hidden />
                </summary>
                <p>{f.a}</p>
              </details>
            </Reveal>
          ))}
        </div>
      </div>
    </section>
  );
}

/* ---------- CTA akhir ---------- */

export function RefFinal({ loggedIn }: { loggedIn: boolean }) {
  const [alya, , luna] = SAMPLE_COMPANIONS;
  return (
    <section className="hr-final" id="early-access" aria-labelledby="hr-final-title">
      <div className="hr-wrap">
        <Reveal className="hr-final-card">
          <div className="hr-final-deco" aria-hidden>
            <Heart className="hr-final-heart hr-final-heart--a" />
            <Heart className="hr-final-heart hr-final-heart--b" />
            <Heart className="hr-final-heart hr-final-heart--c" />
            <Heart className="hr-final-heart hr-final-heart--d" />
            <Heart className="hr-final-heart hr-final-heart--e" />
          </div>
          <div className="hr-final-photos" aria-hidden>
            <span className="hr-final-badge">
              <Heart size={16} fill="currentColor" />
            </span>
            <img className="p1" src={alya.moodImage} alt="" width={180} height={220} />
            <img className="p2" src={luna.moodImage} alt="" width={180} height={220} />
          </div>
          <div className="hr-final-copy">
            <p className="hr-final-kicker">
              Gabut?
              <span className="hr-final-burst" aria-hidden>
                <i />
                <i />
                <i />
              </span>
            </p>
            <h2 id="hr-final-title">
              Yuk cari temen ngobrol, hangout, atau sekadar <span>chit-chat!</span>
              <MessageCircle className="hr-final-chat" size={28} aria-hidden />
            </h2>
            <p>
              Masih gratis kok. Temuin yang sefrekuensi, kenalan dulu, terus <span>gas!</span>
            </p>
            <div className="hr-cta">
              <Link className="hr-btn hr-btn--white hr-btn--sm" to={loggedIn ? '/profile' : '/register'}>
                {loggedIn ? 'Ke profil' : 'Daftar gratis'} <span aria-hidden>→</span>
              </Link>
              <a className="hr-btn hr-btn--line hr-btn--sm" href="#hasil">
                Gas explore
              </a>
            </div>
          </div>
        </Reveal>
      </div>
    </section>
  );
}
