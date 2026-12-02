import { Link } from 'react-router-dom';
import { BadgeCheck, MapPin, Star, UserRound } from 'lucide-react';
import { apiAssetUrl } from '../../api/client';
import { productCopy } from '../../copy/productCopy';
import { setBookingSource } from '../../lib/viewport';
import { trackBookingStarted, trackDiscoveryAction } from '../../lib/analytics';

export type Partner = {
  id: string;
  fullName: string;
  city: string;
  bio: string;
  rating: number;
  reviewCount: number;
  verified?: boolean;
  categories: string[];
  photoUrl?: string | null;
  boosted?: boolean;
  pendampingPro?: boolean;
};

export default function TalentCard({ p }: { p: Partner }) {
  const photoSrc = apiAssetUrl(p.photoUrl);
  const tags = p.categories.slice(0, 3).map((c) => (c.toLowerCase() === 'sewa pacar' ? 'Teman jalan' : c));
  const bio = p.bio?.trim();

  return (
    <Link
      className="pr-card"
      to={`/mitra/${p.id}`}
      onClick={() => {
        setBookingSource('browse');
        trackDiscoveryAction('profile_open');
        trackBookingStarted('browse', p.id);
      }}
    >
      <div className="pr-card-photo">
        {photoSrc ? (
          <img src={photoSrc} alt="" loading="lazy" decoding="async" />
        ) : (
          <div className="pr-card-ph" aria-hidden>
            <UserRound size={56} strokeWidth={1.4} />
            <span>Foto belum ditambah</span>
          </div>
        )}
        {p.verified && (
          <span className="pr-badge">
            <BadgeCheck size={14} aria-hidden /> Verified
          </span>
        )}
        {p.pendampingPro && <span className="pr-badge pr-badge--boost">Pro</span>}
        {p.boosted && <span className="pr-badge pr-badge--boost">Boost</span>}
      </div>
      <div className="pr-card-body">
        <h2 className="pr-card-name">{p.fullName}</h2>
        <p className="pr-card-city">
          <MapPin size={14} aria-hidden /> {p.city}
        </p>
        {tags.length > 0 && (
          <ul className="pr-tags" aria-label="Bisa diajak buat">
            {tags.map((t) => (
              <li key={t}>{t}</li>
            ))}
          </ul>
        )}
        {bio && <p className="pr-card-bio">{bio}</p>}
        <div className="pr-card-foot">
          <span className="pr-rating">
            {p.reviewCount > 0 ? (
              <>
                <Star size={14} aria-hidden fill="currentColor" /> {p.rating.toFixed(1)} <small>({p.reviewCount})</small>
              </>
            ) : (
              'Baru di sini'
            )}
          </span>
          <span className="pr-card-cta">{productCopy.discover.ctaProfile}</span>
        </div>
        <span className="pr-card-book">Chat &amp; atur date</span>
      </div>
    </Link>
  );
}
