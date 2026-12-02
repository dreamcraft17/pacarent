import { Link } from 'react-router-dom';

export default function AdminFooter() {
  return (
    <footer className="admin-footer">
      <div className="admin-footer-inner">
        <img src="/pacarent-logo.png" alt="PacaRent" width={1200} height={395} className="admin-footer-logo" />
        <p>Internal admin. Hanya buat tim PacaRent.</p>
        <nav aria-label="Admin">
          <Link to="/">Kembali ke aplikasi</Link>
          <Link to="/aturan">Aturan komunitas</Link>
          <Link to="/syarat">Syarat &amp; Ketentuan</Link>
        </nav>
      </div>
    </footer>
  );
}
