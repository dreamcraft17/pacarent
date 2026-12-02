import {
  Coffee,
  Film,
  Footprints,
  Gamepad2,
  Gem,
  MessageCircle,
  PartyPopper,
  Plane,
  ShoppingBag,
  UtensilsCrossed,
  type LucideIcon,
} from 'lucide-react';

import CategoryArt from './CategoryArt';

type Category = { id: number; name: string };

/**
 * Kartu aktivitas. `match` = kata kunci kategori API.
 * Kartu tanpa match di API tetap tampil tapi disabled (tidak mengarang filter palsu).
 */
const CARDS: { label: string; match: string; icon: LucideIcon; tone: string }[] = [
  { label: 'Kondangan', match: 'acara', icon: Gem, tone: 'rose' },
  { label: 'Coffee Date', match: 'nongkrong', icon: Coffee, tone: 'sand' },
  { label: 'Dinner Date', match: 'makan', icon: UtensilsCrossed, tone: 'peach' },
  { label: 'Nonton', match: 'nongkrong', icon: Film, tone: 'lilac' },
  { label: 'Jalan-jalan', match: 'jalan', icon: Footprints, tone: 'mint' },
  { label: 'Teman Ngobrol', match: 'ngobrol', icon: MessageCircle, tone: 'sky' },
  { label: 'Event', match: 'acara', icon: PartyPopper, tone: 'butter' },
  { label: 'Shopping', match: 'jalan', icon: ShoppingBag, tone: 'cloud' },
  { label: 'Gaming', match: 'ngobrol', icon: Gamepad2, tone: 'lilac' },
  { label: 'Traveling', match: 'jalan', icon: Plane, tone: 'mint' },
];

type Props = {
  categories: Category[];
  selected: string;
  onSelect: (id: string) => void;
};

export default function CategoryCards({ categories, selected, onSelect }: Props) {
  return (
    <section className="pr-section pr-section--cats" aria-labelledby="kategori-title">
      <div className="pr-wrap">
        <div className="pr-section-head">
          <h2 id="kategori-title">Mau ditemenin ngapain?</h2>
          <p>Dari rencana sederhana sampai momen spesial, temukan companion yang cocok dengan aktivitasmu.</p>
        </div>
        <ul className="pr-cats pr-cats--scroll" role="list">
          {CARDS.map((card) => {
            const match = categories.find((c) => c.name.toLowerCase().includes(card.match));
            const active = !!match && selected === String(match.id);
            const Icon = card.icon;
            return (
              <li key={card.label}>
                <button
                  type="button"
                  className={`pr-cat pr-cat--${card.tone}${active ? ' is-active' : ''}`}
                  aria-pressed={active}
                  disabled={!match}
                  onClick={() => {
                    if (!match) return;
                    onSelect(active ? '' : String(match.id));
                    document.getElementById('hasil')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
                  }}
                >
                  <span className="pr-cat-icon" aria-hidden>
                    <Icon size={22} />
                  </span>
                  <span className="pr-cat-label">{card.label}</span>
                  <CategoryArt name={card.label} />
                </button>
              </li>
            );
          })}
        </ul>
      </div>
    </section>
  );
}
