import { Link } from 'react-router-dom';
import {
  ArrowUpRight,
  BadgeCheck,
  ChevronDown,
  Coffee,
  Heart,
  MapPin,
  MessageCircle,
  Sparkles,
  UserRound,
  X,
} from 'lucide-react';
import { apiAssetUrl } from '../../api/client';
import { SAMPLE_COMPANIONS, type SampleCompanion } from '../../data/sampleCompanions';
import { productCopy } from '../../copy/productCopy';
import { trackBookingStarted, trackDiscoveryAction } from '../../lib/analytics';
import { setBookingSource } from '../../lib/viewport';
import { FAQ, SAFETY } from './HomeSections';
import type { Partner } from './TalentCard';

/* Homepage v6 — relayout total gaya Bumble/Tinder. Gaya ada di styles/v3/11-home-v6.css (.hv6-*). */

export type Filters = { category: string; city: string; gender: string };
type Option = { value: string; label: string };

/* ---------- Hero ---------- */

export function HomeHero({ loggedIn }: { loggedIn: boolean }) {
  const [alya, raka, luna] = SAMPLE_COMPANIONS;

  return (
    <section className="hv6-hero" aria-labelledby="hv6-h1">
      <div className="hv6-wrap hv6-hero-grid">
        <div className="hv6-hero-copy">
          <p className="hv6-pill">
            <Sparkles size={13} aria-hidden /> Early Access · Gratis
          </p>
          <h1 id="hv6-h1" className="hv6-h1">
            Momen sederhana,
            <span className="hv6-h1-line">lebih seru berdua.</span>
          </h1>
          <p className="hv6-lead">
            Temukan companion buat ngopi, nonton, jalan-jalan, atau sekadar ngobrol. Kenalan dulu, lalu atur
            momen seru bareng.
          </p>
          <div className="hv6-cta">
            <a className="hv6-btn hv6-btn--white" href="#hasil">
              Temukan companion
            </a>
            <Link className="hv6-btn hv6-btn--line" to={loggedIn ? '/mitra/daftar' : '/register'}>
              {loggedIn ? 'Jadi companion' : 'Gabung gratis'}
            </Link>
          </div>
          <p className="hv6-fine">Khusus 18+ · Ketemuan di tempat umum · Tidak wajib ketemu</p>
        </div>

        <div className="hv6-stage" role="img" aria-label="Ilustrasi profil demo companion, bukan pengguna nyata">
          <div className="hv6-back hv6-back--l" aria-hidden>
            <img src={raka.moodImage} alt="" width={240} height={320} />
          </div>
          <div className="hv6-back hv6-back--r" aria-hidden>
            <img src={luna.moodImage} alt="" width={240} height={320} />
          </div>
          <div className="hv6-phone" aria-hidden>
            <div className="hv6-phone-screen">
              <img src={alya.moodImage} alt="" width={320} height={560} />
              <div className="hv6-phone-shade">
                <p className="hv6-phone-name">
                  {alya.displayName}, {alya.ageHint}
                </p>
                <p className="hv6-phone-city">
                  <MapPin size={14} aria-hidden /> {alya.city}
                </p>
                <ul className="hv6-tags">
                  {alya.activities.map((a) => (
                    <li key={a}>{a}</li>
                  ))}
                </ul>
              </div>
            </div>
            <div className="hv6-phone-actions">
              <span className="hv6-act hv6-act--x">
                <X size={22} />
              </span>
              <span className="hv6-act hv6-act--heart">
                <Heart size={26} fill="currentColor" />
              </span>
              <span className="hv6-act hv6-act--chat">
                <MessageCircle size={22} />
              </span>
            </div>
          </div>
          <span className="hv6-float hv6-float--a" aria-hidden>
            <Coffee size={16} /> Ngopi yuk!
          </span>
          <span className="hv6-float hv6-float--b" aria-hidden>
            Nonton bareng?
          </span>
          <p className="hv6-demo-note" aria-hidden>
            Ilustrasi profil demo, bukan pengguna nyata.
          </p>
        </div>
      </div>
    </section>
  );
}

/* ---------- Marquee aktivitas ---------- */

const MARQUEE = [
  'Coffee date',
  'Nonton',
  'Jalan-jalan',
  'Dinner',
  'Kondangan',
  'Event',
  'Teman ngobrol',
  'Traveling',
];

export function ActivityMarquee() {
  return (
    <div className="hv6-marquee" aria-hidden>
      <div className="hv6-marquee-track">
        {[0, 1].map((n) => (
          <div className="hv6-marquee-set" key={n}>
            {MARQUEE.map((m) => (
              <span key={`${n}-${m}`}>{m}</span>
            ))}
          </div>
        ))}
      </div>
    </div>
  );
}

/* ---------- Discovery ---------- */

function PartnerCard({ p }: { p: Partner }) {
  const photoSrc = apiAssetUrl(p.photoUrl);
  const tags = p.categories.slice(0, 3).map((c) => (c.toLowerCase() === 'sewa pacar' ? 'Teman jalan' : c));

  return (
    <Link
      className="hv6-card"
      to={`/mitra/${p.id}`}
      onClick={() => {
        setBookingSource('browse');
        trackDiscoveryAction('profile_open');
        trackBookingStarted('browse', p.id);
      }}
    >
      {photoSrc ? (
        <img src={photoSrc} alt="" loading="lazy" decoding="async" />
      ) : (
        <div className="hv6-card-ph" aria-hidden>
          <UserRound size={64} strokeWidth={1.4} />
        </div>
      )}
      {p.verified && (
        <span className="hv6-badge">
          <BadgeCheck size={14} aria-hidden /> Verified
        </span>
      )}
      <span className="hv6-card-go" aria-hidden>
        <ArrowUpRight size={18} />
      </span>
      <div className="hv6-card-shade">
        <h3 className="hv6-card-name">{p.fullName}</h3>
        <p className="hv6-card-meta">
          <MapPin size={14} aria-hidden /> {p.city}
          {p.reviewCount > 0 ? ` · ★ ${p.rating.toFixed(1)} (${p.reviewCount})` : ' · Baru di sini'}
        </p>
        {tags.length > 0 && (
          <ul className="hv6-tags" aria-label="Bisa diajak buat">
            {tags.map((t) => (
              <li key={t}>{t}</li>
            ))}
          </ul>
        )}
      </div>
    </Link>
  );
}

function SampleCard({ s }: { s: SampleCompanion }) {
  return (
    <div className="hv6-card hv6-card--sample">
      <img src={s.moodImage} alt="" loading="lazy" decoding="async" />
      <span className="hv6-badge hv6-badge--demo">Contoh tampilan</span>
      <div className="hv6-card-shade">
        <h3 className="hv6-card-name">
          {s.displayName}, {s.ageHint}
        </h3>
        <p className="hv6-card-meta">
          <MapPin size={14} aria-hidden /> {s.city}
        </p>
        <ul className="hv6-tags">
          {s.activities.map((a) => (
            <li key={a}>{a}</li>
          ))}
        </ul>
      </div>
    </div>
  );
}

type DiscoverProps = {
  filters: Filters;
  categoryOptions: Option[];
  cityOptions: Option[];
  genderOptions: Option[];
  partners: Partner[];
  loading: boolean;
  loadError: boolean;
  onChange: (next: Filters) => void;
  onReset: () => void;
  onRetry: () => void;
  loggedIn: boolean;
};

export function DiscoverSection({
  filters,
  categoryOptions,
  cityOptions,
  genderOptions,
  partners,
  loading,
  loadError,
  onChange,
  onReset,
  onRetry,
  loggedIn,
}: DiscoverProps) {
  const hasFilter = !!(filters.category || filters.city || filters.gender);

  return (
    <section className="hv6-discover" id="hasil" aria-labelledby="hv6-discover-title">
      <div className="hv6-wrap">
        <h2 id="hv6-discover-title" className="hv6-h2">
          Temukan companion
        </h2>
        <p className="hv6-sub">
          Kenalan dengan orang yang cocok sama kamu. Fokus ke minat dan aktivitas, bukan harga.
        </p>

        <div className="hv6-filters" id="profil">
          <div className="hv6-chiprow" role="group" aria-label="Pilih aktivitas">
            {categoryOptions.map((o) => (
              <button
                key={o.value || 'all'}
                type="button"
                className="hv6-chip"
                aria-pressed={filters.category === o.value}
                onClick={() => onChange({ ...filters, category: o.value })}
              >
                {o.label}
              </button>
            ))}
          </div>
          <div className="hv6-selects">
            <label className="hv6-select-wrap">
              <span className="hv6-visually-hidden">Kota</span>
              <select
                className="hv6-select"
                value={filters.city}
                onChange={(e) => onChange({ ...filters, city: e.target.value })}
              >
                {cityOptions.map((o) => (
                  <option key={o.value || 'all'} value={o.value}>
                    {o.label}
                  </option>
                ))}
              </select>
            </label>
            <div className="hv6-seg" role="group" aria-label="Gender">
              {genderOptions.map((o) => (
                <button
                  key={o.value || 'all'}
                  type="button"
                  className="hv6-chip hv6-chip--sm"
                  aria-pressed={filters.gender === o.value}
                  onClick={() => onChange({ ...filters, gender: o.value })}
                >
                  {o.label}
                </button>
              ))}
            </div>
            {hasFilter && (
              <button type="button" className="hv6-reset" onClick={onReset}>
                Reset filter
              </button>
            )}
          </div>
        </div>

        {loadError && (
          <div className="hv6-alert" role="alert">
            <p>Servernya lagi nggak nyambung. Coba lagi ya.</p>
            <button type="button" className="hv6-btn hv6-btn--ink hv6-btn--sm" onClick={onRetry}>
              Coba lagi
            </button>
          </div>
        )}

        {loading && (
          <div className="hv6-grid" aria-busy="true" aria-label="Lagi muat profil">
            {[0, 1, 2, 3].map((i) => (
              <div key={i} className="hv6-skel" />
            ))}
          </div>
        )}

        {!loading && !loadError && partners.length > 0 && (
          <>
            <p className="hv6-count" aria-live="polite">
              {partners.length} companion{hasFilter ? ' sesuai filter' : ''}
            </p>
            <div className="hv6-grid">
              {partners.map((p) => (
                <PartnerCard key={p.id} p={p} />
              ))}
              {partners.length < 3 && (
                <Link className="hv6-card hv6-card--promo" to={loggedIn ? '/mitra/daftar' : '/register'}>
                  <span className="hv6-badge">{productCopy.discover.earlyAccessBadge}</span>
                  <div className="hv6-card-shade hv6-card-shade--flat">
                    <h3 className="hv6-card-name">Masih dikit yang gabung</h3>
                    <p className="hv6-card-meta">Daftar sekarang biar bisa kenalan duluan.</p>
                    <span className="hv6-card-cta">{productCopy.discover.earlyAccessCta}</span>
                  </div>
                </Link>
              )}
            </div>
          </>
        )}

        {!loading && !loadError && partners.length === 0 && !hasFilter && (
          <>
            <p className="hv6-note" role="note">
              Ini contoh tampilan kartu companion. Belum ada profil live. Daftar dulu supaya bisa nemu yang
              cocok nanti.
            </p>
            <div className="hv6-grid">
              {SAMPLE_COMPANIONS.map((s) => (
                <SampleCard key={s.id} s={s} />
              ))}
            </div>
            <div className="hv6-cta hv6-cta--left">
              <Link className="hv6-btn hv6-btn--brand" to={loggedIn ? '/mitra/daftar' : '/register'}>
                {loggedIn ? 'Jadi companion' : 'Gabung Early Access'}
              </Link>
              <a className="hv6-btn hv6-btn--outline" href="#cara-kerja">
                Cara kerjanya
              </a>
            </div>
          </>
        )}

        {!loading && !loadError && partners.length === 0 && hasFilter && (
          <div className="hv6-empty" aria-labelledby="hv6-empty-title">
            <h3 id="hv6-empty-title">{productCopy.discover.filterEmptyTitle}</h3>
            <p>{productCopy.discover.filterEmptyLead}</p>
            <button type="button" className="hv6-btn hv6-btn--ink" onClick={onReset}>
              {productCopy.discover.filterReset}
            </button>
          </div>
        )}
      </div>
    </section>
  );
}

/* ---------- Cara kerja ---------- */

const STEPS = [
  { title: 'Discover', body: 'Temukan companion berdasarkan minat dan aktivitas yang kamu suka.' },
  { title: 'Connect', body: 'Kenalan lewat chat dan cari tahu apakah kalian cocok. Tidak ada paksaan.' },
  {
    title: 'Make a plan',
    body: 'Diskusikan aktivitas, waktu, dan tempat yang nyaman. Platform tidak ikut menentukan harga.',
  },
  { title: 'Meet', body: 'Kalau sudah sama-sama setuju, nikmati aktivitas bersama di tempat umum dengan aman.' },
];

export function StoryBand() {
  return (
    <section className="hv6-story" id="cara-kerja" aria-labelledby="hv6-story-title">
      <div className="hv6-wrap">
        <h2 id="hv6-story-title" className="hv6-h2">
          Kenalan dulu. Ketemu kalau sama-sama mau.
        </h2>
        <ol className="hv6-steps">
          {STEPS.map((s, i) => (
            <li key={s.title} className="hv6-step">
              <span className="hv6-step-no" aria-hidden>
                {String(i + 1).padStart(2, '0')}
              </span>
              <h3>{s.title}</h3>
              <p>{s.body}</p>
            </li>
          ))}
        </ol>
        <p className="hv6-story-note">Tidak wajib ketemu. Kamu bebas berhenti kapan saja.</p>
      </div>
    </section>
  );
}

/* ---------- Keamanan ---------- */

export function SafetyBand() {
  return (
    <section className="hv6-safety" id="keamanan" aria-labelledby="hv6-safety-title">
      <div className="hv6-wrap hv6-safety-grid">
        <div>
          <h2 id="hv6-safety-title" className="hv6-h2">
            Aman itu wajib, bukan bonus.
          </h2>
          <p className="hv6-sub">
            Setiap koneksi harus dibangun dengan rasa nyaman, persetujuan, dan saling menghargai.
          </p>
          <div className="hv6-cta hv6-cta--left">
            <Link className="hv6-btn hv6-btn--ink" to="/aturan">
              Community guidelines
            </Link>
            <Link className="hv6-btn hv6-btn--outline" to="/syarat">
              Syarat &amp; Ketentuan
            </Link>
          </div>
        </div>
        <ul className="hv6-rules">
          {SAFETY.map((item) => (
            <li key={item.title} className="hv6-rule">
              <strong>{item.title}</strong>
              <span>{item.body}</span>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

/* ---------- FAQ ---------- */

export function FaqBand() {
  return (
    <section className="hv6-faq" aria-labelledby="hv6-faq-title">
      <div className="hv6-wrap">
        <h2 id="hv6-faq-title" className="hv6-h2">
          Pertanyaan yang sering muncul
        </h2>
        <p className="hv6-sub">Jawaban singkat sesuai model produk saat ini. Masih bingung? Chat tim kami di dalam aplikasi.</p>
        <div className="hv6-faq-list">
          {FAQ.map((item) => (
            <details key={item.q} className="hv6-faq-item">
              <summary>
                <span>{item.q}</span>
                <ChevronDown size={20} aria-hidden />
              </summary>
              <p>{item.a}</p>
            </details>
          ))}
        </div>
      </div>
    </section>
  );
}

/* ---------- CTA akhir ---------- */

export function FinalBand({ loggedIn }: { loggedIn: boolean }) {
  return (
    <section className="hv6-final" id="early-access" aria-labelledby="hv6-final-title">
      <div className="hv6-wrap">
        <h2 id="hv6-final-title">Rencana seru dimulai dari kenalan.</h2>
        <p>Gratis selama Early Access. Temukan companion yang cocok dengan aktivitas dan kepribadianmu.</p>
        <div className="hv6-cta">
          {!loggedIn && (
            <Link className="hv6-btn hv6-btn--white" to="/register">
              Gabung Early Access
            </Link>
          )}
          <a className={`hv6-btn ${loggedIn ? 'hv6-btn--white' : 'hv6-btn--line'}`} href="#hasil">
            Mulai explore
          </a>
          <Link className="hv6-btn hv6-btn--line" to="/mitra/daftar">
            Jadi companion
          </Link>
        </div>
      </div>
    </section>
  );
}
