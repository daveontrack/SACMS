# Security & Permissions

## Roles
Exactly six: `SuperAdmin`, `BusinessOwner`, `Manager`, `SalesManager`, `Salesperson`, `Accountant`.

## Enforcement points
- Controller-level `[Authorize(Roles = ...)]` attributes (see `docs/permissions.md` for the per-controller matrix).
- Business scope derived from the authenticated user server-side; client-supplied business/branch IDs are only accepted after ownership checks (e.g. SaleService validates product, branch and customer ownership).
- Notifications are queried and mutated by `RecipientUserId`; users cannot read another user's notifications.
- Audit logs restricted to `SuperAdmin, BusinessOwner, Accountant, Manager`; audit records are append-only (PostgreSQL trigger).
- SuperAdmin is platform-wide; BusinessOwner is limited to their business.

## Known gaps
- Controller-level role attributes are the primary protection; several endpoints have no automated unauthorized-access test.
- Branch isolation is enforced ad hoc and not uniformly across list queries.
- No automated IDOR tests for cross-business GET/PUT/DELETE.
- Frontend route guards are UX only; backend enforcement is authoritative.
