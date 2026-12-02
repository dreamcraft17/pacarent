import type { ReactElement } from 'react';

/** Ilustrasi kecil per kategori (SVG buatan sendiri, dekoratif, 72x72). */
const heart = (x: number, y: number, s = 1, fill = '#ff2865') => (
  <path
    transform={`translate(${x} ${y}) scale(${s})`}
    d="M0 4C-3-2-10 0-8 6c1 4 6 7 8 9 2-2 7-5 8-9 2-6-5-8-8-2z"
    fill={fill}
  />
);

const ART: Record<string, ReactElement> = {
  Kondangan: (
    <>
      <rect x="6" y="14" width="60" height="52" rx="10" fill="#ffc9d8" />
      <circle cx="26" cy="30" r="9" fill="#ffe0c8" />
      <path d="M12 66V50c0-8 6-13 14-13s14 5 14 13v16z" fill="#18182d" />
      <path d="M22 38l4 8 4-8z" fill="#fff" />
      <circle cx="48" cy="32" r="8" fill="#ffe0c8" />
      <path d="M36 66V52c0-8 5-12 12-12s12 4 12 12v14z" fill="#ff7fa3" />
      <path d="M40 30c0-8 4-11 9-11s8 4 8 9c-5 0-9-2-11-5-1 4-3 6-6 7z" fill="#6b3b2a" />
      {heart(58, 14, 0.8)}
    </>
  ),
  'Coffee Date': (
    <>
      <ellipse cx="36" cy="58" rx="28" ry="8" fill="#fff" />
      <path d="M14 30h40v10c0 11-8 18-20 18s-20-7-20-18z" fill="#fff" />
      <path d="M54 33h4a7 7 0 0 1 0 14h-6" fill="none" stroke="#fff" strokeWidth="5" strokeLinecap="round" />
      <ellipse cx="34" cy="30" rx="20" ry="5" fill="#9b5a35" />
      {heart(34, 26, 0.9, '#ffe3d2')}
      <path d="M14 62c4-6 12-6 16 0z" fill="#f2b45a" />
      {heart(60, 14, 0.7)}
    </>
  ),
  'Dinner Date': (
    <>
      <ellipse cx="34" cy="56" rx="28" ry="9" fill="#fff" />
      <ellipse cx="34" cy="53" rx="20" ry="6" fill="#f4e6d8" />
      <path d="M20 52c0-8 8-12 15-10s13 5 11 10z" fill="#b5532f" />
      <path d="M52 8h10l-1 14c0 4-2 6-4 6s-4-2-4-6z" fill="#f4b8c2" opacity=".9" />
      <rect x="56" y="28" width="2.5" height="14" fill="#fff" />
      <rect x="8" y="22" width="8" height="22" rx="3" fill="#fff4cf" />
      <path d="M12 12c3 4 3 6 0 9-3-3-3-5 0-9z" fill="#ffb52e" />
    </>
  ),
  'Movie Date': (
    <>
      <path d="M10 26h34l-3 38H13z" fill="#fff" />
      <path d="M17 26l-1 38M24 26l1 38M31 26l-1 38M38 26l1 38" stroke="#ff2865" strokeWidth="5" />
      <circle cx="18" cy="22" r="7" fill="#fff0b0" />
      <circle cx="30" cy="18" r="8" fill="#ffe27a" />
      <circle cx="40" cy="23" r="6" fill="#fff0b0" />
      <rect x="44" y="30" width="24" height="30" rx="4" fill="#18182d" />
      <path d="M44 30l6-9h8l-6 9zM58 30l6-9h6l-4 9z" fill="#fff" />
      <path d="M52 40l8 5-8 5z" fill="#ff2865" />
    </>
  ),
  'Jalan-jalan': (
    <>
      <rect x="34" y="8" width="34" height="42" rx="4" fill="#fff" transform="rotate(8 51 29)" />
      <rect x="38" y="12" width="26" height="26" rx="2" fill="#8fd0e8" transform="rotate(8 51 25)" />
      <path d="M38 38l8-9 6 6 6-8 6 11z" fill="#4aa37a" transform="rotate(8 51 30)" />
      <circle cx="56" cy="20" r="3.5" fill="#ffd76a" />
      <rect x="6" y="34" width="38" height="28" rx="6" fill="#f3a583" />
      <rect x="6" y="34" width="38" height="9" rx="4" fill="#fff" opacity=".7" />
      <circle cx="25" cy="50" r="10" fill="#fff" />
      <circle cx="25" cy="50" r="6.5" fill="#18182d" />
      {heart(10, 26, 0.7)}
    </>
  ),
  'Curhat & Ngobrol': (
    <>
      <path d="M8 18a10 10 0 0 1 10-10h28a10 10 0 0 1 10 10v16a10 10 0 0 1-10 10H30L16 56V44a8 8 0 0 1-8-8z" fill="#fff" />
      <circle cx="22" cy="26" r="3.5" fill="#5b7fe8" />
      <circle cx="32" cy="26" r="3.5" fill="#5b7fe8" />
      <circle cx="42" cy="26" r="3.5" fill="#5b7fe8" />
      <path d="M50 40a8 8 0 0 1 8-8h4a8 8 0 0 1 8 8v8a8 8 0 0 1-4 7v7l-9-6h-1a8 8 0 0 1-6-8z" fill="#ffc9d8" />
      {heart(62, 44, 0.9)}
    </>
  ),
  'Teman Event': (
    <>
      <path d="M26 4h10v14H26z" fill="#9b6bd6" />
      <rect x="12" y="16" width="38" height="50" rx="7" fill="#ff5a8a" />
      <rect x="18" y="38" width="26" height="18" rx="3" fill="#fff" />
      <path d="M22 46h18M22 51h12" stroke="#18182d" strokeWidth="2.5" strokeLinecap="round" />
      <circle cx="31" cy="27" r="5" fill="#fff" />
      <path d="M58 10l3 6M64 22l6 1M56 22l-5-4" stroke="#ffb52e" strokeWidth="3" strokeLinecap="round" />
    </>
  ),
  Lainnya: (
    <>
      <rect x="10" y="16" width="48" height="40" rx="12" fill="#b9a3f0" />
      <circle cx="24" cy="36" r="4" fill="#fff" />
      <circle cx="34" cy="36" r="4" fill="#fff" />
      <circle cx="44" cy="36" r="4" fill="#fff" />
      <path d="M60 8l2 5 5 2-5 2-2 5-2-5-5-2 5-2zM12 8l1.5 3.5L17 13l-3.5 1.5L12 18l-1.500-3.500L7 13l3.500-1.500z" fill="#ffb52e" />
    </>
  ),
};

const ALIASES: Record<string, string> = {
  Nonton: 'Movie Date',
  'Teman Ngobrol': 'Curhat & Ngobrol',
  Event: 'Teman Event',
  Shopping: 'Jalan-jalan',
  Gaming: 'Curhat & Ngobrol',
  Traveling: 'Jalan-jalan',
};

export default function CategoryArt({ name }: { name: string }) {
  const key = ART[name] ? name : ALIASES[name] ?? 'Lainnya';
  return (
    <svg className="pr-cat-art" viewBox="0 0 72 72" aria-hidden focusable="false">
      {ART[key] ?? ART.Lainnya}
    </svg>
  );
}
