/** Dev: kosong → Vite proxy /api. Vercel: set VITE_API_BASE ke origin API (https://…). */
function apiUrl(path: string): string {
  if (path.startsWith('http://') || path.startsWith('https://')) {
    return path;
  }
  const normalized = path.startsWith('/') ? path : `/${path}`;
  const base = import.meta.env.VITE_API_BASE?.replace(/\/$/, '') ?? '';
  return base ? `${base}${normalized}` : normalized;
}

export function apiAssetUrl(path: string | null | undefined): string {
  if (!path) return '';
  if (path.startsWith('http://') || path.startsWith('https://')) return path;
  const normalized = path.startsWith('/') ? path : `/${path}`;
  const base = import.meta.env.VITE_API_BASE?.replace(/\/$/, '') ?? '';
  return base ? `${base}${normalized}` : normalized;
}

/** Error body every API error carries: `{ code, message, detail? }`. */
export class ApiRequestError extends Error {
  readonly status: number;
  readonly code: string;
  readonly detail: unknown;

  constructor(status: number, code: string, message: string, detail?: unknown) {
    super(message);
    this.name = 'ApiRequestError';
    this.status = status;
    this.code = code;
    this.detail = detail;
  }
}

// One refresh in flight at a time — parallel 401s all wait for the same attempt.
let refreshInFlight: Promise<boolean> | null = null;

function refreshSession(): Promise<boolean> {
  refreshInFlight ??= fetch(apiUrl('/api/v1/auth/refresh'), { method: 'POST', credentials: 'include' })
    .then((res) => res.ok)
    .catch(() => false)
    .finally(() => {
      refreshInFlight = null;
    });
  return refreshInFlight;
}

async function toError(res: Response): Promise<ApiRequestError> {
  const body = await res.json().catch(() => null);
  return new ApiRequestError(
    res.status,
    body?.code ?? 'http_error',
    body?.message || body?.Message || res.statusText || 'Nggak bisa diproses',
    body?.detail,
  );
}

/**
 * Access + refresh tokens live in httpOnly cookies the API sets on login/register/
 * refresh — never in localStorage, which any injected script could read.
 * `credentials: 'include'` makes the browser attach them automatically.
 * An expired access token (401) triggers one silent refresh + retry.
 */
export async function api<T>(
  path: string,
  options: RequestInit = {},
): Promise<T> {
  const headers = new Headers(options.headers);
  if (!headers.has('Content-Type') && options.body !== undefined && !(options.body instanceof FormData)) {
    headers.set('Content-Type', 'application/json');
  }

  const send = () => fetch(apiUrl(path), { ...options, headers, credentials: 'include' });
  let res = await send();

  const isAuthEndpoint = path.includes('/auth/login') || path.includes('/auth/refresh') || path.includes('/auth/register');
  if (res.status === 401 && !isAuthEndpoint && (await refreshSession())) {
    res = await send();
  }

  if (!res.ok) {
    throw await toError(res);
  }
  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}
