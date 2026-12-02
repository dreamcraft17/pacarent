import { MapPin } from 'lucide-react';
import type { SampleCompanion } from '../../data/sampleCompanions';

type Props = {
  sample: SampleCompanion;
  variant?: 'center' | 'side';
};

/** Kartu profil demo untuk komposisi hero (bukan link ke user nyata). */
export default function HeroProfileCard({ sample, variant = 'side' }: Props) {
  return (
    <article
      className={`pr-hero-card pr-hero-card--${variant} pr-hero-card--${sample.tone}`}
      aria-label={`Demo ${sample.displayName}, ${sample.ageHint}`}
    >
      <div className="pr-hero-card-photo">
        <img
          src={sample.moodImage}
          alt=""
          width={432}
          height={576}
          decoding="async"
          fetchPriority={variant === 'center' ? 'high' : 'low'}
          loading={variant === 'center' ? 'eager' : 'lazy'}
        />
      </div>
      <div className="pr-hero-card-body">
        <h3 className="pr-hero-card-name">
          {sample.displayName}, {sample.ageHint}
        </h3>
        <p className="pr-hero-card-city">
          <MapPin size={12} aria-hidden /> {sample.city}
        </p>
        <ul className="pr-hero-card-tags" aria-label="Minat contoh">
          {sample.activities.slice(0, 2).map((t) => (
            <li key={t}>{t}</li>
          ))}
        </ul>
      </div>
    </article>
  );
}
