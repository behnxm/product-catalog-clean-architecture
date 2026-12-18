# Architecture & Design Decisions

In this document, I walk through how I structured **ProductCatalogCleanArchitecture**, why I placed every project and folder where it lives, and the exact trade-offs behind each architectural choice.

---

## 1. Overview & Philosophy

I built this repository as a focused, production-grade **backend REST API** for managing a hierarchical product catalog (categories, products, option groups, and selectable product options). Rather than organizing code around technical roles alone (like a traditional N-Layer app where `Controllers -> Services -> DataAccess` ends up tightly coupling business rules to Entity Framework Core), I structured the solution around **Clean Architecture** and the **Dependency Inversion Principle**.

In my experience, N-Layer architectures start cleanly on day one and degrade by month six: controllers begin calling `DbContext` directly, validation scatters across endpoints and services, and domain rules get bypassed whenever a second entry point is added. Clean Architecture solves that by enforcing one non-negotiable rule: **dependencies always point inward toward the domain core**.

```mermaid
flowchart LR
    Api["ProductCatalog.Api<br/>(Composition Root, REST Controllers, Swagger UI)"]
    Infra["ProductCatalog.Infrastructure<br/>(EF Core 11, SQL Server, Repositories, Interceptors)"]
    App["ProductCatalog.Application<br/>(CQRS Handlers, FluentValidation, Behaviors, DTOs)"]
    Domain["ProductCatalog.Domain<br/>(Entities, Value Objects, Enums, Interfaces)"]

    Api --> App
    Api --> Infra
    Infra --> App
    App --> Domain
```

Look closely at that graph:

- **`ProductCatalog.Domain`** sits at the center and depends on **nothing**.
- **`ProductCatalog.Application`** depends only on **`ProductCatalog.Domain`**. It defines *what* the system does using commands, queries, and repository interfaces—without knowing whether data lives in SQL Server, PostgreSQL, or memory.
- **`ProductCatalog.Infrastructure`** depends on **`ProductCatalog.Application`** (and transitively `ProductCatalog.Domain`) to implement persistence, database interceptors, and seeding.
- **`ProductCatalog.Api`** is strictly the **Composition Root** and HTTP transport layer. Its controllers dispatch commands and queries through Mediator's `ISender` and never touch `ProductCatalogDbContext`, EF Core, or repository implementations directly.

### Intentional Scope Boundaries

I deliberately excluded **Authentication/Authorization** and **any frontend UI** from this repository. This codebase is consumed exclusively through **OpenAPI (`/openapi/v1.json`)** and **Swagger UI (`/swagger`)** so that every Clean Architecture boundary, CQRS pipeline, EF Core mapping, and domain invariant remains crystal clear without auth boilerplate or client-side scaffolding getting in the way.

---

## 2. Solution & Project Breakdown (The 4 Projects)

The solution ([`ProductCatalog.slnx`](../ProductCatalog.slnx)) shares common compiler and target settings via [`Directory.Build.props`](../Directory.Build.props) (`net11.0`, `LangVersion=latest` for C# 15, `Nullable=enable`, `ImplicitUsings=enable`, `AnalysisLevel=latest`).

### 2.1 `ProductCatalog.Domain`
- **Core Responsibility:** Encapsulate enterprise business rules, aggregate invariants, value objects, domain enums, domain exceptions, `Result`/`Error` primitives, and persistence contracts (`IRepository<T>`, `IUnitOfWork`).
- **Allowed:** Pure C# classes, records, enums, domain validation, and repository interfaces.
- **Strictly Forbidden:** EF Core attributes (`[Table]`, `[MaxLength]`), ASP.NET Core types, JSON serialization attributes, logging libraries, or any external NuGet package.
- **Project References:** None.
- **NuGet Packages:** None (**0 packages**). Keeping the Domain package-free guarantees that business logic stays portable, fast to test, and insulated from framework upgrades.

### 2.2 `ProductCatalog.Application`
- **Core Responsibility:** Orchestrate use cases via CQRS commands and queries, validate incoming commands, map domain entities to immutable DTOs, and run cross-cutting pipeline behaviors (`LoggingBehavior`, `ValidationBehavior`).
- **Allowed:** `Mediator.Abstractions` contracts, `FluentValidation` rules, DTOs, explicit mapping extensions, and calls to `IUnitOfWork` / repository interfaces.
- **Strictly Forbidden:** Direct `DbContext` usage, SQL queries, HTTP status codes (`IActionResult`), or `Mediator.SourceGenerator`.
- **Project References:** `ProductCatalog.Domain`.
- **NuGet Packages (`ProductCatalog.Application.csproj`):**
  - `Mediator.Abstractions` (`3.0.2`) — Provides `ICommand<T>`, `IQuery<T>`, `IPipelineBehavior<,>`, and `ISender` without dragging source generation into the Application assembly.
  - `FluentValidation` (`12.2.0`) — Declarative command validation rules.
  - `FluentValidation.DependencyInjectionExtensions` (`12.2.0`) — Registers all validators cleanly via `AddValidatorsFromAssemblyContaining<ApplicationAssemblyMarker>(includeInternalTypes: true)`.

### 2.3 `ProductCatalog.Infrastructure`
- **Core Responsibility:** Implement the database boundary with EF Core 11 and SQL Server—`ProductCatalogDbContext`, fluent `IEntityTypeConfiguration<T>` mappings, `AuditableAndSoftDeleteInterceptor`, repository implementations, `UnitOfWork`, Code-First migrations, and `DatabaseSeeder`.
- **Allowed:** EF Core, SQL Server configuration, `TimeProvider`, LINQ-to-Entities query translation, and transaction management.
- **Strictly Forbidden:** Domain business rules that belong in entities, HTTP concerns, or Mediator handlers.
- **Project References:** `ProductCatalog.Application` (transitively `ProductCatalog.Domain`).
- **NuGet Packages (`ProductCatalog.Infrastructure.csproj`):**
  - `Microsoft.EntityFrameworkCore` (`11.0.1`) — Core ORM runtime.
  - `Microsoft.EntityFrameworkCore.SqlServer` (`11.0.1`) — SQL Server provider and retry-on-failure execution strategy.
  - `Microsoft.EntityFrameworkCore.Design` (`11.0.1`, `PrivateAssets=all`) — Design-time metadata support for migrations.
  - `Microsoft.EntityFrameworkCore.Tools` (`11.0.1`, `PrivateAssets=all`) — EF Core tooling integration.

### 2.4 `ProductCatalog.Api`
- **Core Responsibility:** Wire dependency injection at the Composition Root (`Program.cs`), expose versioned REST controllers, map `Result`/`Error` values and exceptions to RFC 7807 `ProblemDetails`, expose `/health`, and serve OpenAPI + Swagger UI.
- **Allowed:** ASP.NET Core controllers, HTTP request contracts, `GlobalExceptionHandler`, `ResultExtensions`, OpenAPI/Swagger setup, and startup migration/seeding in `Development`.
- **Strictly Forbidden:** Business logic in controllers, direct `ProductCatalogDbContext` or repository injection inside controllers, or manual SQL queries.
- **Project References:** `ProductCatalog.Application`, `ProductCatalog.Infrastructure`.
- **NuGet Packages (`ProductCatalog.Api.csproj`):**
  - `Mediator.Abstractions` (`3.0.2`) — Used by controllers (`ISender`) and `Program.cs`.
  - `Mediator.SourceGenerator` (`3.0.2`, `PrivateAssets=all`) — Installed **only** in `ProductCatalog.Api` so the source generator discovers all handlers across `ApplicationAssemblyMarker` at compile time and generates the single DI registration (`AddMediator(...)`) in the composition root without polluting `Application` with codegen artifacts.
  - `Microsoft.AspNetCore.OpenApi` (`11.0.1`) — Native .NET 11 OpenAPI document generation (`/openapi/v1.json`) reading XML docs and `[ProducesResponseType]` metadata.
  - `Swashbuckle.AspNetCore.SwaggerUI` (`11.0.1`) — Serves only the interactive Swagger UI (`/swagger`), avoiding redundant `SwaggerGen` schema generation.
  - `Microsoft.EntityFrameworkCore.Design` (`11.0.1`, `PrivateAssets=all`) — Required on the startup project for `dotnet ef` CLI commands.
  - `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` (`11.0.1`) — Powers `AddDbContextCheck<ProductCatalogDbContext>("database")` on `/health`.

---

## 3. Folder-by-Folder Map ("Why Every Folder Exists")

### `src/ProductCatalog.Domain/`
- **`Common/`**: Cross-cutting domain building blocks—`BaseEntity`, `Result`, `Error`, and `ErrorType`—so every entity shares consistent identity/auditing and handlers return typed failures without throwing for routine validation or conflict cases.
- **`Entities/`**: Encapsulated domain aggregates and entities (`Category`, `Product`, `ProductOptionGroup`, `ProductOption`) with `private` setters and behavior methods.
- **`Enums/`**: Strongly typed domain concepts (`Currency`, `ProductStatus`, `OptionSelectionType`) that replace error-prone magic strings or integers.
- **`Exceptions/`**: `DomainException`, thrown when a domain invariant is violated (for example, negative `Money` or invalid `Sku`).
- **`Interfaces/`**: Persistence abstractions (`IRepository<TEntity>`, `ICategoryRepository`, `IProductRepository`, `IProductOptionGroupRepository`, `IProductOptionRepository`, `IUnitOfWork`) defined where they are needed, not where they are implemented.
- **`ValueObjects/`**: Immutable `sealed record` types (`Money`, `Sku`, `Slug`) that normalize and validate values upon creation.

### `src/ProductCatalog.Application/`
- **`Common/Behaviors/`**: Mediator pipeline middleware (`LoggingBehavior<,>`, `ValidationBehavior<,>`) executed around every command and query.
- **`Common/Exceptions/`**: `ApplicationValidationException`, carrying a property-grouped error dictionary when FluentValidation fails.
- **`Common/Models/`**: Shared application output wrappers like `PagedResult<T>`.
- **`Features/`**: Organized by **vertical slice** (`Categories/`, `Products/`, `ProductOptionGroups/`, `ProductOptions/`). Each slice contains:
  - **`Dtos/`**: Immutable `sealed record` output shapes tailored for callers.
  - **`Mappings/`**: Explicit extension methods (`ToDto`, `ToDetailDto`) translating entities into DTOs.
  - **`Commands/`**: Write operations grouped per action (e.g., `CreateProduct/`), keeping the command record, validator, and handler cohesive in one place.
  - **`Queries/`**: Read operations grouped per query (e.g., `GetProducts/`), separate from write mutations.

### `src/ProductCatalog.Infrastructure/`
- **`Persistence/Configurations/`**: Fluent `IEntityTypeConfiguration<T>` classes (`CategoryConfiguration`, `ProductConfiguration`, `ProductOptionGroupConfiguration`, `ProductOptionConfiguration`) keeping database schema details completely out of Domain entities.
- **`Persistence/Interceptors/`**: `AuditableAndSoftDeleteInterceptor`, centralizing `CreatedAtUtc`, `UpdatedAtUtc`, and delete-to-soft-delete interception.
- **`Persistence/Migrations/`**: EF Core Code-First migrations (`InitialCreate`) and `ProductCatalogDbContextModelSnapshot`.
- **`Persistence/Repositories/`**: Concrete EF Core implementations (`Repository<TEntity>`, `CategoryRepository`, `ProductRepository`, `ProductOptionGroupRepository`, `ProductOptionRepository`) encapsulating query tuning (`AsNoTracking`, `AsSplitQuery`, paging, sorting).
- **`Persistence/Seed/`**: `DatabaseSeeder`, providing idempotent sample data for Development runs.

### `src/ProductCatalog.Api/`
- **`Contracts/`**: HTTP request body and query-binding models grouped by resource (`Categories/`, `Products/`, `ProductOptionGroups/`, `ProductOptions/`).
- **`Controllers/`**: Thin REST endpoints (`CategoriesController`, `ProductsController`, `ProductOptionGroupsController`, `ProductOptionsController`) that translate HTTP requests into `ISender.Send(...)` calls.
- **`Extensions/`**: `ResultExtensions`, translating domain `Result` / `Error` objects into HTTP `200`, `204`, `400`, `404`, `409`, or `500` responses.
- **`Middleware/`**: `GlobalExceptionHandler` (`IExceptionHandler`), converting exceptions into standardized RFC 7807 `ProblemDetails`.

### Why API `Contracts` Are Separated from Application `Commands`, `Queries`, and `DTOs`
You might notice that `CreateProductRequest` (in `Api/Contracts/Products/`) looks similar to `CreateProductCommand` (in `Application/Features/Products/Commands/CreateProduct/`). I keep them separate intentionally:

1. **Transport decoupling:** Route parameters like `id` or `productId` come from the URL (`POST /api/v1/products/{productId}/option-groups`), while the rest of the fields come from `[FromBody]`. Keeping a dedicated `CreateProductOptionGroupRequest` prevents clients from forging or duplicating `productId` inside the JSON body and keeps Swagger schemas clean.
2. **Independent evolution:** I can rename a query parameter or add an HTTP default on a request contract without breaking internal Application handlers, or refactor an internal Command signature without breaking public JSON payloads.

---

## 4. Key Architectural Decisions (Mini-ADRs)

### ADR-1: .NET 11, C# 15, and EF Core 11
- **Context:** Starting a greenfield API on the latest LTS/current .NET platform gives access to modern language features, native OpenAPI support, `Guid.CreateVersion7()`, `TimeProvider`, and EF Core performance improvements.
- **Decision:** Target `net11.0` with `<LangVersion>latest</LangVersion>` and EF Core `11.0.1` across the solution via `Directory.Build.props`.
- **Trade-off:** Requires the .NET 11 SDK locally and in CI, which is worth it for first-class `IExceptionHandler`, `Microsoft.AspNetCore.OpenApi`, and `Guid.CreateVersion7()` support without third-party shims.

### ADR-2: Source-Generated `Mediator` (MIT) Instead of MediatR
- **Context:** I wanted in-process CQRS dispatching and pipeline behaviors without runtime reflection scanning or commercial licensing constraints.
- **Decision:** Use Martin Othamar's open-source MIT `Mediator` (`3.0.2`), placing `Mediator.Abstractions` in `Application` and `Mediator.SourceGenerator` in `Api`. I also configured `options.ServiceLifetime = ServiceLifetime.Scoped` in `Program.cs`.
- **Trade-off:** `Mediator`'s source generator defaults to singleton lifetimes if left unconfigured, which fails at runtime when handlers inject scoped EF Core repositories. Setting `ServiceLifetime.Scoped` and returning `ValueTask<T>` in handlers avoids reflection overhead while keeping EF Core scoping safe.

### ADR-3: CQRS Without Premature Dual-Database Complexity
- **Context:** Mixing read projections and write mutations inside monolithic service classes makes code hard to reason about, yet spinning up separate read/write databases or event sourcing would be overkill for a catalog service.
- **Decision:** Separate every use case into explicit `ICommand<T>` and `IQuery<T>` handlers backed by a single SQL Server database.
- **Trade-off:** Slightly more files per feature, gained in exchange for small single-purpose handlers and read queries tuned independently with `AsNoTracking()` and `AsSplitQuery()`.

### ADR-4: Explicit Compile-Time Mapping Extension Methods Instead of AutoMapper
- **Context:** Reflection-based object mappers hide missing property mappings until runtime and make "Find All References" harder for engineers navigating a codebase.
- **Decision:** Write explicit `ToDto()` and `ToDetailDto()` extension methods inside each feature's `Mappings/` folder.
- **Trade-off:** A few extra lines of C# per DTO, repaid by 100% compile-time safety, instant IDE refactoring, zero runtime reflection cost, and trivial debugging.

### ADR-5: Repository + Unit of Work Over Direct `DbContext` in Handlers
- **Context:** Injecting `ProductCatalogDbContext` straight into Application handlers couples `Application` directly to EF Core.
- **Decision:** Define domain-focused repositories (`IProductRepository`, `ICategoryRepository`, etc.) and `IUnitOfWork` in `Domain`, and implement them in `Infrastructure`.
- **Trade-off:** Adds an abstraction layer over `DbSet<T>`, but keeps `Application` completely free of EF Core dependencies, centralizes complex `.Include().AsSplitQuery()` graphs, and makes transaction boundaries explicit.

### ADR-6: Result Pattern (`Result` / `Result<T>`) vs. Exceptions
- **Context:** Throwing exceptions for expected outcomes like "Category not found" or "SKU already exists" obscures control flow and adds stack-unwind overhead.
- **Decision:** Handlers return `Result` or `Result<T>` with typed `Error` values (`Validation`, `NotFound`, `Conflict`, `Failure`), mapped cleanly by `ResultExtensions`. Truly exceptional failures—like `ApplicationValidationException`, `DomainException`, or unhandled crashes—are handled by `GlobalExceptionHandler`.
- **Trade-off:** Callers must unwrap `Result` via `ToActionResult()` / `ToNoContentResult()`, in return for explicit, self-documenting failure paths on every handler signature.

### ADR-7: Soft Delete (`IsRemoved`) + Filtered Unique Indexes (`[IsRemoved] = 0`)
- **Context:** Catalog entities are referenced by historical orders and reports, so hard-deleting rows destroys auditability—yet a naive unique index on `Slug` or `Sku` blocks recreating a deleted product's SKU.
- **Decision:** Use global query filters (`!e.IsRemoved`), `AuditableAndSoftDeleteInterceptor`, and SQL Server filtered unique indexes (`HasFilter("[IsRemoved] = 0")`).
- **Trade-off:** Queries targeting deleted rows require `IgnoreQueryFilters()` if ever needed for admin recovery, while normal catalog operations stay clean and SKUs/slugs remain reusable after deletion.

### ADR-8: Built-In `Microsoft.AspNetCore.OpenApi` + `Swashbuckle.AspNetCore.SwaggerUI`
- **Context:** .NET 11 includes native OpenAPI schema generation (`MapOpenApi()`), so installing `Swashbuckle.AspNetCore.SwaggerGen` would duplicate schema generation and add maintenance friction.
- **Decision:** Pair `Microsoft.AspNetCore.OpenApi` (serving `/openapi/v1.json`) with the UI-only `Swashbuckle.AspNetCore.SwaggerUI` package (serving `/swagger`).
- **Trade-off:** Relies on `System.Text.Json.Schema.JsonSchemaExporter`, which requires keeping API request records clean of non-null-compatible default values (such as avoiding `Guid CategoryId = default` on required record fields).

---

*Next: See [Data Model & Request Workflows](data-and-workflow.md) for the full ER diagram and step-by-step traces through the pipeline.*
