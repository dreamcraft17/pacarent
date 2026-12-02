import { Coffee, Heart, MessageCircle, Sparkles, Ticket } from 'lucide-react';
import { SAMPLE_COMPANIONS } from '../../data/sampleCompanions';
import HeroProfileCard from './HeroProfileCard';

/** Komposisi 3 kartu profil demo + dekor ringan (desktop). */
export default function HeroDiscoveryPreview() {
  const [alya, raka, luna] = SAMPLE_COMPANIONS;

  return (
    <div className="pr-hero-discovery" aria-label="Ilustrasi profil demo companion">
      <div className="pr-hero-fan" aria-hidden={false}>
        <div className="pr-hero-fan-card pr-hero-fan-card--left" aria-hidden>
          <HeroProfileCard sample={raka} variant="side" />
        </div>
        <div className="pr-hero-fan-card pr-hero-fan-card--right" aria-hidden>
          <HeroProfileCard sample={luna} variant="side" />
        </div>
        <div className="pr-hero-fan-card pr-hero-fan-card--center">
          <HeroProfileCard sample={alya} variant="center" />
        </div>

        <div className="pr-hero-float pr-hero-float--coffee" aria-hidden>
          <span className="pr-hero-float-bubble">
            <Coffee size={14} /> Ngopi yuk!
          </span>
        </div>
        <div className="pr-hero-float pr-hero-float--heart" aria-hidden>
          <span className="pr-hero-float-chip pr-hero-float-chip--heart">
            <Heart size={14} fill="currentColor" />
          </span>
        </div>
        <div className="pr-hero-float pr-hero-float--chat" aria-hidden>
          <span className="pr-hero-float-chip pr-hero-float-chip--chat">
            <MessageCircle size={14} />
          </span>
        </div>
        <div className="pr-hero-float pr-hero-float--ticket" aria-hidden>
          <span className="pr-hero-float-chip pr-hero-float-chip--ticket">
            <Ticket size={14} />
          </span>
        </div>
        <Sparkles className="pr-hero-sparkle pr-hero-sparkle--a" size={16} aria-hidden />
        <Sparkles className="pr-hero-sparkle pr-hero-sparkle--b" size={12} aria-hidden />
      </div>
      <p className="pr-hero-discovery-note">Ilustrasi profil demo — bukan pengguna nyata.</p>
    </div>
  );
}
