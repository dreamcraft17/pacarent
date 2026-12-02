import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { CalendarDays, ShieldCheck, TrendingUp } from 'lucide-react';
import { api } from '../api/client';
import Panel from '../components/layout/Panel';
import { productCopy } from '../copy/productCopy';

const PERKS = [
  { icon: CalendarDays, title: 'Atur waktu dengan fleksibel', sub: 'Jadi talent sesuai ritme dan kesibukan lo. Ambil kesempatan yang cocok buat lo.' },
  { icon: ShieldCheck, title: 'Aman dan termoderasi', sub: 'Ada sistem verifikasi, panduan komunitas, dan tim moderasi untuk jaga kenyamanan lo.' },
  { icon: TrendingUp, title: 'Lebih banyak kesempatan', sub: 'Kenalan dengan banyak orang baru, perluas relasi, dan dapatkan peluang seru lainnya di PacaRent.' },
];

export default function PartnerApplyPage() {
  const [categories, setCategories] = useState<{ id: number; name: string }[]>([]);
  const [bio, setBio] = useState('');
  const [serviceNote, setServiceNote] = useState('');
  const [selected, setSelected] = useState<number[]>([]);
  const [otherService, setOtherService] = useState('');
  const [msg, setMsg] = useState('');

  useEffect(() => {
    api<{ id: number; name: string }[]>('/api/v1/categories').then(setCategories);
  }, []);

  const toggle = (id: number) => {
    setSelected((s) => (s.includes(id) ? s.filter((x) => x !== id) : [...s, id]));
  };

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    if (selected.length === 0) {
      setMsg('Pilih minimal satu layanan dulu.');
      return;
    }
    if (!serviceNote.trim()) {
      setMsg('Ceritain dulu layanan yang lo sediakan.');
      return;
    }
    const selectedServices = categories
      .filter((category) => selected.includes(category.id) && category.name.toLowerCase() !== 'lainnya')
      .map((category) => category.name);
    const otherCategory = categories.find((category) => category.name.toLowerCase() === 'lainnya');
    if (otherCategory && selected.includes(otherCategory.id)) {
      if (!otherService.trim()) {
        setMsg('Tulis dulu layanan lainnya yang lo sediakan.');
        return;
      }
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
    setMsg(productCopy.companionApply.success);
  };

  return (
    <div className="v3-page v3-page--wide talent-apply">
      <aside className="talent-apply-left">
        <p className="v3-kicker">Jadi bagian dari PacaRent</p>
        <h1>{productCopy.companionApply.title}</h1>
        <p className="v3-page-dek">{productCopy.companionApply.dek}</p>
        <img className="talent-apply-art" src="/home/talent-hero.webp" alt="" width={512} height={410} />
        <ul className="talent-apply-perks">
          {PERKS.map(({ icon: Icon, title, sub }) => (
            <li key={title}>
              <span aria-hidden><Icon size={20} /></span>
              <div><strong>{title}</strong><p>{sub}</p></div>
            </li>
          ))}
        </ul>
        <p className="v3-muted">Baca dulu <Link to="/aturan">aturan komunitas</Link> ya.</p>
      </aside>
      <Panel>
        <form className="v3-form" onSubmit={submit}>
          <label>Bio</label>
          <textarea value={bio} onChange={(e) => setBio(e.target.value)} placeholder="Ceritain tentang diri lo, vibe, minat, dan gaya ngobrol lo di sini..." required />
          <div className="v3-deal-note">
            <strong>Bikin orang gampang merasa cocok</strong>
            <p>Tulis bio yang jujur, pilih layanan yang lo bisa, lalu biar orang tahu enaknya ngajak lo ngapain.</p>
          </div>
          <label>Layanan yang lo sediakan</label>
          <textarea
            value={serviceNote}
            onChange={(e) => setServiceNote(e.target.value)}
            placeholder="Contoh: bisa nemenin ngopi, jalan santai, datang ke acara, atau ngobrol santai."
            required
            rows={4}
          />
          <p className="v3-field-hint">Tulis dengan gaya lo sendiri biar orang tahu lo bisa diajak ngapain.</p>
          {categories.map((c) => (
            <label key={c.id} className="v3-checkbox-label">
              <input type="checkbox" checked={selected.includes(c.id)} onChange={() => toggle(c.id)} />
              <span>{c.name}</span>
            </label>
          ))}
          {categories.some((c) => c.name.toLowerCase() === 'lainnya' && selected.includes(c.id)) && (
            <input
              value={otherService}
              onChange={(e) => setOtherService(e.target.value)}
              placeholder="Contoh: teman nonton, teman belajar, plus-one kondangan"
              aria-label="Layanan lainnya"
              required
            />
          )}
          <button type="submit">Bikin profil talent</button>
        </form>
        {msg && <p className="v3-muted">{msg}</p>}
      </Panel>
    </div>
  );
}
