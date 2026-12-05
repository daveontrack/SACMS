# SCMS Project Structure

## Repository Layout

```
/
├── backend/
│   ├── SCMS.slnx
│   ├── SCMS.Domain/
│   ├── SCMS.Application/
│   ├── SCMS.Infrastructure/
│   ├── SCMS.Api/        (SCMS.API)
│   └── SCMS.Tests/
├── frontend/
│   ├── index.html
│   ├── package.json
│   ├── vite.config.js
│   └── src/
│       ├── app/
│       ├── assets/
│       ├── components/
│       ├── features/
│       │   ├── auth/
│       │   ├── dashboard/
│       │   ├── sales/
│       │   ├── customers/
│       │   ├── products/
│       │   ├── inventory/
│       │   ├── suppliers/
│       │   ├── purchases/
│       │   ├── payments/
│       │   └── reports/
│       ├── hooks/
│       ├── lib/
│       ├── services/
│       ├── types/
│       └── utils/
├── docs/
└── README.md
```

## Backend Project Responsibilities

- `SCMS.Domain`: entities, rules, enums, value objects, exceptions.
- `SCMS.Application`: use cases, service interfaces, DTOs, validation.
- `SCMS.Infrastructure`: EF Core, repositories, external services, migrations.
- `SCMS.Api`: controllers, middleware, DI, auth config, docs, CORS.
- `SCMS.Tests`: unit/integration tests.

## Frontend Feature Organization

Feature folders are scaffolds for upcoming phases. Business logic is not implemented here yet.
Shared UI and utilities remain in their respective top-level directories.
