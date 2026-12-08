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
  /** Ilustrasi demo — bukan foto profil user. */
  moodImage: string;
  tone: 'rose' | 'sand' | 'lilac' | 'mint';
};

export const SAMPLE_COMPANIONS: SampleCompanion[] = [
  {
    id: 'sample-alya',
    displayName: 'Alya',
    ageHint: 24,
    city: 'Jakarta Selatan',
    intro: 'Suka coffee date & ngobrol santai. Cocok dinner atau plus-one kondangan.',
    activities: ['Coffee Date', 'Dinner'],
    moodImage: '/home/demo/demo-alya.webp',
    tone: 'rose',
  },
  {
    id: 'sample-raka',
    displayName: 'Raka',
    ageHint: 26,
    city: 'Jakarta Barat',
    intro: 'Teman jalan fleksibel — nonton, keliling kota, atau nemenin acara.',
    activities: ['Nonton', 'Jalan-jalan'],
    moodImage: '/home/demo/demo-raka.webp',
    tone: 'sand',
  },
  {
    id: 'sample-luna',
    displayName: 'Luna',
    ageHint: 25,
    city: 'Tangerang',
    intro: 'Suka event, traveling singkat, hangout di tempat rame.',
    activities: ['Event', 'Travel'],
    moodImage: '/home/demo/demo-luna.webp',
    tone: 'lilac',
  },
];
