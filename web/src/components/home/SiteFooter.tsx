import { Link } from 'react-router-dom';
import { productCopy } from '../../copy/productCopy';

export default function SiteFooter() {
  return (
    <footer className="pr-footer">
      <div className="pr-wrap pr-footer-grid">
        <div className="pr-footer-brand">
          <img src="/pacarent-logo.png" alt="PacaRent" width={1200} height={395} className="pr-footer-logo" />
          <p>{productCopy.brandTag}</p>
          <p className="pr-footer-fine">Khusus 18+. Pertemuan di tempat umum. Early access, gratis.</p>
        </div>
        <nav aria-label="Jelajah">
          <h2 className="pr-footer-title">Jelajah</h2>
          <ul>
            <li><Link to="/">Explore</Link></li>
            <li><Link to="/#cara-kerja">Cara Kerja</Link></li>
            <li><Link to="/#keamanan">Keamanan</Link></li>
            <li><Link to="/mitra/daftar">Jadi Talent</Link></li>
          </ul>
        </nav>
        <nav aria-label="Legal">
          <h2 className="pr-footer-title">Legal</h2>
          <ul>
            <li><Link to="/syarat">Syarat &amp; Ketentuan</Link></li>
            <li><Link to="/aturan">Aturan komunitas</Link></li>
          </ul>
        </nav>
        <div>
          <h2 className="pr-footer-title">Bantuan</h2>
          <p className="pr-footer-fine">
            Ada kendala atau mau lapor sesuatu? Kabari lewat chat di dalam aplikasi, tim kami baca semuanya.
          </p>
        </div>
      </div>
      <div className="pr-wrap pr-footer-bottom">
        <span>© {new Date().getFullYear()} PacaRent</span>
      </div>
    </footer>
  );
}
