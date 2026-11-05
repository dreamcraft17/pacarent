import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { api } from '../api/client';

type Me = {
  id: string;
  email?: string;
  phone?: string;
  role: string;
  contactVerified?: boolean;
  profile?: {
    fullName: string;
    city: string;
    photoUrl?: string | null;
    emergencyContactName?: string | null;
    emergencyContactPhone?: string | null;
    birthDate?: string;
    gender?: string | null;
  };
};

type AuthContextValue = {
  me: Me | null;
  loading: boolean;
  login: (login: string, password: string) => Promise<void>;
  verifyOtp: (destination: string, code: string) => Promise<void>;
  logout: () => Promise<void>;
  refreshMe: () => Promise<void>;
};

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [me, setMe] = useState<Me | null>(null);
  const [loading, setLoading] = useState(true);

  const refreshMe = useCallback(async () => {
    try {
      const data = await api<Me>('/api/v1/auth/me');
      setMe(data);
    } catch {
      setMe(null);
    }
  }, []);

  useEffect(() => {
    refreshMe().finally(() => setLoading(false));
  }, [refreshMe]);

  const login = useCallback(async (loginId: string, password: string) => {
    // The API sets the session as httpOnly cookies; the JSON body is for non-browser clients.
    // Throws ApiRequestError — code 'contact_unverified' means an OTP was just sent.
    await api('/api/v1/auth/login', {
      method: 'POST',
      body: JSON.stringify({ login: loginId, password }),
    });
    await refreshMe();
  }, [refreshMe]);

  const verifyOtp = useCallback(async (destination: string, code: string) => {
    await api('/api/v1/auth/verify-otp', {
      method: 'POST',
      body: JSON.stringify({ destination, code }),
    });
    await refreshMe();
  }, [refreshMe]);

  const logout = useCallback(async () => {
    setMe(null);
    await api('/api/v1/auth/logout', { method: 'POST' }).catch(() => undefined);
  }, []);

  const value = useMemo(
    () => ({ me, loading, login, verifyOtp, logout, refreshMe }),
    [me, loading, login, verifyOtp, logout, refreshMe],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth di luar AuthProvider');
  return ctx;
}
