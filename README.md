# Ethiopia Sales and Customer Management System (SCMS)

Full-stack business management system for Ethiopian businesses.

## Stack
- Frontend: React.js + Vite + Tailwind CSS
- Backend: C# ASP.NET Core Web API (Clean Architecture)
- Database: PostgreSQL (Supabase)

## Prerequisites
- .NET SDK 10+
- Node.js 20+
- Supabase PostgreSQL database (or any PostgreSQL)

## Backend Setup
```
cd backend
cp .env.example .env  # fill values
# set environment variables from .env
dotnet restore
dotnet ef database update --project SCMS.Infrastructure/SCMS.Infrastructure.csproj --startup-project SCMS.API/SCMS.API.csproj
dotnet run --project SCMS.API/SCMS.API.csproj
```
Backend runs on http://localhost:5000 (configure via launchSettings). Swagger: http://localhost:5000/swagger

## Frontend Setup
```
cd frontend
cp .env.example .env
npm install
npm run dev
```
Frontend runs on http://localhost:5173

## Default Admin
Seeded from env vars ADMIN_EMAIL / ADMIN_PASSWORD (defaults: admin@scms.local / Admin@12345). Change in production.

## Roles
SuperAdmin, BusinessOwner, Manager, SalesManager, Salesperson, Accountant.

## Notes
- Supabase is used as managed PostgreSQL only. All auth/business logic in ASP.NET Core.
- ETB currency (ብር), Ethiopian address fields, configurable tax.
- Amharic/English localization: frontend i18n scaffold in src/locales (to be extended).

## Authentication
- JWT access tokens (2h) + refresh tokens (7d) rotated on refresh; refresh token stored in HttpOnly, Secure (prod), SameSite=Lax cookie scoped to `/api/v1/auth`; access token in memory/localStorage.
- Login rate-limited (5/min). Account lockout after 5 failed attempts (5 min).
- Seeded admin must change password on first login (`mustChangePassword`).
- Endpoints: POST /api/v1/auth/login, /logout, /refresh, /change-password, /forgot-password, /reset-password; GET /api/v1/auth/me.
- User management (SuperAdmin only): GET/POST/PUT/DELETE /api/v1/users, PUT /api/v1/users/{id}/roles, PATCH /api/v1/users/{id}/status.

## Tests
Backend:
```
cd backend
dotnet build SCMS.slnx
dotnet test SCMS.Tests/SCMS.Tests.csproj
```
Frontend:
```
cd frontend
npm run build
```
