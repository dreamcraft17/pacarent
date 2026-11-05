import '@testing-library/jest-dom/vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import BrowseListPage from './BrowseListPage';
import { AuthProvider } from '../auth/AuthContext';

describe('BrowseListPage', () => {
  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn((input: RequestInfo) => {
        const url = typeof input === 'string' ? input : input.url;
        if (url.includes('/api/v1/auth/me')) {
          return Promise.resolve({ ok: false, status: 401, json: async () => ({}) });
        }
        if (url.includes('/api/v1/categories')) {
          return Promise.resolve({
            ok: true,
            json: async () => [{ id: 1, name: 'Sewa pacar' }],
          });
        }
        if (url.includes('/api/v1/partners')) {
          return Promise.resolve({
            ok: true,
            json: async () => [
              {
                id: 'p1',
                fullName: 'Rina Test',
                city: 'Jakarta',
                bio: 'Test bio',
                rating: 4.5,
                reviewCount: 2,
                categories: ['Sewa pacar'],
              },
            ],
          });
        }
        return Promise.resolve({ ok: false, status: 404, json: async () => ({}) });
      }),
    );
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('loads partner cards from API', async () => {
    render(
      <MemoryRouter>
        <AuthProvider>
          <BrowseListPage />
        </AuthProvider>
      </MemoryRouter>,
    );

    expect(await screen.findByRole('heading', { name: /Rina Test/i })).toBeInTheDocument();
  });
});
