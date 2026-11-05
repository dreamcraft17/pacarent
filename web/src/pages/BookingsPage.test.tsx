import '@testing-library/jest-dom/vitest';
import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import BookingsPage from './BookingsPage';
import { AuthProvider } from '../auth/AuthContext';

describe('BookingsPage', () => {
  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn((input: RequestInfo) => {
        const url = typeof input === 'string' ? input : input.url;
        if (url.includes('/api/v1/auth/me')) {
          return Promise.resolve({
            ok: true,
            json: async () => ({
              id: 'u1',
              email: 'user@test.com',
              role: 'User',
              profile: { fullName: 'Tester', city: 'Jakarta' },
            }),
          });
        }
        if (url.includes('/api/v1/bookings')) {
          return Promise.resolve({ ok: true, json: async () => [] });
        }
        if (url.includes('/api/v1/config/public')) {
          return Promise.resolve({
            ok: true,
            json: async () => ({
              emergencyHelpUrl: 'tel:112',
              emergencyHelpLabel: 'Hubungi 112',
            }),
          });
        }
        return Promise.resolve({ ok: false, status: 404, json: async () => ({}) });
      }),
    );
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('shows empty bookings state for logged-in user', async () => {
    render(
      <MemoryRouter>
        <AuthProvider>
          <BookingsPage />
        </AuthProvider>
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Hubungi 112/i)).toBeInTheDocument();
    });
  });
});
