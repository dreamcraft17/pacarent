import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Ban,
  BookOpen,
  CalendarDays,
  Flag,
  Gavel,
  Home,
  Info,
  Megaphone,
  MessageCircle,
  RefreshCw,
  Shield,
  ShieldAlert,
  Users,
} from 'lucide-react';

const TOC = [
  { id: 'syarat-dasar', no: '01', label: 'Syarat dasar', icon: Home },
  { id: 'penting', no: '', label: 'Penting untuk diingat', icon: Megaphone },
  { id: 'larangan-mutlak', no: '02', label: 'Larangan mutlak', icon: Ban },
  { id: 'larangan-perilaku', no: '03', label: 'Larangan perilaku', icon: ShieldAlert },
  { id: 'chat-jadwal', no: '04', label: 'Aturan chat & jadwal', icon: MessageCircle },
  { id: 'keselamatan', no: '05', label: 'Keselamatan pertemuan', icon: Shield },
  { id: 'pelaporan', no: '06', label: 'Pelaporan & moderasi', icon: Flag },
  { id: 'sanksi', no: '07', label: 'Sanksi', icon: Gavel },
  { id: 'tanggung-jawab', no: '08', label: 'Tanggung jawab pengguna', icon: Users },
  { id: 'pembaruan', no: '09', label: 'Pembaruan aturan', icon: RefreshCw },
] as const;

function CheckList({ items }: { items: string[] }) {
  return (
    <ul className="cg-checks">
      {items.map((item) => (
        <li key={item}>{item}</li>
      ))}
    </ul>
  );
}

export default function CommunityGuidelinesPage() {
  const [active, setActive] = useState('syarat-dasar');

  useEffect(() => {
    document.body.classList.add('pr-route-rules');
    return () => document.body.classList.remove('pr-route-rules');
  }, []);

  useEffect(() => {
    const ids = TOC.map((item) => item.id);
    const nodes = ids
      .map((id) => document.getElementById(id))
      .filter((el): el is HTMLElement => !!el);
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
    <article className="cg-page">
      <header className="cg-hero">
        <div className="cg-hero-copy">
          <p className="cg-kicker">
            <BookOpen size={14} aria-hidden /> Aturan Komunitas
          </p>
          <h1>Aturan Komunitas</h1>
          <p>
            Biar semua pengguna bisa ngobrol, ketemu, dan seru-seruan dengan aman, nyaman, dan saling menghargai.
            Yuk patuhi aturan komunitas PacaRent bareng ya. 💕
          </p>
          <p className="cg-updated">
            Berlaku bersama <Link to="/syarat">Syarat &amp; Ketentuan</Link> — diperbarui 22 Oktober 2026
          </p>
        </div>
        <div className="cg-hero-art" aria-hidden>
          <svg className="cg-heart cg-heart--a" viewBox="0 0 24 24">
            <path fill="currentColor" d="M12 21s-7-4.4-9.2-8.2C1 9.8 2.6 6 6.2 6c1.8 0 3.2 1 3.8 2.3C10.6 7 12 6 13.8 6 17.4 6 19 9.8 17.2 12.8 15 16.6 12 21 12 21z" />
          </svg>
          <svg className="cg-heart cg-heart--b" viewBox="0 0 24 24">
            <path fill="currentColor" d="M12 21s-7-4.4-9.2-8.2C1 9.8 2.6 6 6.2 6c1.8 0 3.2 1 3.8 2.3C10.6 7 12 6 13.8 6 17.4 6 19 9.8 17.2 12.8 15 16.6 12 21 12 21z" />
          </svg>
          <svg className="cg-clip" viewBox="0 0 180 210">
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
            <rect x="48" y="160" width="18" height="18" rx="5" fill="#ffe3eb" />
            <path d="M52 169.5 56 173.5 63 165.5" fill="none" stroke="#f72565" strokeWidth="2.4" strokeLinecap="round" />
            <rect x="74" y="164" width="42" height="8" rx="4" fill="#ffd0df" />
          </svg>
        </div>
      </header>

      <div className="cg-shell">
        <nav className="cg-toc" aria-label="Daftar isi Aturan Komunitas">
          <p className="cg-toc-title">Daftar Isi</p>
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
                <span>
                  {item.no ? `${item.no}  ` : ''}
                  {item.label}
                </span>
              </a>
            );
          })}
        </nav>

        <div className="cg-main">
          <section id="syarat-dasar" className="cg-section">
            <div className="cg-head">
              <span>01</span>
              <h2>Syarat dasar</h2>
            </div>
            <div className="cg-split">
              <CheckList
                items={[
                  'Usia minimal 18 tahun. Akun yang terindikasi di bawah umur langsung dinonaktifkan.',
                  'Satu orang hanya boleh memiliki satu akun.',
                  'Data yang diberikan harus benar dan terkini. Identitas palsu dilarang.',
                  'Akun tidak boleh dipindahtangankan.',
                ]}
              />
              <div className="cg-age" aria-hidden>
                <span className="cg-age-card">
                  <Users size={28} />
                </span>
                <b>18+</b>
              </div>
            </div>
          </section>

          <aside id="penting" className="cg-alert" aria-labelledby="penting-title">
            <div className="cg-alert-copy">
              <h2 id="penting-title">
                <Megaphone size={18} aria-hidden /> Penting untuk diingat
              </h2>
              <CheckList
                items={[
                  'PacaRent tempat bertemu, ngobrol, dan atur rencana secara sopan.',
                  'Semua pengguna wajib saling menghormati.',
                  'Jangan melakukan tindakan yang melanggar hukum, merugikan, atau membahayakan pengguna lain.',
                  'Pelanggaran bisa dikenai sanksi, dari peringatan sampai penutupan akun.',
                ]}
              />
            </div>
            <span className="cg-mega" aria-hidden>
              <Megaphone size={42} />
            </span>
          </aside>

          <section id="larangan-mutlak" className="cg-section">
            <div className="cg-head">
              <span>02</span>
              <h2>Larangan mutlak</h2>
            </div>
            <p className="cg-lead">
              Pelanggaran berikut langsung berujung pada pemblokiran permanen, tanpa peringatan terlebih dahulu:
            </p>
            <div className="cg-split">
              <CheckList
                items={[
                  'Transaksi atau tawaran seksual dalam bentuk apa pun.',
                  'Pengguna atau konten yang melibatkan anak atau siapa pun di bawah 18 tahun.',
                  'Kekerasan, ancaman, atau pemerasan.',
                  'Perdagangan orang, eksploitasi, atau kerja paksa.',
                  'Penipuan, termasuk meminta uang, transfer, atau data pribadi.',
                  'Penyalahgunaan narkotika, menjebak dengan minuman keras, atau memberi zat tanpa persetujuan.',
                  'Penyebaran data pribadi orang lain tanpa izin (doxing).',
                ]}
              />
              <span className="cg-shieldx" aria-hidden>
                <Shield size={54} />
                <Ban size={22} />
              </span>
            </div>
          </section>

          <section id="larangan-perilaku" className="cg-section">
            <div className="cg-head">
              <span>03</span>
              <h2>Larangan perilaku</h2>
            </div>
            <div className="cg-cards">
              <article>
                <h3>
                  <ShieldAlert size={16} aria-hidden /> Pelecehan &amp; perilaku tidak pantas
                </h3>
                <ul>
                  <li>Pelecehan seksual, komentar, gambar, atau pesan bernuansa seksual yang tidak diminta.</li>
                  <li>Merendahkan orang lain berdasarkan ras, agama, suku, gender, atau kondisi fisik.</li>
                  <li>Menguntit, atau terus menghubungi setelah diminta berhenti.</li>
                  <li>Mengancam atau memaksa pengguna lain untuk bertemu.</li>
                </ul>
              </article>
              <article>
                <h3>
                  <BookOpen size={16} aria-hidden /> Konten
                </h3>
                <ul>
                  <li>Konten vulgar, pornografi, atau eksploitatif.</li>
                  <li>Konten kekerasan atau yang menampilkan kekerasan.</li>
                  <li>Ujaran kebencian, provokasi, atau konten yang melanggar hak orang lain.</li>
                </ul>
              </article>
              <article>
                <h3>
                  <MessageCircle size={16} aria-hidden /> Spam &amp; penyalahgunaan fitur
                </h3>
                <ul>
                  <li>Spam, promosi berlebihan, atau pesan massal.</li>
                  <li>Tautan berbahaya, phishing, atau membawa orang keluar platform untuk tujuan tidak sah.</li>
                  <li>Banyak akun, bot, atau laporan palsu untuk menghindari sanksi.</li>
                </ul>
              </article>
            </div>
          </section>

          <section id="chat-jadwal" className="cg-section">
            <div className="cg-head">
              <span>04</span>
              <h2>Aturan chat &amp; jadwal</h2>
            </div>
            <div className="cg-split">
              <CheckList
                items={[
                  'Komunikasi harus sopan dan jelas. Penolakan harus dihormati.',
                  'Jadwal mencantumkan tanggal, waktu, dan lokasi. Pertemuan pertama di tempat umum.',
                  'Perubahan atau pembatalan jadwal harus diberitahukan secepat mungkin.',
                  'Dilarang mencantumkan nominal atau imbalan yang berkaitan dengan layanan seksual.',
                  'Dilarang memaksa pengguna lain pindah ke platform lain sebagai syarat pertemuan.',
                ]}
              />
              <span className="cg-deco" aria-hidden>
                <CalendarDays size={48} />
              </span>
            </div>
          </section>

          <section id="keselamatan" className="cg-section">
            <div className="cg-head">
              <span>05</span>
              <h2>Keselamatan pertemuan</h2>
            </div>
            <div className="cg-split">
              <CheckList
                items={[
                  'Pertemuan pertama harus di tempat umum yang ramai.',
                  'Beri tahu orang tepercaya tentang rencana, lokasi, dan waktu pertemuan.',
                  'Pengguna berhak menghentikan pertemuan kapan saja, tanpa wajib memberi alasan.',
                  'Jika merasa terancam, hubungi 112 atau kepolisian setempat, lalu laporkan di PacaRent.',
                ]}
              />
              <span className="cg-deco" aria-hidden>
                <Shield size={48} />
              </span>
            </div>
          </section>

          <section id="pelaporan" className="cg-section">
            <div className="cg-head">
              <span>06</span>
              <h2>Pelaporan &amp; moderasi</h2>
            </div>
            <div className="cg-split">
              <CheckList
                items={[
                  'Gunakan fitur Laporkan untuk setiap pelanggaran. Laporan jujur membantu tindak lanjut.',
                  'Laporan darurat ditangani sebagai prioritas tertinggi.',
                  'Tim moderasi dapat meminta bukti tambahan dan mengambil tindakan sementara.',
                  'Keputusan moderasi dicatat. Keberatan bisa diajukan lewat prosedur di aplikasi.',
                  'PacaRent dapat bekerja sama dengan aparat sesuai peraturan yang berlaku.',
                ]}
              />
              <span className="cg-deco" aria-hidden>
                <Flag size={48} />
              </span>
            </div>
          </section>

          <section id="sanksi" className="cg-section">
            <div className="cg-head">
              <span>07</span>
              <h2>Sanksi</h2>
            </div>
            <p className="cg-lead">Sanksi diberikan sesuai tingkat pelanggaran:</p>
            <div className="cg-table-wrap">
              <table className="cg-table">
                <thead>
                  <tr>
                    <th>Tingkat</th>
                    <th>Contoh</th>
                    <th>Sanksi</th>
                  </tr>
                </thead>
                <tbody>
                  <tr>
                    <td>Ringan</td>
                    <td>Spam kecil, kata kasar, pelanggaran jadwal</td>
                    <td>Peringatan tertulis</td>
                  </tr>
                  <tr>
                    <td>Sedang</td>
                    <td>Pelecehan verbal berulang, konten tidak pantas, pelanggaran aturan chat</td>
                    <td>Pembatasan fitur sementara atau penangguhan</td>
                  </tr>
                  <tr>
                    <td>Berat</td>
                    <td>Pelecehan seksual, ancaman, penipuan, doxing</td>
                    <td>Pemblokiran permanen</td>
                  </tr>
                  <tr>
                    <td>Sangat Berat</td>
                    <td>Eksploitasi anak, transaksi seksual, kekerasan, perdagangan orang</td>
                    <td>Pemblokiran permanen dan pelaporan ke aparat</td>
                  </tr>
                </tbody>
              </table>
            </div>
            <p className="cg-note">
              PacaRent dapat menjatuhkan sanksi langsung pada tingkat mana pun jika dianggap perlu demi keselamatan
              pengguna.
            </p>
          </section>

          <section id="tanggung-jawab" className="cg-section">
            <div className="cg-head">
              <span>08</span>
              <h2>Tanggung jawab pengguna</h2>
            </div>
            <div className="cg-split">
              <CheckList
                items={[
                  'Setiap pengguna bertanggung jawab penuh atas perilaku, komunikasi, dan keputusan pribadinya.',
                  'Aktivitas di luar aplikasi berada di luar kendali PacaRent. Pengguna wajib mematuhi hukum.',
                  'Pelanggaran dalam pertemuan tetap menjadi tanggung jawab pihak yang terlibat.',
                  'Hal di luar yang disepakati lewat platform, termasuk urusan pribadi 18+, bukan tanggung jawab PacaRent.',
                ]}
              />
              <span className="cg-deco" aria-hidden>
                <Users size={48} />
              </span>
            </div>
          </section>

          <section id="pembaruan" className="cg-section">
            <div className="cg-head">
              <span>09</span>
              <h2>Pembaruan aturan</h2>
            </div>
            <div className="cg-split">
              <CheckList
                items={[
                  'Aturan ini dapat diperbarui sewaktu-waktu. Perubahan penting diinformasikan melalui aplikasi.',
                  'Dengan terus menggunakan PacaRent setelah pembaruan, pengguna dianggap menyetujui aturan yang berlaku.',
                ]}
              />
              <span className="cg-deco" aria-hidden>
                <RefreshCw size={44} />
              </span>
            </div>
            <p className="cg-disclaimer">
              <Info size={18} aria-hidden />
              <span>
                Dokumen ini dibuat untuk menjaga keamanan, kenyamanan, dan pengalaman positif semua pengguna.
                Kalau ada yang kurang jelas, kabari kami ya.
              </span>
            </p>
          </section>
        </div>
      </div>
    </article>
  );
}
