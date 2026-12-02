import { useEffect, useRef, useState } from 'react';
import { MapPin, Search, SlidersHorizontal, Tag, User, X } from 'lucide-react';
import FilterMenu, { type FilterOption } from '../FilterMenu';

export type Filters = { category: string; city: string; gender: string };

type Props = {
  filters: Filters;
  categoryOptions: FilterOption[];
  cityOptions: FilterOption[];
  genderOptions: FilterOption[];
  onApply: (next: Filters) => void;
  onReset: () => void;
};

const labelOf = (options: FilterOption[], value: string) => options.find((o) => o.value === value)?.label ?? value;

export default function SearchPanel({ filters, categoryOptions, cityOptions, genderOptions, onApply, onReset }: Props) {
  const [draft, setDraft] = useState<Filters>(filters);
  const [sheetOpen, setSheetOpen] = useState(false);
  const closeRef = useRef<HTMLButtonElement>(null);

  // Kartu kategori / chip mengubah filter dari luar: samakan draft.
  useEffect(() => setDraft(filters), [filters]);

  useEffect(() => {
    if (!sheetOpen) return;
    const prevOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    closeRef.current?.focus();
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setSheetOpen(false);
    };
    document.addEventListener('keydown', onKey);
    return () => {
      document.body.style.overflow = prevOverflow;
      document.removeEventListener('keydown', onKey);
    };
  }, [sheetOpen]);

  const set = (key: keyof Filters) => (value: string) => setDraft((d) => ({ ...d, [key]: value }));

  const submit = () => {
    onApply(draft);
    setSheetOpen(false);
    document.getElementById('hasil')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  };

  const chips: { key: keyof Filters; label: string }[] = [
    filters.category && { key: 'category' as const, label: labelOf(categoryOptions, filters.category) },
    filters.city && { key: 'city' as const, label: labelOf(cityOptions, filters.city) },
    filters.gender && { key: 'gender' as const, label: labelOf(genderOptions, filters.gender) },
  ].filter(Boolean) as { key: keyof Filters; label: string }[];

  const fields = (
    <>
      <div className="pr-field">
        <span className="pr-field-label"><MapPin size={14} aria-hidden /> Lokasi</span>
        <FilterMenu label="Lokasi" placeholder="Semua kota" value={draft.city} options={cityOptions} onChange={set('city')} />
      </div>
      <div className="pr-field">
        <span className="pr-field-label"><User size={14} aria-hidden /> Gender</span>
        <FilterMenu label="Gender" placeholder="Semua" value={draft.gender} options={genderOptions} onChange={set('gender')} />
      </div>
      <div className="pr-field">
        <span className="pr-field-label"><Tag size={14} aria-hidden /> Kategori</span>
        <FilterMenu label="Kategori" placeholder="Semua kategori" value={draft.category} options={categoryOptions} onChange={set('category')} />
      </div>
    </>
  );

  return (
    <section className="pr-search" id="profil" aria-label="Cari companion">
      <form
        className="pr-search-bar"
        onSubmit={(e) => {
          e.preventDefault();
          submit();
        }}
      >
        <div className="pr-search-fields">{fields}</div>
        <button type="submit" className="pr-btn pr-btn--primary pr-search-go">
          <Search size={18} aria-hidden /> Temukan Companion
        </button>
      </form>

      <button type="button" className="pr-search-mobile" onClick={() => setSheetOpen(true)} aria-haspopup="dialog">
        <SlidersHorizontal size={18} aria-hidden />
        <span>Cari &amp; filter</span>
        {chips.length > 0 && <span className="pr-count" aria-label={`${chips.length} filter aktif`}>{chips.length}</span>}
      </button>

      {chips.length > 0 && (
        <div className="pr-chips" aria-label="Filter aktif">
          {chips.map((c) => (
            <button
              key={c.key}
              type="button"
              className="pr-chip"
              onClick={() => onApply({ ...filters, [c.key]: '' })}
              aria-label={`Hapus filter ${c.label}`}
            >
              {c.label} <X size={14} aria-hidden />
            </button>
          ))}
          <button type="button" className="pr-chip-reset" onClick={onReset}>
            Reset semua
          </button>
        </div>
      )}

      {sheetOpen && (
        <div className="pr-sheet-backdrop" onMouseDown={(e) => e.target === e.currentTarget && setSheetOpen(false)}>
          <div className="pr-sheet" role="dialog" aria-modal="true" aria-labelledby="pr-sheet-title">
            <div className="pr-sheet-head">
              <h2 id="pr-sheet-title">Temukan companion</h2>
              <button ref={closeRef} type="button" className="pr-icon-btn" onClick={() => setSheetOpen(false)} aria-label="Tutup">
                <X size={20} aria-hidden />
              </button>
            </div>
            <div className="pr-sheet-body">{fields}</div>
            <div className="pr-sheet-foot">
              <button
                type="button"
                className="pr-btn pr-btn--ghost"
                onClick={() => {
                  onReset();
                  setSheetOpen(false);
                }}
              >
                Reset
              </button>
              <button type="button" className="pr-btn pr-btn--primary" onClick={submit}>
                <Search size={18} aria-hidden /> Temukan Companion
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
