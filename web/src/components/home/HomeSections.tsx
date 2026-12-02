import { Link } from 'react-router-dom';
import {
  CalendarCheck,
  ChevronDown,
  CircleHelp,
  Coins,
  CreditCard,
  Heart,
  Lock,
  MapPin,
  Users,
  Flag,
  HandHeart,
  MessageCircle,
  Search,
  ShieldCheck,
  type LucideIcon,
} from 'lucide-react';

const STEPS: { icon: LucideIcon; art: string; title: string; sub: string }[] = [
  { icon: Search, art: '/home/step-discover.webp', title: 'Discover', sub: 'Intip foto, bio, kota, sama vibe-nya dulu. Pilih yang bikin lo penasaran.' },
  { icon: MessageCircle, art: '/home/step-chat.webp', title: 'Chat', sub: 'Kenalan lewat chat dulu. Santai aja, nggak ada paksaan.' },
  { icon: CalendarCheck, art: '/home/step-arrange.webp', title: 'Atur kesepakatan', sub: 'Waktu, tempat, dan hal pribadi lainnya dibahas langsung sama-sama, antara lo berdua.' },
  { icon: HandHeart, art: '/home/step-meet.webp', title: 'Ketemu', sub: 'Ketemu di tempat umum yang rame, abis itu bebas kasih ulasan.' },
];

export function HowItWorks() {
  return (
    <section className="pr-section pr-section--soft" id="cara-kerja" aria-labelledby="how-title">
      <div className="pr-wrap">
        <div className="pr-section-head">
          <h2 id="how-title">Kenalan dulu, atur belakangan</h2>
          <p>4 langkah dari scroll-scroll sampai ketemu. PacaRent cuma jadi tempat kalian ketemu dan ngobrol.</p>
        </div>
        <ol className="pr-steps">
          {STEPS.map(({ icon: Icon, art, title, sub }, i) => (
            <li key={title} className="pr-step">
              <span className="pr-step-no" aria-hidden>{i + 1}</span>
              <span className="pr-step-icon" aria-hidden><Icon size={22} /></span>
              <img className="pr-step-art" src={art} alt="" width={267} height={176} loading="lazy" decoding="async" />
              <h3>{title}</h3>
              <p>{sub}</p>
            </li>
          ))}
        </ol>
      </div>
    </section>
  );
}

const WHY: { art: string; title: string; sub: string }[] = [
  { art: '/home/why-verified.webp', title: 'Badge Verified', sub: 'Badge ini cuma muncul buat profil yang udah lolos proses verifikasi. Yang belum, ya nggak dikasih badge.' },
  { art: '/home/why-choice.webp', title: 'Bebas milih', sub: 'Lo yang nentuin mau ngobrol sama siapa, dan mau lanjut atau nggak. Nggak ada tekanan.' },
  { art: '/home/why-friends.webp', title: 'Murni temenan', sub: 'Buat nemenin acara, makan, jalan, atau curhat. Bukan cari jodoh, dan layanan intim atau seksual dilarang.' },
  { art: '/home/why-free.webp', title: 'Gratis selama Early Access', sub: 'Pakai PacaRent nggak dipungut biaya selama Early Access. Nanti ada membership opsional buat fitur ekstra.' },
];

export function WhyPacaRent() {
  return (
    <section className="pr-section" aria-labelledby="why-title">
      <div className="pr-wrap">
        <div className="pr-section-head">
          <h2 id="why-title">Kenapa PacaRent</h2>
          <p>Tempat nemu teman buat nemenin momen lo, dengan aturan main yang jelas.</p>
        </div>
        <ul className="pr-why">
          {WHY.map(({ art, title, sub }) => (
            <li key={title}>
              <img className="pr-why-art" src={art} alt="" width={262} height={150} loading="lazy" decoding="async" />
              <h3>{title}</h3>
              <p>{sub}</p>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

const SAFETY = [
  'Khusus 18+ ya.',
  'Ketemuan di tempat umum yang rame, apalagi pas pertama kali.',
  'Kabarin orang terdekat soal rencana lo, dan chat-nya tetap di PacaRent.',
  'Kesepakatan antar pengguna itu urusan kalian berdua. PacaRent nggak menjamin hasilnya.',
  'Ngerasa nggak nyaman? Cabut aja, terus laporin lewat chat.',
  'Data profil itu tanggung jawab masing-masing, jadi isi yang jujur.',
];

export function SafetySection() {
  return (
    <section className="pr-section pr-section--ink" id="keamanan" aria-labelledby="safety-title">
      <div className="pr-wrap pr-safety">
        <div className="pr-safety-copy">
          <p className="pr-eyebrow pr-eyebrow--light">KEAMANAN &amp; KOMUNITAS</p>
          <h2 id="safety-title">Aman itu wajib, bukan bonus.</h2>
          <p>Semua orang di PacaRent punya batas yang harus dihargain. Baca aturan mainnya dulu sebelum mulai.</p>
          <div className="pr-safety-links">
            <Link className="pr-btn pr-btn--light" to="/aturan">Aturan komunitas</Link>
            <Link className="pr-btn pr-btn--outline-light" to="/syarat">Syarat &amp; Ketentuan</Link>
          </div>
        </div>
        <img className="pr-safety-art" src="/home/safety-shield.webp" alt="" width={330} height={385} loading="lazy" />
        <ul className="pr-safety-list">
          {SAFETY.map((item) => (
            <li key={item}>
              <ShieldCheck size={18} aria-hidden /> <span>{item}</span>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

const FAQ = [
  {
    icon: Heart,
    q: 'Ini beneran cari pacar?',
    a: 'Bukan, hehe. PacaRent tempat nyari teman buat nemenin ke acara, makan, jalan, atau sekadar ngobrol. Murni temenan ya, nggak ada janji romantis, dan layanan intim atau seksual dilarang keras. Kalau ujungnya ada yang bawa perasaan, itu urusan masing-masing, bukan tanggung jawab PacaRent.',
  },
  {
    icon: Users,
    q: 'Siapa aja yang boleh pakai?',
    a: 'Khusus 18+. Isi data diri yang jujur ya. Kalau datanya bohong, itu jadi tanggung jawab masing-masing.',
  },
  {
    icon: CreditCard,
    q: 'Bayar nggak sih?',
    a: 'Selama Early Access, gratis. Nanti bakal ada membership premium, tapi opsional. Buat kenalan dan ngobrol tetap bisa dicoba tanpa bayar.',
  },
  {
    icon: Coins,
    q: 'Terus tarif dan bayarannya gimana?',
    a: 'Itu urusan lo sama temannya, disepakati langsung lewat chat. PacaRent nggak nentuin tarif, nggak megang uang lo, dan nggak ngambil komisi.',
  },
  {
    icon: ShieldCheck,
    q: 'PacaRent jamin kesepakatannya nggak?',
    a: 'Nggak ya. Kita cuma tempat kalian ketemu dan ngobrol. Isi kesepakatannya urusan kalian berdua, jadi bahas yang jelas dan lanjut kalau lo udah nyaman.',
  },
  {
    icon: CalendarCheck,
    q: 'Kalau ada yang kejadian di luar kesepakatan?',
    a: 'Apa pun yang terjadi di luar yang disepakati dan dibahas lewat platform, termasuk tindakan 18+, itu tanggung jawab orang yang melakukannya, bukan tanggung jawab PacaRent. Layanan intim atau seksual tetap dilarang, dan kalau ada yang ngelanggar, laporin ya.',
  },
  {
    icon: MapPin,
    q: 'Ketemunya di mana?',
    a: 'Di tempat umum yang rame, apalagi pas pertama kali. Rumah skip dulu ya.',
  },
  {
    icon: Lock,
    q: 'Kalau ada yang bikin nggak nyaman?',
    a: 'Cabut aja, pindah ke tempat yang aman, terus laporin lewat chat. Akun yang melanggar aturan bisa dibatasi atau diblokir.',
  },
];

export function FaqSection() {
  return (
    <section className="pr-section" aria-labelledby="faq-title">
      <div className="pr-wrap pr-faq-wrap">
        <img className="pr-faq-art" src="/home/faq-girl.webp" alt="" width={445} height={465} loading="lazy" />
        <div className="pr-faq-main">
        <div className="pr-section-head">
          <span className="pr-faq-badge"><CircleHelp size={14} aria-hidden /> FAQ</span>
          <h2 id="faq-title">Pertanyaan yang sering muncul</h2>
          <p>Yang sering ditanyain soal PacaRent. Masih bingung? Chat aja, tim kita baca kok.</p>
        </div>
        <div className="pr-faq">
          {FAQ.map((item) => (
            <details key={item.q} className="pr-faq-item">
              <summary>
                <span className="pr-faq-ico"><item.icon size={18} aria-hidden /></span>
                <span className="pr-faq-q">{item.q}</span>
                <ChevronDown size={20} aria-hidden />
              </summary>
              <p>{item.a}</p>
            </details>
          ))}
        </div>
        </div>
      </div>
    </section>
  );
}

export function BecomeTalent() {
  return (
    <section className="pr-section" aria-labelledby="talent-title">
      <div className="pr-wrap">
        <div className="pr-cta-band">
          <img className="pr-cta-art" src="/home/cta-duo.webp" alt="" width={538} height={302} loading="lazy" />
          <div>
            <h2 id="talent-title">Mau jadi yang nemenin?</h2>
            <p>Daftar jadi talent, atur profil dan batasan lo sendiri, terus mulai dikenal deh.</p>
          </div>
          <Link className="pr-btn pr-btn--light pr-btn--lg" to="/mitra/daftar">
            <Flag size={18} aria-hidden /> Jadi Talent
          </Link>
        </div>
      </div>
    </section>
  );
}
