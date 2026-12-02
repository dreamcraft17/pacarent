import { useEffect, useState } from 'react';
import { api } from '../api/client';
import { BarChart3, Bell, CalendarDays, CreditCard, Flag, Image, Rocket, ShieldCheck, Star, Users, Zap, type LucideIcon, ListChecks, Settings } from 'lucide-react';
import PageShell from '../components/layout/PageShell';
import Panel from '../components/layout/Panel';

interface PlatformSettings {
  skipRegistrationOtp: boolean;
  skipBookingPayment: boolean;
  earlyAccessEnabled: boolean;
  membershipCheckoutEnabled: boolean;
  boostCheckoutEnabled: boolean;
  openDateRequestEnabled: boolean;
  galleryEnabled: boolean;
  recommendationsEnabled: boolean;
  productAnalyticsEnabled: boolean;
}

const SETTING_ROWS: { key: keyof PlatformSettings; icon: LucideIcon; title: string; note: string }[] = [
  { key: 'skipRegistrationOtp', icon: ShieldCheck, title: 'Lewati verifikasi OTP saat registrasi', note: 'Aktif = user bisa daftar tanpa verifikasi nomor/email. Matikan begitu SMS/email OTP siap dipakai.' },
  { key: 'earlyAccessEnabled', icon: Zap, title: 'Mode Early Access', note: 'Aktif = semua fitur berbayar (membership, boost) terkunci dan label Early Access tampil. Matikan hanya setelah aktivasi produksi disetujui.' },
  { key: 'membershipCheckoutEnabled', icon: CreditCard, title: 'Buka checkout membership', note: 'Baru berlaku kalau Early Access mati. Pembayaran tetap mock/sandbox sampai DOKU produksi disetujui.' },
  { key: 'boostCheckoutEnabled', icon: Rocket, title: 'Buka Boost profil', note: 'Baru berlaku kalau Early Access mati.' },
  { key: 'openDateRequestEnabled', icon: CalendarDays, title: 'Open Date Request', note: 'Fitur eksperimental. Default mati.' },
  { key: 'galleryEnabled', icon: Image, title: 'Galeri foto talent', note: 'Upload galeri dengan moderasi.' },
  { key: 'recommendationsEnabled', icon: Star, title: 'Rekomendasi talent', note: 'Rekomendasi sederhana berbasis aktivitas.' },
  { key: 'productAnalyticsEnabled', icon: BarChart3, title: 'Analytics produk first-party', note: 'Event agregat tanpa data pribadi.' },
];

interface PendingPartner {
  userId: string;
  user?: { profile?: { fullName?: string; city?: string } };
}

interface AdminReport {
  id: string;
  reason: string;
  description?: string;
  status: string;
  targetId: string;
  targetType?: string;
  createdAt?: string;
}

interface AuditLog {
  id: string;
  createdAt: string;
  action: string;
  entity: string;
  entityId?: string;
}

const formatDate = (value?: string) =>
  value
    ? new Intl.DateTimeFormat('id-ID', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' }).format(
        new Date(value),
      )
    : '—';

export default function AdminPage() {
  const [pending, setPending] = useState<PendingPartner[]>([]);
  const [reports, setReports] = useState<AdminReport[]>([]);
  const [logs, setLogs] = useState<AuditLog[]>([]);
  const [settings, setSettings] = useState<PlatformSettings | null>(null);
  const [savingSettings, setSavingSettings] = useState(false);
  const [refreshing, setRefreshing] = useState(false);

  const refresh = async () => {
    setRefreshing(true);
    await Promise.allSettled([
      api<PendingPartner[]>('/api/v1/admin/partners/pending').then(setPending),
      api<AdminReport[]>('/api/v1/admin/reports').then(setReports),
      api<AuditLog[]>('/api/v1/admin/audit-logs').then(setLogs),
      api<PlatformSettings>('/api/v1/admin/settings').then(setSettings),
    ]);
    setRefreshing(false);
  };

  const updateSetting = (patch: Partial<PlatformSettings>) => {
    if (!settings) return;
    const next = { ...settings, ...patch };
    setSettings(next);
    setSavingSettings(true);
    api<PlatformSettings>('/api/v1/admin/settings', {
      method: 'PUT',
      body: JSON.stringify(next),
    })
      .then(setSettings)
      .catch((err) => {
        console.error(err);
        setSettings(settings);
      })
      .finally(() => setSavingSettings(false));
  };

  useEffect(() => {
    refresh();
  }, []);

  const openReports = reports.filter((report) => report.status.toLowerCase() !== 'resolved');
  const attentionCount = pending.length + openReports.length;

  return (
    <PageShell
      kicker="Admin command center"
      title="Command center"
      dek="Satu tempat buat jaga trust, beresin antrean verifikasi, dan pantau laporan yang masuk."
      width="wide"
      className="admin-page"
    >
      <img className="page-hero-art page-hero-art--admin" src="/home/admin-hero.webp" alt="" width={425} height={204} />
      <section className="admin-summary" aria-label="Ringkasan operasional">
        <article className="admin-stat">
          <span className="admin-stat-icon" aria-hidden><Bell size={22} /></span>
          <div>
            <span className="admin-stat-label">Perlu perhatian</span>
            <strong>{attentionCount}</strong>
            <span className="admin-stat-note">queue aktif hari ini</span>
          </div>
        </article>
        <article className="admin-stat">
          <span className="admin-stat-icon" aria-hidden><Users size={22} /></span>
          <div>
            <span className="admin-stat-label">Verifikasi</span>
            <strong>{pending.length}</strong>
            <span className="admin-stat-note">talent menunggu review</span>
          </div>
        </article>
        <article className="admin-stat">
          <span className="admin-stat-icon" aria-hidden><Flag size={22} /></span>
          <div>
            <span className="admin-stat-label">Laporan terbuka</span>
            <strong>{openReports.length}</strong>
            <span className="admin-stat-note">butuh keputusan admin</span>
          </div>
        </article>
        <button type="button" className="v3-btn-secondary admin-refresh" onClick={refresh} disabled={refreshing}>
          {refreshing ? 'Syncing…' : '↻ Refresh data'}
        </button>
      </section>

      <div className="v3-admin-stack admin-grid">
        <Panel icon={Settings} title="Pengaturan platform" className="admin-panel admin-panel--settings">
          {!settings && <p className="v3-muted">Memuat…</p>}
          {settings && (
            <div className="admin-setting-list">
              {SETTING_ROWS.map(({ key, icon: Icon, title, note }) => (
                <label key={key} className="admin-setting-row">
                  <span className="admin-setting-icon" aria-hidden><Icon size={18} /></span>
                  <span className="admin-setting-copy">
                    <strong>{title}</strong>
                    <small>{note}</small>
                  </span>
                  <input
                    type="checkbox"
                    role="switch"
                    checked={settings[key]}
                    disabled={savingSettings}
                    onChange={(e) => updateSetting({ [key]: e.target.checked })}
                  />
                </label>
              ))}
              {savingSettings && <span className="admin-saving">Menyimpan perubahan…</span>}
            </div>
          )}
        </Panel>

        <Panel icon={Users} title="Verifikasi talent" className="admin-panel admin-panel--queue">
          <div className="admin-panel-intro">
            <span className="admin-count-badge">{pending.length} pending</span>
            <span>Review identitas sebelum profil live.</span>
          </div>
          {pending.length === 0 && <div className="admin-empty"><span>✓</span><p>Semua aman. Tidak ada antrean verifikasi.</p></div>}
          {pending.map((p) => (
            <div key={p.userId} className="admin-queue-item">
              <div className="admin-avatar">{(p.user?.profile?.fullName ?? '?').charAt(0).toUpperCase()}</div>
              <div className="admin-queue-copy">
                <strong>{p.user?.profile?.fullName ?? 'Nama belum diisi'}</strong>
                <span>{p.user?.profile?.city ?? 'Kota belum diisi'} · KTP + selfie siap dicek</span>
              </div>
              <div className="admin-action-row">
                <button
                  type="button"
                  className="v3-btn-secondary"
                  onClick={() => api(`/api/v1/admin/partners/${p.userId}/approve`, { method: 'POST' }).then(refresh)}
                >
                  Approve
                </button>
                <button
                  type="button"
                  className="v3-btn-secondary v3-btn-danger"
                  onClick={() => {
                    const reason = prompt('Alasan penolakan:');
                    if (!reason) return;
                    api(`/api/v1/admin/partners/${p.userId}/reject`, {
                      method: 'POST',
                      body: JSON.stringify({ reason }),
                    }).then(refresh);
                  }}
                >
                  Reject
                </button>
              </div>
            </div>
          ))}
        </Panel>

        <Panel icon={Flag} title="Laporan" className="admin-panel admin-panel--queue">
          <div className="admin-panel-intro">
            <span className="admin-count-badge admin-count-badge--coral">{openReports.length} open</span>
            <span>Jaga percakapan dan pertemuan tetap aman.</span>
          </div>
          {reports.length === 0 && <div className="admin-empty"><span>✓</span><p>Tidak ada laporan masuk.</p></div>}
          {reports.map((r) => (
            <div key={r.id} className="admin-queue-item admin-queue-item--report">
              <div className="admin-queue-copy">
                <strong>{r.reason}</strong>
                <span>{r.targetType ?? 'Target'} · {r.status} · {formatDate(r.createdAt)}</span>
                {r.description && <small>{r.description}</small>}
              </div>
              <div className="admin-action-row">
                <button
                  type="button"
                  className="v3-btn-secondary"
                  onClick={() => api(`/api/v1/admin/reports/${r.id}/resolve`, { method: 'POST' }).then(refresh)}
                >
                  Resolve
                </button>
                <button
                  type="button"
                  className="v3-btn-secondary v3-btn-danger"
                  onClick={() => api(`/api/v1/admin/users/${r.targetId}/block`, { method: 'POST' }).then(refresh)}
                >
                  Block target
                </button>
              </div>
            </div>
          ))}
        </Panel>

        <Panel icon={ListChecks} title="Audit log" className="admin-panel admin-panel--audit">
          <div className="admin-panel-intro">
            <span className="admin-count-badge">Live trail</span>
            <span>Aktivitas admin terbaru, maksimal 20 event.</span>
          </div>
          <ul className="admin-audit-list">
            {logs.length === 0 && <li className="admin-audit-empty">Belum ada aktivitas tercatat.</li>}
            {logs.slice(0, 20).map((l) => (
              <li key={l.id}>
                <span className="admin-audit-dot" aria-hidden />
                <span><strong>{l.action.replaceAll('_', ' ')}</strong><small>{formatDate(l.createdAt)} · {l.entity}/{l.entityId}</small></span>
              </li>
            ))}
          </ul>
        </Panel>
      </div>
    </PageShell>
  );
}
