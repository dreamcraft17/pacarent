import { useCallback, useEffect, useMemo, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { api } from '../api/client';
import { jabodetabekFilterOptions } from '../data/jabodetabek-cities';
import { trackDiscoveryView } from '../lib/analytics';
import { useAuth } from '../auth/AuthContext';
import type { Partner } from '../components/home/TalentCard';
import {
  ActivityMarquee,
  DiscoverSection,
  FaqBand,
  FinalBand,
  HomeHero,
  SafetyBand,
  StoryBand,
  type Filters,
} from '../components/home/HomeLanding';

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

  // Tandai route home supaya navbar dan footer bisa bergaya sendiri (lihat 08-home.css).
  useEffect(() => {
    document.body.classList.add('pr-route-home');
    return () => document.body.classList.remove('pr-route-home');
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
  const loggedIn = !!me;

  return (
    <div className="hv6">
      <HomeHero loggedIn={loggedIn} />
      <ActivityMarquee />
      <DiscoverSection
        filters={filters}
        categoryOptions={categoryOptions}
        cityOptions={cityOptions}
        genderOptions={genderOptions}
        partners={partners}
        loading={loading}
        loadError={loadError}
        onChange={setFilters}
        onReset={resetFilters}
        onRetry={load}
        loggedIn={loggedIn}
      />
      <StoryBand />
      <SafetyBand />
      <FaqBand />
      <FinalBand loggedIn={loggedIn} />
    </div>
  );
}
