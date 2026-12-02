import { Link } from 'react-router-dom';
import { productCopy } from '../../copy/productCopy';

export default function SiteFooter() {
  return (
    <footer className="pr-footer">
      <div className="pr-wrap pr-footer-grid">
        <div className="pr-footer-brand">
          <img src="/pacarent-logo.png" alt="PacaRent" width={1200} height={395} className="pr-footer-logo" />
          <p>{productCopy.brandTag}</p>
          <p className="pr-footer-fine">
            Khusus 18+. Ketemuan di tempat umum. Early Access gratis. PacaRent tidak menentukan harga antar pengguna.
          </p>
        </div>
        <nav aria-label="Produk">
          <h2 className="pr-footer-title">Produk</h2>
          <ul>
            <li>
              <Link to="/">Explore</Link>
            </li>
            <li>
              <Link to="/#cara-kerja">How It Works</Link>
            </li>
            <li>
              <Link to="/mitra/daftar">Jadi Companion</Link>
            </li>
            <li>
              <Link to="/#early-access">Early Access</Link>
            </li>
          </ul>
        </nav>
        <nav aria-label="Keamanan &amp; legal">
          <h2 className="pr-footer-title">Keamanan &amp; Legal</h2>
          <ul>
            <li>
              <Link to="/#keamanan">Safety</Link>
            </li>
            <li>
              <Link to="/aturan">Community Guidelines</Link>
            </li>
            <li>
              <Link to="/syarat">Syarat &amp; Ketentuan</Link>
            </li>
          </ul>
        </nav>
        <div>
          <h2 className="pr-footer-title">Bantuan</h2>
          <p className="pr-footer-fine">
            Kendala atau laporan? Kabari lewat chat di aplikasi — tim kami baca semuanya.
          </p>
        </div>
      </div>
      <div className="pr-wrap pr-footer-bottom">
        <span>© {new Date().getFullYear()} PacaRent</span>
        <span className="pr-footer-fine">Companion discovery · Early Access</span>
      </div>
    </footer>
  );
}
