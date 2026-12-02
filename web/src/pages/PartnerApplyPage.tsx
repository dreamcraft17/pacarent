import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { CalendarDays, ShieldCheck, Users } from 'lucide-react';
import { api } from '../api/client';
import Panel from '../components/layout/Panel';
import { productCopy } from '../copy/productCopy';

const PERKS = [
  {
    icon: Users,
    title: 'Kenalan dengan caramu',
    sub: 'Bangun profil, pilih aktivitas, dan temukan koneksi baru. Kamu bebas menerima atau menolak.',
  },
  {
    icon: ShieldCheck,
    title: 'Aman dan termoderasi',
    sub: 'Ada verifikasi sesuai proses yang berlaku, panduan komunitas, dan jalur laporan.',
  },
  {
    icon: CalendarDays,
    title: 'Fleksibel',
    sub: 'Atur batasan dan ketersediaanmu sendiri. Ini bukan lowongan kerja dan tidak ada jaminan penghasilan.',
  },
];

const STEPS = ['Tentang kamu', 'Aktivitas', 'Kirim'];

export default function PartnerApplyPage() {
  const [categories, setCategories] = useState<{ id: number; name: string }[]>([]);
  const [bio, setBio] = useState('');
  const [serviceNote, setServiceNote] = useState('');
  const [selected, setSelected] = useState<number[]>([]);
  const [otherService, setOtherService] = useState('');
  const [msg, setMsg] = useState('');
  const [step, setStep] = useState(0);
  const [submitted, setSubmitted] = useState(false);

  useEffect(() => {
    api<{ id: number; name: string }[]>('/api/v1/categories').then(setCategories);
  }, []);

  const toggle = (id: number) => {
    setSelected((s) => (s.includes(id) ? s.filter((x) => x !== id) : [...s, id]));
  };

  const labelOf = (name: string) => (name.toLowerCase() === 'sewa pacar' ? 'Teman jalan' : name);

  const goNext = () => {
    setMsg('');
    if (step === 0) {
      if (!bio.trim() || bio.trim().length < 20) {
        setMsg('Ceritakan tentang dirimu minimal beberapa kalimat (sekitar 20 karakter).');
        return;
      }
    }
    if (step === 1) {
      if (selected.length === 0) {
        setMsg('Pilih minimal satu aktivitas.');
        return;
      }
      if (!serviceNote.trim()) {
        setMsg('Ceritakan aktivitas yang kamu suka ditemani.');
        return;
      }
      const otherCategory = categories.find((category) => category.name.toLowerCase() === 'lainnya');
      if (otherCategory && selected.includes(otherCategory.id) && !otherService.trim()) {
        setMsg('Tulis dulu aktivitas lainnya.');
        return;
      }
    }
    setStep((s) => Math.min(s + 1, STEPS.length - 1));
  };

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setMsg('');
    const selectedServices = categories
      .filter((category) => selected.includes(category.id) && category.name.toLowerCase() !== 'lainnya')
      .map((category) => labelOf(category.name));
    const otherCategory = categories.find((category) => category.name.toLowerCase() === 'lainnya');
    if (otherCategory && selected.includes(otherCategory.id)) {
      selectedServices.push(otherService.trim());
    }
    const fd = new FormData();
    fd.append('bio', bio);
    selected.forEach((id) => fd.append('categoryIds', String(id)));
    selectedServices.forEach((service) => fd.append('services', service));
    fd.append('serviceDescription', serviceNote.trim());
    try {
      await api('/api/v1/partners/apply', { method: 'POST', body: fd });
    } catch (err) {
      setMsg(err instanceof Error ? err.message : 'Nggak bisa dikirim. Coba lagi ya.');
      return;
    }
    setSubmitted(true);
    setMsg(productCopy.companionApply.success);
  };

  return (
    <div className="v3-page v3-page--wide talent-apply">
      <aside className="talent-apply-left">
        <p className="v3-kicker">Jadi Companion</p>
        <h1>{productCopy.companionApply.title}</h1>
        <p className="v3-page-dek">{productCopy.companionApply.dek}</p>
        <img className="talent-apply-art" src="/home/talent-hero.webp" alt="" width={512} height={410} />
        <ul className="talent-apply-perks">
          {PERKS.map(({ icon: Icon, title, sub }) => (
            <li key={title}>
              <span aria-hidden>
                <Icon size={20} />
              </span>
              <div>
                <strong>{title}</strong>
                <p>{sub}</p>
              </div>
            </li>
          ))}
        </ul>
        <p className="v3-muted">
          Khusus 18+. Baca dulu <Link to="/aturan">community guidelines</Link>.
        </p>
      </aside>
      <Panel>
        {submitted ? (
          <div className="talent-apply-done">
            <h2>Pengajuan terkirim</h2>
            <p>{productCopy.companionApply.success}</p>
            <Link className="pr-btn pr-btn--primary" to="/">
              Kembali ke Explore
            </Link>
          </div>
        ) : (
          <form className="v3-form" onSubmit={submit}>
            <ol className="talent-steps" aria-label="Langkah pengajuan">
              {STEPS.map((label, i) => (
                <li key={label} className={i === step ? 'is-current' : i < step ? 'is-done' : undefined}>
                  <span>{i + 1}</span> {label}
                </li>
              ))}
            </ol>

            {step === 0 && (
              <>
                <label htmlFor="talent-bio">Perkenalan &amp; kepribadian</label>
                <textarea
                  id="talent-bio"
                  value={bio}
                  onChange={(e) => setBio(e.target.value)}
                  placeholder="Aktivitas favoritku… Weekend ideal menurutku… Topik yang bisa aku obrolin berjam-jam…"
                  required
                  rows={6}
                />
                <p className="v3-field-hint">Tulis dengan gaya sendiri biar orang tahu vibes-mu.</p>
              </>
            )}

            {step === 1 && (
              <>
                <label>Aktivitas yang kamu suka</label>
                <textarea
                  value={serviceNote}
                  onChange={(e) => setServiceNote(e.target.value)}
                  placeholder="Contoh: suka nemenin ngopi, jalan santai, datang ke acara, atau ngobrol santai."
                  required
                  rows={4}
                />
                <p className="v3-field-hint">Pilih kategori yang cocok. Tidak ada tarif atau paket harga di sini.</p>
                {categories.map((c) => (
                  <label key={c.id} className="v3-checkbox-label">
                    <input type="checkbox" checked={selected.includes(c.id)} onChange={() => toggle(c.id)} />
                    {labelOf(c.name)}
                  </label>
                ))}
                {categories.some((c) => c.name.toLowerCase() === 'lainnya' && selected.includes(c.id)) && (
                  <>
                    <label htmlFor="other-service">Aktivitas lainnya</label>
                    <input
                      id="other-service"
                      value={otherService}
                      onChange={(e) => setOtherService(e.target.value)}
                      placeholder="Contoh: belanja, gaming online, traveling singkat"
                    />
                  </>
                )}
              </>
            )}

            {step === 2 && (
              <div className="talent-review">
                <h2>Review &amp; kirim</h2>
                <p>
                  Dengan mengirim, kamu menyatakan berusia 18+, setuju mengikuti{' '}
                  <Link to="/aturan">community guidelines</Link>, dan memahami bahwa PacaRent tidak menjamin
                  penghasilan atau jumlah kenalan.
                </p>
                <p className="v3-muted">Bio: {bio.slice(0, 120)}{bio.length > 120 ? '…' : ''}</p>
                <p className="v3-muted">Aktivitas: {serviceNote.slice(0, 120)}{serviceNote.length > 120 ? '…' : ''}</p>
              </div>
            )}

            {msg && !submitted && (
              <p className="pr-form-error" role="alert">
                {msg}
              </p>
            )}

            <div className="talent-apply-actions">
              {step > 0 && (
                <button type="button" className="pr-btn pr-btn--ghost" onClick={() => setStep((s) => s - 1)}>
                  Kembali
                </button>
              )}
              {step < STEPS.length - 1 ? (
                <button type="button" className="pr-btn pr-btn--primary" onClick={goNext}>
                  Lanjut
                </button>
              ) : (
                <button type="submit" className="pr-btn pr-btn--primary">
                  Kirim pengajuan
                </button>
              )}
            </div>
          </form>
        )}
      </Panel>
    </div>
  );
}
