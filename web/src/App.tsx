import { Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { AuthProvider, useAuth } from './auth/AuthContext';
import AdminPage from './pages/AdminPage';
import BookingsPage from './pages/BookingsPage';
import ChatsPage from './pages/ChatsPage';
import BrowseListPage from './pages/BrowseListPage';
import LoginPage from './pages/LoginPage';
import MembershipPage from './pages/MembershipPage';
import PartnerApplyPage from './pages/PartnerApplyPage';
import PartnerDetailPage from './pages/PartnerDetailPage';
import ProfilePage from './pages/ProfilePage';
import RegisterPage from './pages/RegisterPage';
import TermsPage from './pages/TermsPage';
import CommunityGuidelinesPage from './pages/CommunityGuidelinesPage';
import BottomNav from './components/BottomNav';
import SiteNav from './components/home/SiteNav';
import SiteFooter from './components/home/SiteFooter';
import AdminFooter from './components/home/AdminFooter';

function Shell() {
  const { pathname } = useLocation();
  const isAdminRoute = pathname === '/admin';
  const isLanding = pathname === '/';
  const hideBottomNav = pathname === '/login' || pathname === '/register' || isAdminRoute;

  return (
    <div className="app app-v3">
      <SiteNav admin={isAdminRoute} />
      <main className={`v3-main${isLanding ? ' v3-main--landing' : ''}${hideBottomNav ? '' : ' v3-main--nav'}`}>
        <Routes>
          <Route path="/" element={<BrowseListPage />} />
          <Route path="/cari" element={<Navigate to="/" replace />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/syarat" element={<TermsPage />} />
          <Route path="/aturan" element={<CommunityGuidelinesPage />} />
          <Route path="/mitra/:id" element={<PartnerDetailPage />} />
          <Route path="/mitra/daftar" element={<RequireAuth><PartnerApplyPage /></RequireAuth>} />
          <Route path="/profile" element={<RequireAuth><ProfilePage /></RequireAuth>} />
          <Route path="/membership" element={<RequireAuth><MembershipPage /></RequireAuth>} />
          <Route path="/bookings" element={<RequireAuth><BookingsPage /></RequireAuth>} />
          <Route path="/chat" element={<RequireAuth><ChatsPage /></RequireAuth>} />
          <Route path="/admin" element={<RequireAdmin><AdminPage /></RequireAdmin>} />
        </Routes>
      </main>
      {!hideBottomNav && <BottomNav />}
      {isAdminRoute ? <AdminFooter /> : <SiteFooter />}
    </div>
  );
}

function RequireAuth({ children }: { children: React.ReactNode }) {
  const { me, loading } = useAuth();
  const location = useLocation();
  if (loading) return <p className="v3-muted">Lagi muat…</p>;
  if (!me) {
    return (
      <Navigate
        to="/login"
        replace
        state={{ from: `${location.pathname}${location.search}${location.hash}` }}
      />
    );
  }
  return children;
}

function RequireAdmin({ children }: { children: React.ReactNode }) {
  const { me, loading } = useAuth();
  if (loading) return <p className="v3-muted">Lagi muat…</p>;
  if (!me || me.role !== 'Admin') return <Navigate to="/" replace />;
  return children;
}

export default function App() {
  return (
    <AuthProvider>
      <Shell />
    </AuthProvider>
  );
}
