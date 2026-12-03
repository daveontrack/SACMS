# SCMS Deployment Guide

## 1. Production Architecture

- **Frontend**: React 19 + Vite static build served by a CDN/static host (Netlify, Vercel, Azure Static Web Apps, or Nginx).
- **Backend**: ASP.NET Core Web API (.NET 10) container or App Service behind a reverse proxy with HTTPS termination.
- **Database**: PostgreSQL on Supabase (connection pooler, port 5432).
- **Storage**: local `wwwroot/uploads` is used today; for multi-instance production move to private object storage (Supabase Storage or S3) — see section 7.

## 2. Required Environment Variables

### Backend
| Variable | Required | Notes |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | yes | `Production` |
| `SUPABASE_DB_HOST` / `CONNECTION_STRING` | yes | pooler host or full connection string |
| `SUPABASE_DB_PORT` | yes | `5432` |
| `SUPABASE_DB_NAME` | yes | `postgres` |
| `SUPABASE_DB_USERNAME` | yes | `postgres.<project-ref>` |
| `SUPABASE_DB_PASSWORD` | yes | never commit |
| `JWT_SECRET` | yes | random ≥ 32 bytes; startup fails otherwise |
| `JWT_ISSUER`, `JWT_AUDIENCE` | yes | e.g. `SCMS` |
| `FRONTEND_URL` | yes | comma-separated CORS allowlist |
| `RESEND_API_KEY`, `EMAIL_FROM` | optional | transactional email |
| `RUN_MIGRATIONS` | optional | `true` only in controlled deploy jobs |

Startup fails fast in non-Development when database or JWT secrets are missing or the JWT key is the development default.

### Frontend
| Variable | Notes |
|---|---|
| `VITE_API_URL` | public API base, e.g. `https://api.example.com/api/v1`. Never put secrets in `VITE_*` — they are embedded in the bundle. |

## 3. Supabase Database Setup

1. Create the project and copy the **pooler** connection details.
2. Store credentials in the host's secret manager, not in the repository.
3. Enable SSL (`SSL Mode=Require`).
4. Keep a dedicated application role; do not use the Supabase superuser for the API.

## 4. Migration Deployment Procedure

```bash
cd backend
export SUPABASE_DB_HOST=... SUPABASE_DB_USERNAME=... SUPABASE_DB_PASSWORD=...
dotnet ef database update \
  --project SCMS.Infrastructure/SCMS.Infrastructure.csproj \
  --startup-project SCMS.API/SCMS.API.csproj
```

- Review the SQL first: `dotnet ef migrations script --idempotent -o migrations.sql`.
- Never run `database drop` or destructive migrations against production.
- Take a database backup before applying migrations.
- The application does **not** auto-migrate in Production (only Development or `RUN_MIGRATIONS=true`).

## 5. Backend Deployment

```bash
dotnet publish backend/SCMS.API/SCMS.API.csproj -c Release -o ./publish
```

Run behind HTTPS; set `ASPNETCORE_ENVIRONMENT=Production`, provide secrets, expose only port 8080 to the proxy. Verify `/api/v1/health/live` and `/api/v1/health/ready`.

## 6. Frontend Deployment

```bash
cd frontend
VITE_API_URL=https://api.example.com/api/v1 npm ci && npm run build
# deploy ./dist
```

Configure SPA fallback to `index.html` for client-side routes. Ensure the API CORS allowlist contains the frontend origin.

## 7. File Storage

Uploads currently land in `wwwroot/uploads` (`/uploads/...`). For production:
- Use a private bucket; keep objects non-public.
- Validate extension, MIME type and size server-side.
- Generate unique names (GUID prefix).
- Serve downloads through authenticated endpoints or short-lived signed URLs.

## 8. Domain and HTTPS

- Point `app.example.com` (frontend) and `api.example.com` (backend) DNS records at the hosts.
- Terminate TLS at the proxy/load balancer; enable HSTS (the API sends `Strict-Transport-Security` on HTTPS).
- Redirect HTTP → HTTPS.
- Set the frontend API URL to the HTTPS API origin so refresh cookies (`SameSite`/`Secure`) work.

## 9. Health Check Verification

```bash
curl -f https://api.example.com/api/v1/health/live   # 200 when process is up
curl -f https://api.example.com/api/v1/health/ready  # 200 only when DB is reachable
```

`/ready` returns `503` with a generic body when the database is unavailable. Responses never include connection strings or stack traces.

## 10. Backup and Recovery

- Supabase: enable daily automated backups (Point-in-Time Recovery on paid plans).
- Before each migration, take a manual backup: Supabase dashboard → Database → Backups.
- Test restore into a staging project at least quarterly.
- Back up uploaded files separately (bucket versioning or object lifecycle).

## 11. Rollback Procedures

1. **Application**: redeploy the previous container/build artifact.
2. **Database**: restore the pre-migration backup if a migration is not backward compatible. Prefer additive, backward-compatible migrations so app rollback alone is enough.
3. **Frontend**: redeploy the previous `dist` artifact.
4. Audit records are append-only (trigger-blocked UPDATE/DELETE); do not attempt to roll them back.

## 12. Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| Startup: *Missing required configuration* | secret not set | set DB/JWT env vars |
| Startup: *JWT_SECRET must be set...* | dev key in production | set a random 32+ byte key |
| `/ready` returns 503 | DB unreachable / wrong pooler | check host, user, password, SSL |
| 401 after ~15 min | access token expired | client refreshes via `/auth/refresh`; verify cookie scope and HTTPS |
| CORS error in browser | origin missing | add origin to `FRONTEND_URL` |
| Migrations not applied | Production never auto-migrates | run the migration step |
