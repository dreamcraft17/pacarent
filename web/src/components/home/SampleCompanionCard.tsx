import { MapPin } from 'lucide-react';
import type { SampleCompanion } from '../../data/sampleCompanions';

type Props = {
  sample: SampleCompanion;
  /** Compact stack card for hero preview */
  compact?: boolean;
};

/** Kartu contoh — tidak link ke profil nyata; jelas berlabel sample. */
export default function SampleCompanionCard({ sample, compact = false }: Props) {
  return (
    <article
      className={`pr-card pr-card--sample pr-card--sample-${sample.tone}${compact ? ' pr-card--sample-compact' : ''}`}
      aria-label={`Contoh tampilan profil ${sample.displayName}`}
    >
      <div className="pr-card-photo">
        <img src={sample.moodImage} alt="" loading="lazy" decoding="async" />
        <span className="pr-badge pr-badge--sample">Contoh tampilan</span>
      </div>
      <div className="pr-card-body">
        <h3 className="pr-card-name">
          {sample.displayName}, {sample.ageHint}
        </h3>
        <p className="pr-card-city">
          <MapPin size={14} aria-hidden /> {sample.city}
        </p>
        {!compact && (
          <>
            <ul className="pr-tags" aria-label="Aktivitas contoh">
              {sample.activities.slice(0, 3).map((t) => (
                <li key={t}>{t}</li>
              ))}
            </ul>
            <p className="pr-card-bio">{sample.intro}</p>
          </>
        )}
        {compact && (
          <ul className="pr-tags" aria-label="Aktivitas contoh">
            {sample.activities.slice(0, 2).map((t) => (
              <li key={t}>{t}</li>
            ))}
          </ul>
        )}
        <div className="pr-card-foot">
          <span className="pr-rating pr-rating--muted">Harga? Diskusi di chat</span>
          <span className="pr-card-cta">Lihat profil</span>
        </div>
      </div>
    </article>
  );
}
