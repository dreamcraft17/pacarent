import { useEffect, useState, type ReactNode } from 'react';
import { Link, useLocation } from 'react-router-dom';
import {
  CalendarDays,
  Coins,
  FileText,
  Handshake,
  Info,
  MessageCircle,
  ShieldCheck,
  UserRound,
  Users,
} from 'lucide-react';

const TOC = [
  { id: 'peran', label: 'Peran PacaRent', icon: Users },
  { id: 'syarat-umum', label: 'Syarat umum', icon: FileText },
  { id: 'interaksi', label: 'Chat, jadwal & ketemuan', icon: MessageCircle },
  { id: 'kesepakatan', label: 'Kesepakatan & pembayaran', icon: Coins },
  { id: 'penerimaan', label: 'Penerimaan', icon: Handshake },
] as const;

function CheckList({ children }: { children: ReactNode }) {
  return <ul className="sk-checks">{children}</ul>;
}

export default function TermsPage() {
  const { pathname } = useLocation();
  const standalone = pathname === '/syarat';
  const [active, setActive] = useState('peran');

  useEffect(() => {
    if (!standalone) return;
    document.body.classList.add('pr-route-terms');
    return () => document.body.classList.remove('pr-route-terms');
  }, [standalone]);

  useEffect(() => {
    const nodes = TOC.map((item) => document.getElementById(item.id)).filter((el): el is HTMLElement => !!el);
    if (!nodes.length || typeof IntersectionObserver === 'undefined') return;
    const io = new IntersectionObserver(
      (entries) => {
        const visible = entries
          .filter((e) => e.isIntersecting)
          .sort((a, b) => b.intersectionRatio - a.intersectionRatio)[0];
        if (visible?.target.id) setActive(visible.target.id);
      },
      { rootMargin: '-20% 0px -65% 0px', threshold: [0.15, 0.4, 0.7] },
    );
    nodes.forEach((n) => io.observe(n));
    return () => io.disconnect();
  }, []);

  return (
    <article className={`sk-page${standalone ? '' : ' sk-page--embed'}`}>
      <header className="sk-hero">
        <div className="sk-hero-copy">
          <p className="sk-kicker">
            <FileText size={14} aria-hidden /> Sebelum mulai
          </p>
          <h1>
            Syarat &amp; Ketentuan
            <svg className="sk-spark" viewBox="0 0 24 24" aria-hidden>
              <path fill="#ffe566" d="M12 1.5 13.6 8.4 20.5 10 13.6 11.6 12 18.5 10.4 11.6 3.5 10 10.4 8.4Z" />
            </svg>
          </h1>
          <p>
            Aturan mainnya PacaRent, biar lo dan talent sama-sama jelas soal batasan, tanggung jawab, dan cara pakai
            platform ini dengan aman. Singkat kok, gampang dibaca.
          </p>
          <p className="sk-updated">
            Versi ringkas · Diperbarui 19 Oktober 2026 · Berlaku bareng <Link to="/aturan">Aturan Komunitas</Link>
          </p>
        </div>
        <div className="sk-hero-art" aria-hidden>
          <svg className="sk-heart sk-heart--a" viewBox="0 0 24 24">
            <path fill="currentColor" d="M12 21s-7-4.4-9.2-8.2C1 9.8 2.6 6 6.2 6c1.8 0 3.2 1 3.8 2.3C10.6 7 12 6 13.8 6 17.4 6 19 9.8 17.2 12.8 15 16.6 12 21 12 21z" />
          </svg>
          <svg className="sk-spark sk-spark--art" viewBox="0 0 24 24">
            <path fill="#ffe566" d="M12 1.5 13.6 8.4 20.5 10 13.6 11.6 12 18.5 10.4 11.6 3.5 10 10.4 8.4Z" />
          </svg>
          <svg className="sk-clip" viewBox="0 0 180 210">
            <rect x="28" y="28" width="124" height="164" rx="16" fill="#fff" />
            <rect x="62" y="16" width="56" height="28" rx="10" fill="#ffd0df" />
            <circle cx="90" cy="30" r="7" fill="#f72565" />
            <rect x="48" y="64" width="18" height="18" rx="5" fill="#ffe3eb" />
            <path d="M52 73.5 56 77.5 63 69.5" fill="none" stroke="#f72565" strokeWidth="2.4" strokeLinecap="round" />
            <rect x="74" y="68" width="58" height="8" rx="4" fill="#ffd0df" />
            <rect x="48" y="96" width="18" height="18" rx="5" fill="#ffe3eb" />
            <path d="M52 105.5 56 109.5 63 101.5" fill="none" stroke="#f72565" strokeWidth="2.4" strokeLinecap="round" />
            <rect x="74" y="100" width="50" height="8" rx="4" fill="#ffd0df" />
            <rect x="48" y="128" width="18" height="18" rx="5" fill="#ffe3eb" />
            <path d="M52 137.5 56 141.5 63 133.5" fill="none" stroke="#f72565" strokeWidth="2.4" strokeLinecap="round" />
            <rect x="74" y="132" width="54" height="8" rx="4" fill="#ffd0df" />
          </svg>
          <svg className="sk-hero-shield" viewBox="0 0 88 96" aria-hidden>
            <path fill="#ff4d8d" d="M44 6c14 8 28 10 36 12v28c0 22-14 36-36 46C22 82 8 68 8 46V18c8-2 22-4 36-12Z" />
            <path fill="#fff" d="M28 48.5 39 59.5 62 34.5" stroke="#fff" strokeWidth="7" strokeLinecap="round" strokeLinejoin="round" />
          </svg>
        </div>
      </header>

      <section className="sk-summary" aria-labelledby="terms-summary-title">
        <h2 id="terms-summary-title" className="sr-only">
          Hal penting
        </h2>
        <div className="sk-summary-item">
          <span aria-hidden>18+</span>
          <div>
            <strong>18+ aja</strong>
            <p>Lo harus udah umur 18 tahun ke atas.</p>
          </div>
        </div>
        <div className="sk-summary-item">
          <span aria-hidden>
            <ShieldCheck size={20} />
          </span>
          <div>
            <strong>Saling hormat</strong>
            <p>Pelecehan, ancaman, penipuan, dan spam nggak dapat tempat di PacaRent.</p>
          </div>
        </div>
        <div className="sk-summary-item">
          <span aria-hidden>
            <Users size={20} />
          </span>
          <div>
            <strong>Ketemuan yang aman</strong>
            <p>Pilih tempat umum yang rame, dan sepakati jadwalnya dengan jelas.</p>
          </div>
        </div>
      </section>

      <div className="sk-shell">
        <nav className="sk-toc" aria-label="Daftar isi Syarat dan Ketentuan">
          <p className="sk-toc-title">Di Halaman Ini</p>
          {TOC.map((item) => {
            const Icon = item.icon;
            return (
              <a
                key={item.id}
                href={`#${item.id}`}
                className={active === item.id ? 'is-active' : undefined}
                aria-current={active === item.id ? 'true' : undefined}
              >
                <Icon size={15} aria-hidden />
                {item.label}
              </a>
            );
          })}
        </nav>

        <div className="sk-main">
          <section id="peran" className="sk-section">
            <div className="sk-head">
              <span>01</span>
              <h2>Peran PacaRent</h2>
            </div>
            <div className="sk-split">
              <p>
                PacaRent itu platform yang mempertemukan <strong>pengguna</strong> (lo) dengan{' '}
                <strong>talent</strong> buat acara, nongkrong, makan, atau aktivitas lain yang udah disepakati
                bareng. PacaRent <strong>bukan</strong> pihak dalam kesepakatan pribadi antara lo dan talent, nggak
                ngawasin pertemuan langsung, dan nggak bisa menjamin hasilnya, cocok atau nggaknya, ketersediaan, atau
                puas atau nggaknya lo pas ketemuan.
              </p>
              <span className="sk-deco" aria-hidden>
                <Users size={46} />
              </span>
            </div>
          </section>

          <section id="syarat-umum" className="sk-section">
            <div className="sk-head">
              <span>02</span>
              <h2>Syarat umum</h2>
            </div>
            <div className="sk-split">
              <CheckList>
                <li>Mau pake ini harus berumur minimal 18 tahun dan ngisi data dengan benar.</li>
                <li>
                  Semua data dan informasi yang diisi atau disampaikan jadi tanggung jawab masing-masing pihak. Kalau
                  ada yang salah atau palsu (misalnya ngaku umur 18 padahal aslinya 16, foto bukan punya sendiri, atau
                  identitas rekayasa), <strong>PacaRent nggak bertanggung jawab</strong> atas akibat yang muncul, dan
                  akun yang bersangkutan bisa langsung diblokir.
                </li>
                <li>
                  Kalau ada yang bawa perasaan, itu jadi urusan masing-masing. Hal apa pun di luar yang disepakati dan
                  dibahas lewat platform, termasuk tindakan khusus 18+, jadi tanggung jawab pihak yang melakukannya dan
                  <strong> bukan tanggung jawab PacaRent</strong>. Layanan intim atau seksual tetap dilarang.
                </li>
                <li>
                  Semua pihak wajib saling hormat. Pelecehan, ancaman, penipuan, atau pelanggaran hukum bisa bikin akun
                  diblokir dan dilaporkan ke pihak berwenang.
                </li>
                <li>Pakai chat dan fitur jadwal di PacaRent buat mulai ngobrol dan nyusun rencana yang jelas.</li>
                <li>Lokasi, waktu, dan bentuk ketemuan harus disepakati bareng. Kalau bisa, pilih tempat umum yang aman.</li>
                <li>
                  Data pribadi lo diproses sesuai kebijakan privasi dan aturan perlindungan data pribadi yang berlaku di
                  Indonesia.
                </li>
              </CheckList>
              <span className="sk-deco" aria-hidden>
                <UserRound size={46} />
              </span>
            </div>
          </section>

          <section id="interaksi" className="sk-section sk-callout">
            <div className="sk-head">
              <span>03</span>
              <h2>Chat, jadwal &amp; ketemuan</h2>
            </div>
            <p className="sk-lead">Baca bagian ini sebelum mulai chat atau ketemuan.</p>
            <div className="sk-split">
              <CheckList>
                <li>
                  Lo bisa langsung chat tanpa nunggu match atau persetujuan dulu. Talent bebas bales, nyepakatin
                  jadwal, atau nolak ajakan sesuai waktu dan kenyamanannya.
                </li>
                <li>
                  Chat atau jadwal yang udah disepakati <strong>bukan jaminan</strong> ketemuannya pasti jadi atau
                  kalian berdua bakal cocok. Kalau ada perubahan, pembatalan, atau batasan, omongin dengan jelas.
                </li>
                <li>
                  Ketemu di tempat umum, kasih tahu orang yang lo percaya soal rencananya, pakai fitur bagikan rencana
                  kalau udah tersedia, dan langsung cabut kalau ngerasa nggak aman. Kalau darurat, hubungi layanan
                  darurat.
                </li>
                <li>
                  Fitur laporan dan moderasi PacaRent membantu nindak pelanggaran aturan platform, tapi{' '}
                  <strong>nggak menggantikan</strong> tanggung jawab masing-masing pihak, dan nggak menjamin ganti
                  rugi atau penyelesaian sengketa di luar layanan platform.
                </li>
              </CheckList>
              <span className="sk-deco" aria-hidden>
                <CalendarDays size={46} />
              </span>
            </div>
          </section>

          <section id="kesepakatan" className="sk-section">
            <div className="sk-head">
              <span>04</span>
              <h2>Kesepakatan &amp; pembayaran</h2>
            </div>
            <div className="sk-split">
              <CheckList>
                <li>
                  PacaRent <strong>nggak narik bayaran per janji temu</strong> dan nggak ikut campur soal kesepakatan
                  pribadi antara lo dan talent, termasuk nominalnya. Kalau ada kesepakatan, pastiin kalian berdua paham
                  dan setuju sebelum ketemuan.
                </li>
                <li>
                  PacaRent nantinya bakal punya <strong>biaya platform</strong>, misalnya langganan premium atau fitur
                  berbayar lainnya. Saat ini PacaRent masih early access, jadi belum semua fitur berbayar aktif. Kalau
                  nanti diaktifin, aturan biaya, refund, dan prosesnya bakal diumumin di aplikasi sebelum berlaku.
                </li>
              </CheckList>
              <span className="sk-deco" aria-hidden>
                <Coins size={46} />
              </span>
            </div>
          </section>

          <section id="penerimaan" className="sk-section">
            <div className="sk-head">
              <span>05</span>
              <h2>Penerimaan</h2>
            </div>
            <div className="sk-split">
              <p>
                Dengan daftar atau pakai PacaRent, lo dianggap udah baca, paham, dan setuju sama ringkasan ini.
                Aturannya bisa diperbarui, dan kalau ada perubahan penting bakal dikabarin lewat platform.
              </p>
              <span className="sk-deco" aria-hidden>
                <Handshake size={46} />
              </span>
            </div>
            <p className="sk-disclaimer">
              <Info size={18} aria-hidden />
              <span>
                Ini bukan nasihat hukum. Kalau ada sengketa serius atau kerugian besar, konsultasi ke penasihat hukum
                dan laporin ke aparat sesuai aturan yang berlaku.
              </span>
            </p>
          </section>
        </div>
      </div>
    </article>
  );
}
