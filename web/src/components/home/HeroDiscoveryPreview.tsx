import { SAMPLE_COMPANIONS } from '../../data/sampleCompanions';
import SampleCompanionCard from './SampleCompanionCard';

/** Preview discovery ala dating app — kartu contoh, bukan profil live. */
export default function HeroDiscoveryPreview() {
  const [front, second, third] = SAMPLE_COMPANIONS;

  return (
    <div className="pr-hero-discovery" aria-label="Preview kartu companion (contoh tampilan)">
      <div className="pr-hero-stack-wrap">
        {third && (
          <div className="pr-hero-stack-card pr-hero-stack-card--2" aria-hidden>
            <SampleCompanionCard sample={third} compact />
          </div>
        )}
        {second && (
          <div className="pr-hero-stack-card pr-hero-stack-card--1" aria-hidden>
            <SampleCompanionCard sample={second} compact />
          </div>
        )}
        <div className="pr-hero-stack-front">
          <SampleCompanionCard sample={front} compact />
        </div>
      </div>
      <p className="pr-hero-discovery-note">Contoh tampilan kartu — bukan profil pengguna nyata</p>
    </div>
  );
}
