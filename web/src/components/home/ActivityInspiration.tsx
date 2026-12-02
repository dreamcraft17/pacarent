import {
  Coffee,
  Film,
  Footprints,
  Gem,
  PartyPopper,
  UtensilsCrossed,
} from 'lucide-react';

type Activity = {
  title: string;
  lead: string;
  match: string;
  icon: typeof Coffee;
  art: string;
  tone: string;
};

/** Editorial lifestyle moments — each uses a distinct asset. */
const ACTIVITIES: Activity[] = [
  {
    title: 'Ngopi setelah kerja',
    lead: 'Lepas penat dengan coffee date yang santai.',
    match: 'nongkrong',
    icon: Coffee,
    art: '/home/hero-cafe.webp',
    tone: 'sand',
  },
  {
    title: 'Nonton film favorit',
    lead: 'Teman nonton biar screening lebih seru.',
    match: 'nongkrong',
    icon: Film,
    art: '/home/profile-hero.webp',
    tone: 'lilac',
  },
  {
    title: 'Datang ke kondangan',
    lead: 'Plus one yang nyaman buat acara keluarga.',
    match: 'acara',
    icon: Gem,
    art: '/home/auth-duo.webp',
    tone: 'rose',
  },
  {
    title: 'Weekend keliling kota',
    lead: 'Jalan-jalan, foto-foto, atau sekadar explore spot baru.',
    match: 'jalan',
    icon: Footprints,
    art: '/home/talent-hero.webp',
    tone: 'mint',
  },
  {
    title: 'Dinner sambil ngobrol',
    lead: 'Makan malam yang enaknya ditemenin ngobrol.',
    match: 'makan',
    icon: UtensilsCrossed,
    art: '/home/cta-duo.webp',
    tone: 'peach',
  },
  {
    title: 'Konser atau event',
    lead: 'Datang ke acara bareng biar lebih berani.',
    match: 'acara',
    icon: PartyPopper,
    art: '/home/admin-hero.webp',
    tone: 'butter',
  },
];

type Props = {
  categories: { id: number; name: string }[];
  onSelect: (categoryId: string) => void;
};

export default function ActivityInspiration({ categories, onSelect }: Props) {
  return (
    <section className="pr-section pr-inspire" aria-labelledby="inspire-title">
      <div className="pr-wrap">
        <div className="pr-section-head">
          <h2 id="inspire-title">Temukan teman untuk setiap momen.</h2>
          <p>Inspirasi aktivitas — pilih yang nyambung, lalu temukan companion yang cocok.</p>
        </div>
        <ul className="pr-inspire-grid">
          {ACTIVITIES.map((item) => {
            const match = categories.find((c) => c.name.toLowerCase().includes(item.match));
            const Icon = item.icon;
            return (
              <li key={item.title}>
                <button
                  type="button"
                  className={`pr-inspire-card pr-inspire-card--${item.tone}`}
                  disabled={!match}
                  onClick={() => {
                    if (!match) return;
                    onSelect(String(match.id));
                    document.getElementById('hasil')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
                  }}
                >
                  <div className="pr-inspire-media">
                    <img src={item.art} alt="" loading="lazy" decoding="async" width={400} height={280} />
                  </div>
                  <div className="pr-inspire-body">
                    <span className="pr-inspire-ico" aria-hidden>
                      <Icon size={18} />
                    </span>
                    <h3>{item.title}</h3>
                    <p>{item.lead}</p>
                  </div>
                </button>
              </li>
            );
          })}
        </ul>
      </div>
    </section>
  );
}
