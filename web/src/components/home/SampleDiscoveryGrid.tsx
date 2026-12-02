import { Link } from 'react-router-dom';
import { SAMPLE_COMPANIONS } from '../../data/sampleCompanions';
import SampleCompanionCard from './SampleCompanionCard';

type Props = {
  showRegisterCta?: boolean;
};

export default function SampleDiscoveryGrid({ showRegisterCta = true }: Props) {
  return (
    <div className="pr-sample-discovery">
      <p className="pr-sample-banner" role="note">
        Ini contoh tampilan kartu companion. Belum ada profil live — daftar dulu supaya bisa nemu yang cocok nanti.
      </p>
      <div className="pr-grid pr-grid--discovery">
        {SAMPLE_COMPANIONS.map((s) => (
          <SampleCompanionCard key={s.id} sample={s} />
        ))}
      </div>
      <div className="pr-discovery-cta">
        <Link className="pr-btn pr-btn--primary pr-btn--lg" to="/register">
          Explore All Companions
        </Link>
        {showRegisterCta && (
          <a className="pr-btn pr-btn--ghost pr-btn--lg" href="#cara-kerja">
            How It Works
          </a>
        )}
      </div>
    </div>
  );
}
