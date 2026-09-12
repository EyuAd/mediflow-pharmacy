# MediFlow Pharmacy

MediFlow Pharmacy is an offline-first pharmacy management system designed for a
single pharmacy with an administrator, pharmacists, and cashiers.

## Status

Planning phase. Application scaffolding has not started.

## Confirmed deployment model

- One local Windows server running the API and PostgreSQL.
- Two to three workstations access the application through a browser on the local
  network.
- Internet is not required for authentication, stock management, sales, printing,
  reporting, or backups.
- A dedicated mini-PC and UPS are recommended for the server and network router.

## Planned stack

- ASP.NET Core / .NET 10 LTS
- React and TypeScript
- PostgreSQL 18
- Entity Framework Core
- Tailwind CSS
- xUnit, Vitest, and React Testing Library

## Planning documents

- [Product requirements](docs/product-requirements.md)
- [Architecture](docs/architecture.md)
- [Roles and permissions](docs/roles-permissions.md)
- [Database design](docs/database-design.md)
- [Security](docs/security.md)
- [Backup and recovery](docs/backup-recovery.md)
- [Testing strategy](docs/testing-strategy.md)
- [Implementation plan](docs/implementation-plan.md)
- [Decisions and open questions](docs/decisions-and-open-questions.md)

