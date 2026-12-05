# SCMS Development Guidelines

## General
- Use meaningful names and follow C# / TypeScript conventions.
- Keep components reusable and small.
- Separate API communication from UI components.
- Keep configuration outside source code; never commit secrets.
- Use dependency injection and async I/O.
- Provide clear error handling and structured logging.
- Keep code maintainable and testable.

## Backend
- Domain has no dependencies on other SCMS projects.
- Business rules belong in Domain/Application, not controllers.
- Controllers handle HTTP concerns only.
- Use migrations for schema changes (database phase).

## Frontend
- Use TypeScript strict mode.
- Organize code by feature under `src/features`.
- Shared code goes in `app`, `components`, `hooks`, `lib`, `services`, `types`, `utils`.
- API calls live in `services`, not components.

## Configuration
- Use `.env` files locally; commit only `.env.example`.
- Backend default port: 5297. Frontend dev server: 5173.

## Verification
- `dotnet build SCMS.slnx`
- `dotnet test SCMS.Tests/SCMS.Tests.csproj`
- `npm run build`
- `npm run lint`
