import { Link } from 'react-router-dom';
import { FileText, Handshake, Layers, ShieldCheck, Users } from 'lucide-react';

export default function TermsPage() {
  return (
    <article className="terms-page terms-page--v2">
      <header className="terms-header">
        <img className="terms-art terms-art--hero" src="/home/terms-hero.webp" alt="" width={720} height={256} />
        <p className="terms-eyebrow"><FileText size={14} aria-hidden /> Sebelum mulai</p>
        <h1>Syarat &amp; Ketentuan</h1>
        <p className="terms-lead">
          Aturan mainnya PacaRent, biar lo dan talent sama-sama jelas soal batasan, tanggung jawab, dan cara pakai
          platform ini dengan aman. Singkat kok, gampang dibaca.
        </p>
        <p className="terms-updated">
          Versi ringkas · Diperbarui 19 Oktober 2026 · Berlaku bareng <Link to="/aturan">Aturan Komunitas</Link>
        </p>
      </header>

      <section className="terms-summary" aria-labelledby="terms-summary-title">
        <h2 id="terms-summary-title" className="sr-only">
          Hal penting
        </h2>
        <div className="terms-summary-item">
          <span className="terms-summary-icon" aria-hidden>
            18+
          </span>
          <div>
            <strong>18+ aja</strong>
            <span>Lo harus udah umur 18 tahun ke atas.</span>
          </div>
        </div>
        <div className="terms-summary-item">
          <span className="terms-summary-icon" aria-hidden>
            <ShieldCheck size={20} />
          </span>
          <div>
            <strong>Saling hormat</strong>
            <span>Pelecehan, ancaman, penipuan, dan spam nggak dapat tempat di PacaRent.</span>
          </div>
        </div>
        <div className="terms-summary-item">
          <span className="terms-summary-icon" aria-hidden>
            <Users size={20} />
          </span>
          <div>
            <strong>Ketemuan yang aman</strong>
            <span>Pilih tempat umum yang rame, dan sepakati jadwalnya dengan jelas.</span>
          </div>
        </div>
      </section>

      <div className="terms-layout">
        <nav className="terms-nav" aria-label="Daftar isi Syarat dan Ketentuan">
          <p className="terms-nav-title">Di halaman ini</p>
          <a href="#peran">Peran PacaRent</a>
          <a href="#syarat-umum">Syarat umum</a>
          <a href="#interaksi">Chat, jadwal &amp; ketemuan</a>
          <a href="#kesepakatan">Kesepakatan &amp; pembayaran</a>
          <a href="#penerimaan">Penerimaan</a>
        </nav>

        <div className="terms-content">
          <section id="peran" className="terms-section">
            <div className="terms-section-heading">
              <span className="terms-section-number">01</span>
              <h2>Peran PacaRent</h2>
            </div>
            <p>
              PacaRent itu platform yang mempertemukan <strong>pengguna</strong> (lo) dengan{' '}
              <strong>talent</strong> buat acara, nongkrong, makan, atau aktivitas lain yang udah disepakati
              bareng. PacaRent <strong>bukan</strong> pihak dalam kesepakatan pribadi antara lo dan talent, nggak
              ngawasin pertemuan langsung, dan nggak bisa menjamin hasilnya, cocok atau nggaknya, ketersediaan, atau
              puas atau nggaknya lo pas ketemuan.
            </p>
            <img className="terms-art terms-art--peran" src="/home/terms-peran.webp" alt="" width={370} height={195} loading="lazy" />
          </section>

          <section id="syarat-umum" className="terms-section">
            <div className="terms-section-heading">
              <span className="terms-section-number">02</span>
              <h2>Syarat umum</h2>
            </div>
            <ul>
              <li>Mau pake ini harus berumur minimal 18 tahun dan ngisi data dengan benar.</li>
              <li>
                Semua data dan informasi yang diisi atau disampaikan jadi tanggung jawab masing-masing pihak. Kalau ada
                yang salah atau palsu (misalnya ngaku umur 18 padahal aslinya 16, foto bukan punya sendiri, atau
                identitas rekayasa), <strong>PacaRent nggak bertanggung jawab</strong> atas akibat yang muncul, dan
                akun yang bersangkutan bisa langsung diblokir.
              </li>
              <li>
                Kalau ada yang bawa perasaan, itu jadi urusan masing-masing. Hal apa pun di luar yang disepakati dan
                dibahas lewat platform, termasuk tindakan khusus 18+, jadi tanggung jawab pihak yang melakukannya dan
                <strong> bukan tanggung jawab PacaRent</strong>. Layanan intim atau seksual tetap dilarang.
              </li>
              <li>Semua pihak wajib saling hormat. Pelecehan, ancaman, penipuan, atau pelanggaran hukum bisa bikin akun diblokir dan dilaporkan ke pihak berwenang.</li>
              <li>Pakai chat dan fitur jadwal di PacaRent buat mulai ngobrol dan nyusun rencana yang jelas.</li>
              <li>Lokasi, waktu, dan bentuk ketemuan harus disepakati bareng. Kalau bisa, pilih tempat umum yang aman.</li>
              <li>Data pribadi lo diproses sesuai kebijakan privasi dan aturan perlindungan data pribadi yang berlaku di Indonesia.</li>
            </ul>
          </section>

        </div>
      </div>

      <div className="terms-wide">
          <section id="interaksi" className="terms-section terms-section-callout">
            <div className="terms-section-heading">
              <span className="terms-section-number">03</span>
              <h2>Chat, jadwal &amp; ketemuan</h2>
            </div>
            <img className="terms-art terms-art--chat" src="/home/terms-chat.webp" alt="" width={550} height={335} loading="lazy" />
            <p className="terms-callout-lead">Baca bagian ini sebelum mulai chat atau ketemuan.</p>
            <ul>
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
            </ul>
          </section>

          <section id="kesepakatan" className="terms-section terms-section-pay">
            <img className="terms-art terms-art--bayar" src="/home/terms-bayar.webp" alt="" width={350} height={220} loading="lazy" />
            <div className="terms-section-heading">
              <span className="terms-section-number">04</span>
              <h2>Kesepakatan &amp; pembayaran</h2>
            </div>
            <p className="terms-pay-row"><span className="terms-pay-ico" aria-hidden><Handshake size={20} /></span><span>
              PacaRent <strong>nggak narik bayaran per janji temu</strong> dan nggak ikut campur soal kesepakatan pribadi
              antara lo dan talent, termasuk nominalnya. Kalau ada kesepakatan, pastiin kalian berdua paham dan
              setuju sebelum ketemuan.
            </span></p>
            <p className="terms-pay-row"><span className="terms-pay-ico" aria-hidden><Layers size={20} /></span><span>
              PacaRent nantinya bakal punya <strong>biaya platform</strong>, misalnya langganan premium atau fitur
              berbayar lainnya. Saat ini PacaRent masih early access, jadi belum semua fitur berbayar aktif. Kalau
              nanti diaktifin, aturan biaya, refund, dan prosesnya bakal diumumin di aplikasi sebelum berlaku.
            </span></p>
          </section>

          <section id="penerimaan" className="terms-section terms-section-accept">
            <img className="terms-art terms-art--terima" src="/home/terms-terima.webp" alt="" width={350} height={140} loading="lazy" />
            <div className="terms-section-heading">
              <span className="terms-section-number">05</span>
              <h2>Penerimaan</h2>
            </div>
            <p>
              Dengan daftar atau pakai PacaRent, lo dianggap udah baca, paham, dan setuju sama ringkasan ini.
              Aturannya bisa diperbarui, dan kalau ada perubahan penting bakal dikabarin lewat platform.
            </p>
            <p className="terms-disclaimer">
              Ini bukan nasihat hukum. Kalau ada sengketa serius atau kerugian besar, konsultasi ke penasihat hukum dan
              laporin ke aparat sesuai aturan yang berlaku.
            </p>
          </section>
      </div>
    </article>
  );
}
