import {
  Coffee,
  Film,
  Footprints,
  Gem,
  MessageCircleHeart,
  PartyPopper,
  Sparkles,
  UtensilsCrossed,
  type LucideIcon,
} from 'lucide-react';

import CategoryArt from './CategoryArt';

type Category = { id: number; name: string };

/**
 * Delapan kartu dari brief. `match` = kata kunci nama kategori di API
 * (kategori API: Sewa pacar, Teman nongkrong, Teman jalan, Teman acara, Makan, Ngobrol, Lainnya).
 * Kartu hanya aktif kalau kategori API-nya ada, jadi filternya selalu nyata.
 * Beberapa kartu berbagi satu kategori sampai backend punya kategori yang lebih rinci.
 */
const CARDS: { label: string; match: string; icon: LucideIcon; tone: string }[] = [
  { label: 'Kondangan', match: 'acara', icon: Gem, tone: 'rose' },
  { label: 'Coffee Date', match: 'nongkrong', icon: Coffee, tone: 'sand' },
  { label: 'Dinner Date', match: 'makan', icon: UtensilsCrossed, tone: 'peach' },
  { label: 'Movie Date', match: 'nongkrong', icon: Film, tone: 'lilac' },
  { label: 'Jalan-jalan', match: 'jalan', icon: Footprints, tone: 'mint' },
  { label: 'Curhat & Ngobrol', match: 'ngobrol', icon: MessageCircleHeart, tone: 'sky' },
  { label: 'Teman Event', match: 'acara', icon: PartyPopper, tone: 'butter' },
  { label: 'Lainnya', match: 'lainnya', icon: Sparkles, tone: 'cloud' },
];

type Props = {
  categories: Category[];
  selected: string;
  onSelect: (id: string) => void;
};

export default function CategoryCards({ categories, selected, onSelect }: Props) {
  return (
    <section className="pr-section" aria-labelledby="kategori-title">
      <div className="pr-wrap">
        <div className="pr-section-head">
          <h2 id="kategori-title">Mau ditemenin buat apa?</h2>
          <p>Dinner, nonton, jalan-jalan, acara, atau ngobrol — pilih aktivitasnya dulu.</p>
        </div>
        <ul className="pr-cats">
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
                  <span className="pr-cat-icon" aria-hidden><Icon size={22} /></span>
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
