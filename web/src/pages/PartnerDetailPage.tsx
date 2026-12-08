import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, BadgeCheck, CalendarDays, Check, ChevronLeft, ChevronRight, Heart, Info, MapPin, MessageCircle, Share2, ShieldCheck, Star, Tag, UserRound, Users } from 'lucide-react';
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
  const [slide, setSlide] = useState(0);
  const [copied, setCopied] = useState(false);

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
  const gallery: string[] = ((profile?.galleryUrls as string[] | undefined)?.length ? profile.galleryUrls : photoSrc ? [profile?.photoUrl] : [])
    .map((u: string) => apiAssetUrl(u))
    .filter(Boolean);
  const slideIdx = gallery.length ? Math.min(slide, gallery.length - 1) : 0;
  const go = (d: number) => setSlide((slideIdx + d + gallery.length) % gallery.length);
  const share = async () => {
    const url = window.location.href;
    try {
      if (navigator.share) await navigator.share({ title: profile?.fullName, url });
      else {
        await navigator.clipboard.writeText(url);
        setCopied(true);
        setTimeout(() => setCopied(false), 2000);
      }
    } catch {
      /* dibatalkan */
    }
  };
  const schedule: string | undefined = pp?.scheduleLabel;
  const groupType: string | undefined = pp?.groupTypeLabel;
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
              {gallery.length ? (
                <img src={gallery[slideIdx]} alt={`Foto ${profile?.fullName ?? 'talent'}`} decoding="async" />
              ) : (
                <div className="pr-card-ph" aria-hidden>
                  <UserRound size={72} strokeWidth={1.3} />
                  <span>Foto belum ditambah</span>
                </div>
              )}
              {gallery.length > 1 && (
                <>
                  <span className="pr-detail-count">{slideIdx + 1} / {gallery.length}</span>
                  <button type="button" className="pr-detail-nav pr-detail-nav--prev" onClick={() => go(-1)} aria-label="Foto sebelumnya">
                    <ChevronLeft size={20} aria-hidden />
                  </button>
                  <button type="button" className="pr-detail-nav pr-detail-nav--next" onClick={() => go(1)} aria-label="Foto berikutnya">
                    <ChevronRight size={20} aria-hidden />
                  </button>
                  <div className="pr-detail-dots" aria-hidden>
                    {gallery.map((_, i) => (
                      <i key={i} className={i === slideIdx ? 'is-on' : undefined} />
                    ))}
                  </div>
                </>
              )}
            </div>

            <section className="pr-detail-card pr-detail-id" aria-labelledby="about-title">
              <div className="pr-detail-id-text">
                <div className="pr-detail-badges">
                  <span className="pr-badge pr-badge--inline">
                    <BadgeCheck size={14} aria-hidden /> {productCopy.booking.profileVerified}
                  </span>
                  {data.pendampingPro && <span className="pr-badge pr-badge--inline">Talent Pro</span>}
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
              </div>
              <div className="pr-detail-actions">
                <button type="button" className="pr-icon-btn" onClick={share} aria-label="Bagikan profil" title={copied ? 'Link disalin' : 'Bagikan'}>
                  <Share2 size={20} aria-hidden />
                </button>
                <button type="button" className="pr-icon-btn" disabled aria-label="Favorit (segera hadir)" title="Favorit segera hadir">
                  <Heart size={20} aria-hidden />
                </button>
              </div>
            </section>

            <section className="pr-detail-card pr-detail-facts" aria-label="Ringkasan">
              <div>
                <Tag size={22} aria-hidden />
                <div>
                  <h2>Bisa diajak buat</h2>
                  {services.length > 0 ? (
                    <ul className="pr-tags pr-tags--lg">
                      {services.map((s) => (
                        <li key={s}>{s}</li>
                      ))}
                    </ul>
                  ) : (
                    <p className="pr-muted">Tanyakan langsung lewat chat.</p>
                  )}
                </div>
              </div>
              {schedule && (
                <div>
                  <CalendarDays size={22} aria-hidden />
                  <div>
                    <h2>Jadwal</h2>
                    <p className="pr-muted">{schedule}</p>
                  </div>
                </div>
              )}
              {groupType && (
                <div>
                  <Users size={22} aria-hidden />
                  <div>
                    <h2>Tipe</h2>
                    <p className="pr-muted">{groupType}</p>
                  </div>
                </div>
              )}
            </section>

            <section className="pr-detail-card pr-detail-safe" aria-labelledby="safe-title">
              <h2 id="safe-title">
                <ShieldCheck size={20} aria-hidden /> Biar tetap aman
              </h2>
              <ul>
                {[productCopy.booking.form.policyChat, productCopy.booking.form.policySafety, productCopy.booking.form.policySchedule].map((t) => (
                  <li key={t}>
                    <Check size={16} aria-hidden /> <span>{t}</span>
                  </li>
                ))}
              </ul>
            </section>

            <section className="pr-detail-card" aria-labelledby="rev-title">
              <h2 id="rev-title">
                <MessageCircle size={22} aria-hidden /> {productCopy.booking.reviewsTitle}
              </h2>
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
              <h2 id="book-title">
                <span className="pr-book-ico"><MessageCircle size={22} aria-hidden /></span> {productCopy.booking.detailPanel}
              </h2>
              <p className="pr-muted">{productCopy.booking.form.openingLead}</p>
              <label htmlFor="opening-message">{productCopy.booking.form.notes}</label>
              <textarea
                id="opening-message"
                value={openingMessage}
                onChange={(e) => setOpeningMessage(e.target.value)}
                placeholder={productCopy.booking.form.openingPlaceholder}
                rows={5}
                maxLength={300}
              />
              <small className="pr-book-count">{openingMessage.length}/300</small>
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
                <MessageCircle size={18} aria-hidden /> {sending ? 'Lagi buka chat…' : 'Mulai Chat'}
              </button>
              {msg && <p className="pr-form-error" role="alert">{msg}</p>}
              <p className="pr-book-fine">
                <Info size={16} aria-hidden />
                <span>Sebelum lanjut, baca <Link to="/syarat">S&amp;K</Link>. Chat tidak wajib berlanjut ke pertemuan.
                PacaRent tidak menentukan harga antar pengguna.</span>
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
