import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, BadgeCheck, MapPin, MessageCircle, ShieldCheck, Star, UserRound } from 'lucide-react';
import { api, apiAssetUrl } from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { productCopy } from '../copy/productCopy';

const FLOW = ['Discover', 'Connect', 'Make a Plan', 'Meet'];

export default function PartnerDetailPage() {
  const { id } = useParams();
  const { me } = useAuth();
  const nav = useNavigate();
  const formRef = useRef<HTMLDivElement>(null);
  const [data, setData] = useState<any>(null);
  const [loadError, setLoadError] = useState(false);
  const [openingMessage, setOpeningMessage] = useState('');
  const [msg, setMsg] = useState('');
  const [sending, setSending] = useState(false);

  const load = () => {
    if (!id) return;
    setLoadError(false);
    api(`/api/v1/partners/${id}`)
      .then(setData)
      .catch(() => setLoadError(true));
  };

  useEffect(load, [id]); // eslint-disable-line react-hooks/exhaustive-deps

  const startChat = async (e: FormEvent) => {
    e.preventDefault();
    if (!me) {
      nav('/login', { state: { from: `/mitra/${id}` } });
      return;
    }
    setSending(true);
    setMsg('');
    try {
      const conversation = await api<{ id: string }>('/api/v1/conversations', {
        method: 'POST',
        body: JSON.stringify({ partnerId: id, openingMessage: openingMessage.trim() || null }),
      });
      nav(`/chat?conversation=${conversation.id}`);
    } catch (err) {
      setMsg(err instanceof Error ? err.message : 'Chat belum bisa dibuka');
    } finally {
      setSending(false);
    }
  };

  if (loadError) {
    return (
      <div className="pr-wrap pr-detail-state" role="alert">
        <h1>Profilnya belum bisa dibuka</h1>
        <p>Kayaknya servernya lagi ngambek, atau profilnya udah nggak ada.</p>
        <div className="pr-detail-state-actions">
          <button type="button" className="pr-btn pr-btn--primary" onClick={load}>Coba lagi</button>
          <Link className="pr-btn pr-btn--ghost" to="/">Balik ke Explore</Link>
        </div>
      </div>
    );
  }

  if (!data) {
    return (
      <div className="pr-wrap pr-detail" aria-busy="true" aria-label="Lagi muat profil">
        <div className="pr-detail-grid">
          <div className="pr-skel pr-skel--photo" />
          <div className="pr-skel pr-skel--panel" />
        </div>
      </div>
    );
  }

  const partner = data.partner;
  const profile = partner.profile;
  const pp = partner.partnerProfile;
  const photoSrc = apiAssetUrl(profile?.photoUrl);
  const chatCopy = productCopy.chat;
  const reviews = (data.reviews ?? []) as any[];
  const services: string[] = (pp?.services?.length ? pp.services : pp?.categories ?? []).map((s: string) =>
    s.toLowerCase() === 'sewa pacar' ? 'Teman jalan' : s,
  );
  const avg = reviews.length ? reviews.reduce((sum, r) => sum + Number(r.rating || 0), 0) / reviews.length : 0;
  const goToForm = () => {
    formRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    formRef.current?.querySelector('textarea')?.focus({ preventScroll: true });
  };

  return (
    <div className="pr-detail">
      <div className="pr-wrap">
        <Link className="pr-back" to="/">
          <ArrowLeft size={16} aria-hidden /> Balik ke Explore
        </Link>

        <ol className="pr-flow" aria-label="Alur kenalan">
          {FLOW.map((label, i) => (
            <li key={label} className={i <= 1 ? 'is-now' : undefined} aria-current={i === 1 ? 'step' : undefined}>
              <span>{i + 1}</span> {label}
            </li>
          ))}
        </ol>

        <div className="pr-detail-grid">
          <div className="pr-detail-main">
            <div className="pr-detail-photo">
              {photoSrc ? (
                <img src={photoSrc} alt={`Foto ${profile?.fullName ?? 'talent'}`} decoding="async" />
              ) : (
                <div className="pr-card-ph" aria-hidden>
                  <UserRound size={72} strokeWidth={1.3} />
                  <span>Foto belum ditambah</span>
                </div>
              )}
            </div>

            <section className="pr-detail-card" aria-labelledby="about-title">
              <div className="pr-detail-badges">
                <span className="pr-badge pr-badge--inline">
                  <BadgeCheck size={14} aria-hidden /> {productCopy.booking.profileVerified}
                </span>
                {data.pendampingPro && (
                  <span className="pr-badge pr-badge--inline">Talent Pro</span>
                )}
              </div>
              <h1 id="about-title">{profile?.fullName}</h1>
              <p className="pr-card-city">
                <MapPin size={14} aria-hidden /> {profile?.city}
                {reviews.length > 0 && (
                  <span className="pr-rating">
                    <Star size={14} aria-hidden fill="currentColor" /> {avg.toFixed(1)} <small>({reviews.length})</small>
                  </span>
                )}
              </p>
              {pp?.bio && <p className="pr-detail-bio">{pp.bio}</p>}
            </section>

            <section className="pr-detail-card" aria-labelledby="svc-title">
              <h2 id="svc-title">Bisa diajak buat</h2>
              {pp?.serviceDescription && <p className="pr-detail-bio">{pp.serviceDescription}</p>}
              {services.length > 0 ? (
                <ul className="pr-tags pr-tags--lg">
                  {services.map((s) => (
                    <li key={s}>{s}</li>
                  ))}
                </ul>
              ) : (
                <p className="pr-muted">Belum ada daftar kegiatan. Tanyakan langsung lewat chat.</p>
              )}
            </section>

            <section className="pr-detail-card pr-detail-safe" aria-labelledby="safe-title">
              <h2 id="safe-title">
                <ShieldCheck size={20} aria-hidden /> Biar tetap aman
              </h2>
              <ul>
                <li>{productCopy.booking.form.policyChat}</li>
                <li>{productCopy.booking.form.policySafety}</li>
                <li>{productCopy.booking.form.policySchedule}</li>
              </ul>
            </section>

            <section className="pr-detail-card" aria-labelledby="rev-title">
              <h2 id="rev-title">{productCopy.booking.reviewsTitle}</h2>
              {reviews.length === 0 && <p className="pr-muted">{productCopy.booking.reviewsEmpty}</p>}
              <ul className="pr-reviews">
                {reviews.map((r) => (
                  <li key={r.id}>
                    <span className="pr-rating">
                      <Star size={14} aria-hidden fill="currentColor" /> {r.rating}
                    </span>
                    <p>{r.comment}</p>
                  </li>
                ))}
              </ul>
            </section>
          </div>

          <aside className="pr-detail-side" ref={formRef} id="mulai-chat">
            <form className="pr-detail-card pr-book" onSubmit={startChat} aria-labelledby="book-title">
              <h2 id="book-title">{productCopy.booking.detailPanel}</h2>
              <p className="pr-muted">{productCopy.booking.form.openingLead}</p>
              <label htmlFor="opening-message">{productCopy.booking.form.notes}</label>
              <textarea
                id="opening-message"
                value={openingMessage}
                onChange={(e) => setOpeningMessage(e.target.value)}
                placeholder={productCopy.booking.form.openingPlaceholder}
                rows={5}
              />
              <div className="pr-starters" aria-label="Pilihan pembuka chat">
                <span>{chatCopy.openingPrompt}</span>
                <div>
                  {chatCopy.starters.map((starter) => (
                    <button key={starter} type="button" className="pr-chip" onClick={() => setOpeningMessage(starter)}>
                      {starter}
                    </button>
                  ))}
                </div>
              </div>
              <button type="submit" className="pr-btn pr-btn--primary pr-btn--lg pr-book-go" disabled={sending}>
                <MessageCircle size={18} aria-hidden /> {sending ? 'Lagi buka chat…' : productCopy.booking.submit}
              </button>
              {msg && <p className="pr-form-error" role="alert">{msg}</p>}
              <p className="pr-book-fine">
                Sebelum lanjut, baca <Link to="/syarat">S&amp;K</Link>. Chat tidak wajib berlanjut ke pertemuan.
                PacaRent tidak menentukan harga antar pengguna.
              </p>
            </form>
          </aside>
        </div>
      </div>

      <div className="pr-book-bar">
        <button type="button" className="pr-btn pr-btn--primary pr-btn--lg" onClick={goToForm}>
          <MessageCircle size={18} aria-hidden /> Mulai chat
        </button>
      </div>
    </div>
  );
}
