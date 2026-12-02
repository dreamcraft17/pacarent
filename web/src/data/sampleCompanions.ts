/**
 * Contoh tampilan kartu companion untuk landing (bukan profil pengguna nyata).
 * Dipakai saat belum ada talent live / sebagai preview hero.
 * Jangan menampilkan angka rating/harga palsu seolah data nyata.
 */
export type SampleCompanion = {
  id: string;
  displayName: string;
  ageHint: number;
  city: string;
  intro: string;
  activities: string[];
  /** Asset brand / ilustrasi — bukan foto profil user. */
  moodImage: string;
  tone: 'rose' | 'sand' | 'lilac' | 'mint';
};

export const SAMPLE_COMPANIONS: SampleCompanion[] = [
  {
    id: 'sample-alya',
    displayName: 'Alya',
    ageHint: 24,
    city: 'Jakarta Selatan',
    intro: 'Suka coffee date dan ngobrol santai. Cocok buat dinner atau kondangan.',
    activities: ['Coffee Date', 'Dinner', 'Ngobrol'],
    moodImage: '/home/profile-hero.webp',
    tone: 'rose',
  },
  {
    id: 'sample-raka',
    displayName: 'Raka',
    ageHint: 26,
    city: 'Bandung',
    intro: 'Teman jalan yang fleksibel — nonton, jalan-jalan, atau nemenin acara.',
    activities: ['Movie Date', 'Jalan-jalan', 'Event'],
    moodImage: '/home/talent-hero.webp',
    tone: 'sand',
  },
  {
    id: 'sample-mira',
    displayName: 'Mira',
    ageHint: 23,
    city: 'Surabaya',
    intro: 'Siap nemenin hangout ke cafe atau curhat ringan di tempat rame.',
    activities: ['Cafe', 'Curhat', 'Nongkrong'],
    moodImage: '/home/auth-duo.webp',
    tone: 'lilac',
  },
];
