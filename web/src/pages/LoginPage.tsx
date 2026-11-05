import { useState, type FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import AuthLayout from '../components/layout/AuthLayout';
import { productCopy } from '../copy/productCopy';
import { useAuth } from '../auth/AuthContext';
import { getAuthRedirect } from '../auth/authRedirect';
import { api, ApiRequestError } from '../api/client';

export default function LoginPage() {
  const { login, verifyOtp } = useAuth();
  const nav = useNavigate();
  const location = useLocation();
  const [loginId, setLoginId] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const from = getAuthRedirect(location.state);
  const c = productCopy.auth;
  const initialOtpDestination = (location.state as { otpDestination?: string } | null)?.otpDestination ?? '';
  const [otpDestination, setOtpDestination] = useState(initialOtpDestination);
  const [otpCode, setOtpCode] = useState('');
  const [otpInfo, setOtpInfo] = useState(initialOtpDestination ? `Kode OTP sudah dikirim ke ${initialOtpDestination}.` : '');

  const onVerify = async (e: FormEvent) => {
    e.preventDefault();
    setError('');
    try {
      await verifyOtp(otpDestination, otpCode.trim());
      nav(from);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Kode OTP salah');
    }
  };

  const resendOtp = async () => {
    setError('');
    await api('/api/v1/auth/resend-otp', { method: 'POST', body: JSON.stringify({ destination: otpDestination }) })
      .then(() => setOtpInfo(`Kode baru dikirim ke ${otpDestination}.`))
      .catch((err) => setError(err instanceof Error ? err.message : 'Gagal kirim ulang'));
  };

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError('');
    try {
      await login(loginId, password);
      nav(from);
    } catch (err) {
      if (err instanceof ApiRequestError && err.code === 'contact_unverified') {
        const destination = (err.detail as { destination?: string } | undefined)?.destination ?? loginId;
        setOtpDestination(destination);
        setOtpInfo(err.message);
        return;
      }
      setError(err instanceof Error ? err.message : 'Nggak bisa masuk');
    }
  };

  return (
    <AuthLayout
      kicker={c.loginAsideKicker}
      title={c.loginAsideTitle}
      lead={c.loginAsideLead}
      bullets={[...c.loginBullets]}
    >
      <h2>{c.loginHeading}</h2>
      {otpDestination ? (
        <form className="v3-form" onSubmit={onVerify}>
          {otpInfo && <p className="v3-muted">{otpInfo}</p>}
          <label htmlFor="otp">Kode OTP</label>
          <input
            id="otp"
            inputMode="numeric"
            autoComplete="one-time-code"
            pattern="[0-9]{6}"
            maxLength={6}
            value={otpCode}
            onChange={(e) => setOtpCode(e.target.value)}
            required
          />
          {error && <p className="v3-error">{error}</p>}
          <button type="submit">Verifikasi</button>
          <button type="button" className="v3-link" onClick={resendOtp}>Kirim ulang kode</button>
        </form>
      ) : (
      <form className="v3-form" onSubmit={onSubmit}>
        <label htmlFor="login">Email atau nomor HP</label>
        <input
          id="login"
          autoComplete="username"
          value={loginId}
          onChange={(e) => setLoginId(e.target.value)}
          required
        />
        <label htmlFor="password">Password</label>
        <input
          id="password"
          type="password"
          autoComplete="current-password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          required
        />
        {error && <p className="v3-error">{error}</p>}
        <button type="submit">{c.loginSubmit}</button>
      </form>
      )}
      <p style={{ marginTop: '0.75rem' }}>
        <Link className="v3-link" to="/register" state={from !== '/bookings' ? { from } : undefined}>
          {c.loginRegister}
        </Link>
      </p>
    </AuthLayout>
  );
}
