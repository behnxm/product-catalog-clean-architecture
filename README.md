# Product Catalog REST API (Clean Architecture)

I built **ProductCatalogCleanArchitecture** as a production-grade, reference backend REST API for managing a hierarchical product catalog—covering categories, products, configurable option groups, and selectable product options. My goal was to show how Clean Architecture, CQRS, Domain-Driven invariants, and modern **.NET 11** tooling fit together cleanly without auth or frontend noise obscuring the core design.

## Tech Stack

- **.NET 11** (`net11.0`) & **C# 15** (`LangVersion: latest`)
- **Entity Framework Core 11** (`11.0.1`) & **SQL Server** (`Microsoft.EntityFrameworkCore.SqlServer`)
- **Mediator** (`3.0.2` — source-generated `Mediator.Abstractions` & `Mediator.SourceGenerator`, MIT)
- **FluentValidation** (`12.2.0` — `FluentValidation` & `FluentValidation.DependencyInjectionExtensions`)
- **OpenAPI & Swagger UI** (`Microsoft.AspNetCore.OpenApi` `11.0.1` + `Swashbuckle.AspNetCore.SwaggerUI` `11.0.1`)
- **Health Checks** (`Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` `11.0.1`)

## Clean Architecture at a Glance

Dependencies strictly point inward—`ProductCatalog.Domain` has zero project references and zero NuGet packages:

```mermaid
flowchart LR
    Api["ProductCatalog.Api"] --> App["ProductCatalog.Application"]
    Api --> Infra["ProductCatalog.Infrastructure"]
    Infra --> App
    App --> Domain["ProductCatalog.Domain"]
```

- **`ProductCatalog.Domain`**: Entities (`Category`, `Product`, `ProductOptionGroup`, `ProductOption`), value objects (`Money`, `Sku`, `Slug`), `BaseEntity` (`Guid.CreateVersion7()`), `Result`/`Error`, and repository contracts.
- **`ProductCatalog.Application`**: CQRS commands, queries, `FluentValidation` validators, `LoggingBehavior`, `ValidationBehavior`, DTOs, and explicit compile-time mapping extensions.
- **`ProductCatalog.Infrastructure`**: `ProductCatalogDbContext`, fluent EF Core configurations with SQL Server filtered unique indexes (`[IsRemoved] = 0`), `AuditableAndSoftDeleteInterceptor`, repositories, `UnitOfWork`, Code-First migrations, and `DatabaseSeeder`.
- **`ProductCatalog.Api`**: Thin REST controllers dispatching via `ISender`, RFC 7807 `GlobalExceptionHandler`, `ResultExtensions`, `/health`, `/openapi/v1.json`, and Swagger UI at `/swagger`.

## Documentation

| Guide | What You Will Learn |
| :--- | :--- |
| [`docs/architecture.md`](docs/architecture.md) | Architecture, folder map, package placement, and mini-ADRs for every design decision |
| [`docs/data-and-workflow.md`](docs/data-and-workflow.md) | Database ER diagram, value object persistence, and end-to-end request/error/soft-delete traces |
| [`docs/how-to-run.md`](docs/how-to-run.md) | Prerequisites, LocalDB/SQL Server/Docker setup, `appsettings.Local.json`, migrations, and Swagger walkthrough |
| [`docs/engineering-guide.md`](docs/engineering-guide.md) | Junior-to-mid-level guide explaining every pattern, EF Core optimization, and Mediator v3 gotcha in the repo |

## Quick Start

```bash
dotnet restore
dotnet build --configuration Release
dotnet run --project src/ProductCatalog.Api
```

Once running in `Development`, open **`http://localhost:5146/swagger`** (or **`https://localhost:7286/swagger`**) to explore and call all endpoints directly. See [`docs/how-to-run.md`](docs/how-to-run.md) for SQL Server / Docker connection options and a step-by-step Swagger test walkthrough.
