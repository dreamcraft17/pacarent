import { Link } from 'react-router-dom';
import {
  CalendarCheck,
  ChevronDown,
  CircleHelp,
  Coins,
  CreditCard,
  Flag,
  Heart,
  Lock,
  MapPin,
  MessageCircle,
  Search,
  UserPlus,
  ShieldCheck,
  Users,
  type LucideIcon,
} from 'lucide-react';

const STEPS: { icon: LucideIcon; art: string; title: string; sub: string }[] = [
  {
    icon: Search,
    art: '/home/step-discover.webp',
    title: 'Discover',
    sub: 'Temukan companion berdasarkan minat dan aktivitas yang kamu suka.',
  },
  {
    icon: MessageCircle,
    art: '/home/step-chat.webp',
    title: 'Connect',
    sub: 'Kenalan lewat chat dan cari tahu apakah kalian cocok. Tidak ada paksaan.',
  },
  {
    icon: CalendarCheck,
    art: '/home/step-arrange.webp',
    title: 'Make a Plan',
    sub: 'Diskusikan aktivitas, waktu, dan tempat yang nyaman. Urusan pribadi antar kalian di chat — platform tidak ikut menentukan harga.',
  },
  {
    icon: Heart,
    art: '/home/step-meet.webp',
    title: 'Meet',
    sub: 'Kalau sudah sama-sama setuju, nikmati aktivitas bersama di tempat umum dengan aman.',
  },
];

export function HowItWorks() {
  return (
    <section className="pr-section pr-section--soft" id="cara-kerja" aria-labelledby="how-title">
      <div className="pr-wrap">
        <div className="pr-section-head">
          <h2 id="how-title">Kenalan dulu, atur bareng.</h2>
          <p>
            Empat langkah sederhana. Tidak wajib ketemu — kamu bebas berhenti kapan saja.
          </p>
        </div>
        <ol className="pr-steps">
          {STEPS.map(({ icon: Icon, art, title, sub }, i) => (
            <li key={title} className="pr-step">
              <span className="pr-step-no" aria-hidden>
                {i + 1}
              </span>
              <span className="pr-step-icon" aria-hidden>
                <Icon size={22} />
              </span>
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
  {
    art: '/home/why-choice.webp',
    title: 'Kenalan dengan caramu',
    sub: 'Temukan orang berdasarkan aktivitas dan minat yang kamu suka — bukan swipe kosong.',
  },
  {
    art: '/home/why-friends.webp',
    title: 'Bebas menentukan pilihan',
    sub: 'Kamu yang pilih dengan siapa kenalan. Bebas menolak interaksi apa pun tanpa tekanan.',
  },
  {
    art: '/home/why-verified.webp',
    title: 'Privasi dan kenyamanan',
    sub: 'Chat di platform, laporkan atau blokir bila perlu. Badge Verified hanya untuk yang lolos proses cek.',
  },
  {
    art: '/home/why-free.webp',
    title: 'Gratis selama Early Access',
    sub: 'Fitur inti gratis sekarang. Nanti mungkin ada membership premium opsional — bukan tarif companion.',
  },
];

export function WhyPacaRent() {
  return (
    <section className="pr-section" aria-labelledby="why-title">
      <div className="pr-wrap">
        <div className="pr-section-head">
          <h2 id="why-title">Lebih dari sekadar teman jalan.</h2>
          <p>Platform companion discovery dengan pilihan di tanganmu dan aturan main yang jelas.</p>
        </div>
        <ul className="pr-why pr-why--bento">
          {WHY.map(({ art, title, sub }, i) => (
            <li key={title} className={`pr-why-card pr-why-card--${i + 1}`}>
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

export const SAFETY = [
  { title: 'Khusus 18+', body: 'Hanya dewasa. Usia di bawah 18 tidak diizinkan.' },
  { title: 'Persetujuan bersama', body: 'Setiap koneksi harus nyaman dan saling setuju. Tidak wajib ketemu.' },
  { title: 'Batas pribadi', body: 'Hormati batasan. Tolak atau cabut kapan saja tanpa tekanan.' },
  { title: 'Tempat umum', body: 'Pertemuan pertama di tempat rame — bukan tempat sepi.' },
  { title: 'Lapor & blokir', body: 'Tidak nyaman? Laporkan lewat chat. Akun yang melanggar bisa dibatasi.' },
  { title: 'Tanpa layanan seksual', body: 'Harassment, pemaksaan, penipuan, dan layanan intim dilarang.' },
];

export function SafetySection() {
  return (
    <section className="pr-section pr-section--ink pr-section--safety" id="keamanan" aria-labelledby="safety-title">
      <div className="pr-wrap pr-safety">
        <div className="pr-safety-copy">
          <p className="pr-eyebrow pr-eyebrow--light">SAFETY &amp; TRUST</p>
          <h2 id="safety-title">Aman itu wajib, bukan bonus.</h2>
          <p>Setiap koneksi harus dibangun dengan rasa nyaman, persetujuan, dan saling menghargai.</p>
          <div className="pr-safety-links">
            <Link className="pr-btn pr-btn--light" to="/aturan">
              Community guidelines
            </Link>
            <Link className="pr-btn pr-btn--outline-light" to="/syarat">
              Syarat &amp; Ketentuan
            </Link>
          </div>
        </div>
        <img className="pr-safety-art" src="/home/safety-shield.webp" alt="" width={330} height={385} loading="lazy" />
        <ul className="pr-safety-list">
          {SAFETY.map((item) => (
            <li key={item.title}>
              <ShieldCheck size={18} aria-hidden />
              <span>
                <strong>{item.title}</strong>
                <span className="pr-safety-body">{item.body}</span>
              </span>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

export function EarlyAccessSection() {
  return (
    <section className="pr-section" id="early-access" aria-labelledby="early-title">
      <div className="pr-wrap">
        <div className="pr-early-band">
          <div>
            <p className="pr-eyebrow">EARLY ACCESS</p>
            <h2 id="early-title">Kenalan lebih dulu. Gratis selama Early Access.</h2>
            <p>
              Akses fitur inti platform gratis sekarang: discover, profil, chat, dan ajukan jadi companion.
              Di masa depan mungkin ada fitur premium opsional (filter lanjutan, boost, dan sejenisnya) —
              bukan tarif companion dan bukan komisi dari pertemuan.
            </p>
          </div>
          <Link className="pr-btn pr-btn--primary pr-btn--lg" to="/register">
            Gabung Early Access
          </Link>
        </div>
      </div>
    </section>
  );
}

export const FAQ: { icon: LucideIcon; q: string; a: string }[] = [
  {
    icon: Heart,
    q: 'Apa itu PacaRent?',
    a: 'Platform companion discovery untuk orang dewasa: temukan companion buat ngopi, nonton, jalan-jalan, acara, atau ngobrol. Kenalan dulu, atur aktivitas bareng kalau sama-sama nyaman.',
  },
  {
    icon: Users,
    q: 'Apakah PacaRent aplikasi dating?',
    a: 'Bukan dating app untuk cari pasangan permanen. Fokusnya companionship dan aktivitas bersama. Bukan janji romantis, dan layanan intim/seksual dilarang keras.',
  },
  {
    icon: MessageCircle,
    q: 'Apa yang dimaksud dengan companion?',
    a: 'Companion adalah pengguna yang membuka profil untuk kenalan dan aktivitas sosial (ngopi, nonton, jalan, acara, dll). Mereka bebas menerima atau menolak ajakan.',
  },
  {
    icon: CreditCard,
    q: 'Apakah PacaRent gratis?',
    a: 'Ya — fitur inti gratis selama Early Access. Nanti mungkin ada membership premium opsional untuk fitur platform tambahan, bukan untuk “membeli” companion.',
  },
  {
    icon: Coins,
    q: 'Apakah PacaRent menentukan tarif companion?',
    a: 'Tidak. PacaRent tidak menentukan harga, tidak memegang uang antar pengguna, tidak memproses pembayaran pertemuan, dan tidak mengambil komisi. Urusan keuangan pribadi antar pengguna di luar platform.',
  },
  {
    icon: Flag,
    q: 'Bagaimana cara menjadi companion?',
    a: 'Daftar akun (18+), lalu ajukan lewat “Jadi Companion”. Lengkapi profil dan aktivitas; tim kami review sesuai alur yang ada. Tidak ada jaminan penghasilan.',
  },
  {
    icon: CalendarCheck,
    q: 'Apakah saya wajib bertemu setelah chat?',
    a: 'Tidak. Chat tidak berarti wajib ketemu. Kamu dan companion bebas berhenti kapan saja.',
  },
  {
    icon: ShieldCheck,
    q: 'Apakah pengguna harus berusia 18 tahun ke atas?',
    a: 'Ya. PacaRent khusus 18+. Data usia yang tidak jujur menjadi tanggung jawab masing-masing.',
  },
  {
    icon: Lock,
    q: 'Bagaimana cara melaporkan pengguna?',
    a: 'Laporkan lewat chat/fitur laporan di aplikasi. Tim moderasi meninjau laporan sesuai aturan komunitas.',
  },
  {
    icon: Heart,
    q: 'Apakah PacaRent menyediakan layanan seksual?',
    a: 'Tidak. Layanan seksual, eksploitasi, dan pemaksaan dilarang. Pelanggaran dapat berujung pembatasan atau pemblokiran akun.',
  },
  {
    icon: CreditCard,
    q: 'Apakah PacaRent akan memiliki fitur premium?',
    a: 'Mungkin. Model jangka panjang mengarah ke freemium (filter lanjutan, boost, dll). Belum ada harga atau komitmen fitur yang dijamin sekarang.',
  },
  {
    icon: MapPin,
    q: 'Ketemunya di mana?',
    a: 'Di tempat umum yang rame, terutama pertemuan pertama. Rumah sebaiknya ditunda.',
  },
];

export function FaqSection() {
  return (
    <section className="pr-section" aria-labelledby="faq-title">
      <div className="pr-wrap pr-faq-wrap">
        <img className="pr-faq-art" src="/home/faq-girl.webp" alt="" width={445} height={465} loading="lazy" />
        <div className="pr-faq-main">
          <div className="pr-section-head">
            <span className="pr-faq-badge">
              <CircleHelp size={14} aria-hidden /> FAQ
            </span>
            <h2 id="faq-title">Pertanyaan yang sering muncul</h2>
            <p>Jawaban singkat sesuai model produk saat ini. Masih bingung? Chat tim kami di dalam aplikasi.</p>
          </div>
          <div className="pr-faq">
            {FAQ.map((item) => (
              <details key={item.q} className="pr-faq-item">
                <summary>
                  <span className="pr-faq-ico">
                    <item.icon size={18} aria-hidden />
                  </span>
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
    <section className="pr-section" id="jadi-companion" aria-labelledby="talent-title">
      <div className="pr-wrap pr-wrap--cta">
        <div className="pr-talent-banner">
          <div className="pr-talent-banner-copy">
            <h2 id="talent-title">Mau jadi yang nemenin?</h2>
            <p>
              Suka kenalan sama orang baru, ngobrol, atau jalan bareng? Bikin profilmu, atur batasan sendiri, dan mulai
              dikenal di PacaRent. Lo bebas nerima atau nolak ajakan. Khusus 18+. Nggak ada jaminan penghasilan — ini
              bukan lowongan kerja.
            </p>
            <ul className="pr-talent-checks">
              <li>Profil &amp; aktivitas yang lo pilih sendiri</li>
              <li>Badge Verified buat yang lolos cek</li>
              <li>Ikuti aturan komunitas &amp; hormati batasan orang lain</li>
            </ul>
            <div className="pr-talent-actions">
              <Link className="pr-btn pr-btn--primary pr-btn--lg" to="/mitra/daftar">
                <UserPlus size={18} aria-hidden /> Jadi Talent
              </Link>
              <Link className="pr-btn pr-btn--ghost pr-btn--lg" to="/aturan">
                Baca aturan
              </Link>
            </div>
          </div>
          <div className="pr-talent-banner-visual" aria-hidden>
            <img
              src="/home/cta-talent-visual.webp"
              alt=""
              width={835}
              height={535}
              loading="lazy"
              decoding="async"
            />
          </div>
        </div>
      </div>
    </section>
  );
}

export function HomeStatement() {
  return (
    <section className="pr-statement" aria-labelledby="statement-title">
      <div className="pr-wrap">
        <h2 id="statement-title">Kenalan dulu. Ketemu kalau sama-sama mau.</h2>
        <p>
          Pilih companion dari aktivitas yang kamu suka. Chat dulu, atur bareng kalau sudah nyaman, dan kamu
          bebas berhenti kapan saja.
        </p>
        <div className="pr-statement-actions">
          <a className="pr-btn pr-btn--primary pr-btn--lg" href="#hasil">
            Temukan Companion
          </a>
          <Link className="pr-btn pr-btn--ghost pr-btn--lg" to="/register">
            Gabung gratis
          </Link>
        </div>
      </div>
    </section>
  );
}

export function FinalCta() {
  return (
    <section className="pr-section pr-section--soft pr-final-band" aria-labelledby="final-cta-title">
      <div className="pr-wrap pr-final-cta">
        <h2 id="final-cta-title">Rencana seru dimulai dari kenalan.</h2>
        <p>Gratis selama Early Access. Temukan companion yang cocok dengan aktivitas dan kepribadianmu.</p>
        <div className="pr-hero-cta">
          <a className="pr-btn pr-btn--primary pr-btn--lg" href="#hasil">
            Mulai Explore
          </a>
          <Link className="pr-btn pr-btn--ghost pr-btn--lg" to="/register">
            Gabung Early Access
          </Link>
          <Link className="pr-btn pr-btn--ghost pr-btn--lg" to="/mitra/daftar">
            Jadi Companion
          </Link>
        </div>
      </div>
    </section>
  );
}
