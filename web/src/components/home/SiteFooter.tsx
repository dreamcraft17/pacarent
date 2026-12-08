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
            Early Access masih gratis. PacaRent nggak nentuin harga antar user.
          </p>
        </div>
        <nav aria-label="Jelajahi">
          <h2 className="pr-footer-title">Jelajahi</h2>
          <ul>
            <li>
              <Link to="/">Explore</Link>
            </li>
            <li>
              <Link to="/#cara-kerja">Cara Kerja</Link>
            </li>
            <li>
              <Link to="/mitra/daftar">Jadi Companion</Link>
            </li>
          </ul>
        </nav>
        <nav aria-label="Safety">
          <h2 className="pr-footer-title">Safety</h2>
          <ul>
            <li>
              <Link to="/aturan">Community Guidelines</Link>
            </li>
            <li>
              <Link to="/syarat">Syarat &amp; Ketentuan</Link>
            </li>
          </ul>
        </nav>
        <div>
          <h2 className="pr-footer-title">Kendala atau laporan?</h2>
          <p className="pr-footer-fine">
            Kabari lewat chat di aplikasi — tim kami baca semuanya.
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
