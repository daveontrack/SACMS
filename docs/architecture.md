# SCMS Architecture

## Overview

SCMS (Sales and Customer Management System for Ethiopian Retail Businesses) is a full-stack
web application built with a React + TypeScript frontend and an ASP.NET Core Web API backend.
The backend follows a layered architecture inspired by Clean Architecture. The frontend uses a
feature-based architecture.

## Backend Layers

1. **SCMS.Domain**
   - Business entities, domain rules, enumerations, value objects, domain exceptions.
   - Has no dependencies on other SCMS projects.

2. **SCMS.Application**
   - Application use cases, service interfaces, DTOs, validation, and shared abstractions.
   - Depends only on `SCMS.Domain`.

3. **SCMS.Infrastructure**
   - Database infrastructure, EF Core integration, repository implementations, external service
     implementations, database configurations, and migrations.
   - Depends on `SCMS.Application` and `SCMS.Domain`.

4. **SCMS.Api**
   - REST API controllers, HTTP request/response handling, middleware, dependency injection,
     authentication configuration, API documentation, and CORS configuration.
   - Depends on `SCMS.Application` and `SCMS.Infrastructure`.

## Dependency Rules

- Domain must not depend on other SCMS projects.
- Application depends on Domain.
- Infrastructure depends on Application and Domain.
- Api depends on Application and Infrastructure.
- Frontend communicates only through HTTP APIs.
- Frontend never accesses PostgreSQL directly.
- Business rules are not implemented in React components or API controllers.

## Frontend Architecture

The frontend is organized by feature under `src/features`. Shared code lives in `app`, `assets`,
`components`, `hooks`, `lib`, `services`, `types`, and `utils`. Each feature owns its components,
hooks, services, and types.

## API Foundation

- RESTful endpoints under `/api/v1`.
- Centralized exception handling via middleware.
- CORS restricted to approved frontend origins.
- OpenAPI/Swagger documentation in Development.
- Health endpoints: `/api/v1/health`, `/api/v1/health/live`, `/api/v1/health/ready`.
- Correlation ID propagation for request tracing.
