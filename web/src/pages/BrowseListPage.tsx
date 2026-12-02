import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { api } from '../api/client';
import { jabodetabekFilterOptions } from '../data/jabodetabek-cities';
import LaunchEmptyState from '../components/LaunchEmptyState';
import { trackDiscoveryView } from '../lib/analytics';
import { productCopy } from '../copy/productCopy';
import { useAuth } from '../auth/AuthContext';
import Hero from '../components/home/Hero';
import SearchPanel, { type Filters } from '../components/home/SearchPanel';
import CategoryCards from '../components/home/CategoryCards';
import ActivityInspiration from '../components/home/ActivityInspiration';
import TalentCard, { type Partner } from '../components/home/TalentCard';
import SampleDiscoveryGrid from '../components/home/SampleDiscoveryGrid';
import {
  BecomeTalent,
  EarlyAccessSection,
  FaqSection,
  FinalCta,
  HowItWorks,
  SafetySection,
  WhyPacaRent,
} from '../components/home/HomeSections';

type Category = { id: number; name: string };

export default function BrowseListPage() {
  const { me } = useAuth();
  const { hash } = useLocation();
  const [categories, setCategories] = useState<Category[]>([]);
  const [partners, setPartners] = useState<Partner[]>([]);
  const [filters, setFilters] = useState<Filters>({ category: '', city: '', gender: '' });
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState(false);
  const { category, city, gender } = filters;

  useEffect(() => {
    trackDiscoveryView();
  }, []);

  useEffect(() => {
    api<Category[]>('/api/v1/categories').then(setCategories).catch(console.error);
  }, []);

  useEffect(() => {
    if (!hash) return;
    const el = document.getElementById(hash.slice(1));
    if (el) el.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }, [hash]);

  const load = useCallback(() => {
    setLoading(true);
    setLoadError(false);
    const q = new URLSearchParams();
    if (category) q.set('category', category);
    if (city) q.set('city', city);
    if (gender) q.set('gender', gender);
    api<Partner[]>(`/api/v1/partners?${q}`)
      .then(setPartners)
      .catch(() => {
        setLoadError(true);
        setPartners([]);
      })
      .finally(() => setLoading(false));
  }, [category, city, gender]);

  useEffect(() => {
    load();
  }, [load]);

  const categoryOptions = useMemo(
    () => [
      { value: '', label: 'Semua aktivitas' },
      ...categories.map((c) => ({
        value: String(c.id),
        label: c.name.toLowerCase() === 'sewa pacar' ? 'Teman jalan' : c.name,
      })),
    ],
    [categories],
  );
  const cityOptions = useMemo(() => jabodetabekFilterOptions('Semua kota (Jabodetabek)'), []);
  const genderOptions = useMemo(
    () => [
      { value: '', label: 'Semua' },
      { value: 'Male', label: 'Pria' },
      { value: 'Female', label: 'Wanita' },
    ],
    [],
  );

  const resetFilters = () => setFilters({ category: '', city: '', gender: '' });
  const hasFilter = !!(category || city || gender);
  const setCategory = (id: string) => setFilters((f) => ({ ...f, category: id }));

  return (
    <div className="pr-home">
      <Hero showRegister={!me} />
      <div className="pr-wrap">
        <SearchPanel
          filters={filters}
          categoryOptions={categoryOptions}
          cityOptions={cityOptions}
          genderOptions={genderOptions}
          onApply={setFilters}
          onReset={resetFilters}
        />
      </div>

      <CategoryCards categories={categories} selected={category} onSelect={setCategory} />

      <section className="pr-section pr-results pr-results--discovery" id="hasil" aria-labelledby="results-title">
        <div className="pr-wrap">
          <div className="pr-section-head pr-section-head--discovery">
            <p className="pr-eyebrow">COMPANION DISCOVERY</p>
            <h2 id="results-title">Temukan Companion</h2>
            <p>Kenalan dengan orang yang cocok sama kamu. Fokus ke minat dan aktivitas — bukan harga.</p>
          </div>

          {loadError && (
            <div className="pr-alert" role="alert">
              <p>Servernya lagi nggak nyambung. Coba lagi ya.</p>
              <button type="button" className="pr-btn pr-btn--ghost pr-btn--sm" onClick={load}>
                Coba lagi
              </button>
            </div>
          )}

          {loading && (
            <div className="pr-grid pr-grid--discovery" aria-busy="true" aria-label="Lagi muat profil">
              {[0, 1, 2, 3].map((i) => (
                <div key={i} className="pr-card pr-card--skeleton" />
              ))}
            </div>
          )}

          {!loading && !loadError && partners.length > 0 && (
            <>
              <p className="pr-result-count" aria-live="polite">
                {partners.length} companion{hasFilter ? ' sesuai filter' : ''}
              </p>
              <div className="pr-grid pr-grid--discovery">
                {partners.map((p) => (
                  <TalentCard key={p.id} p={p} />
                ))}
                {partners.length < 3 && (
                  <Link className="pr-card pr-card--promo" to="/register">
                    <span className="pr-badge">{productCopy.discover.earlyAccessBadge}</span>
                    <h2 className="pr-card-name">Masih dikit yang gabung</h2>
                    <p className="pr-card-bio">Daftar sekarang biar bisa kenalan duluan.</p>
                    <span className="pr-card-cta">{productCopy.discover.earlyAccessCta}</span>
                  </Link>
                )}
              </div>
            </>
          )}

          {!loading && !loadError && partners.length === 0 && !hasFilter && (
            <>
              <SampleDiscoveryGrid showRegisterCta />
              <LaunchEmptyState
                id="browse-launch-title"
                showUserRegister
                secondaryHref="/syarat"
                secondaryLabel={productCopy.launchEmpty.ctaTerms}
              />
            </>
          )}

          {!loading && !loadError && partners.length === 0 && hasFilter && (
            <section className="pr-empty" aria-labelledby="filter-empty-title">
              <h2 id="filter-empty-title">{productCopy.discover.filterEmptyTitle}</h2>
              <p>{productCopy.discover.filterEmptyLead}</p>
              <button type="button" className="pr-btn pr-btn--primary" onClick={resetFilters}>
                {productCopy.discover.filterReset}
              </button>
            </section>
          )}
        </div>
      </section>

      <ActivityInspiration categories={categories} onSelect={setCategory} />
      <HowItWorks />
      <BecomeTalent />
      <WhyPacaRent />
      <SafetySection />
      <EarlyAccessSection />
      <FaqSection />
      <FinalCta />
    </div>
  );
}
