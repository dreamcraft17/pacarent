# PacaRent — QA project context

> **Author:** Dozer  
> **Date:** 2026-10-26

## Stack

| Layer | Tech |
|-------|------|
| API | ASP.NET Core 8, EF Core, JWT httpOnly cookie |
| Web | React 19, Vite 8, Vitest, React Router 7 |
| DB | In-memory (dev default), PostgreSQL (prod) |

## Local run

- API: `http://localhost:5050` (avoid 5000 on macOS)
- Web: `http://localhost:5173` (proxies `/api` → 5050)

## Demo accounts (in-memory dev)

| Role | Login | Password |
|------|-------|----------|
| Admin | `admin@pacarent.local` | `Admin123!` |
| Partner | `mitra@pacarent.local` | `Mitra123!` |

## Component ownership

| Area | Paths |
|------|--------|
| Auth / OTP | `AuthController`, `RegisterPage`, `LoginPage` |
| Discovery | `PartnersController`, `BrowseListPage` |
| Booking lifecycle | `BookingsController`, `PaymentsController`, `BookingsPage` |
| Trust / safety | `ReportsController`, emergency config, `CommunityGuidelinesPage` |
| Admin | `AdminController`, `AdminPage` |
| Membership | `SubscriptionsController`, `MembershipPage` |

## Known dev toggles (must be OFF in production)

- `PacaRent:SkipRegistrationOtp`
- `PacaRent:SkipBookingPayment`
- `Doku:UseSandboxMock`
- `Smtp:UseMock`

Enforced by `ProductionStartupGuard` at API boot.

## Test commands

```bash
cd api && dotnet test
cd web && npm test && npm run build
```

## Flaky / env notes

- Integration tests use in-memory DB per factory instance.
- Web tests stub `fetch`; no live API required for Vitest.
