# Engineering Guide: Clean Architecture & Modern .NET Patterns

If you are a junior or mid-level developer reading this repository to level up your backend architecture skills, welcome—I wrote this guide specifically for you. Rather than talking in abstract textbook slogans, I will walk you through the exact classes I built here and explain *why* each pattern solves a real engineering problem.

---

## How to Read This Codebase (Recommended Order)

When opening a Clean Architecture solution for the first time, starting in `Program.cs` or a repository can feel backwards. Read the code **inside-out**, following the same dependency direction as the compiler:

1. **Start in `ProductCatalog.Domain`:**
   - Read [`BaseEntity.cs`](../src/ProductCatalog.Domain/Common/BaseEntity.cs) and [`Result.cs`](../src/ProductCatalog.Domain/Common/Result.cs).
   - Read the value objects: [`Money.cs`](../src/ProductCatalog.Domain/ValueObjects/Money.cs), [`Sku.cs`](../src/ProductCatalog.Domain/ValueObjects/Sku.cs), and [`Slug.cs`](../src/ProductCatalog.Domain/ValueObjects/Slug.cs).
   - Read the entities: [`Product.cs`](../src/ProductCatalog.Domain/Entities/Product.cs) and [`Category.cs`](../src/ProductCatalog.Domain/Entities/Category.cs).
   - Skim [`IUnitOfWork.cs`](../src/ProductCatalog.Domain/Interfaces/IUnitOfWork.cs) and [`IProductRepository.cs`](../src/ProductCatalog.Domain/Interfaces/IProductRepository.cs).
2. **Move to `ProductCatalog.Application`:**
   - Read [`LoggingBehavior.cs`](../src/ProductCatalog.Application/Common/Behaviors/LoggingBehavior.cs) and [`ValidationBehavior.cs`](../src/ProductCatalog.Application/Common/Behaviors/ValidationBehavior.cs).
   - Pick one complete slice—start with [`CreateProductCommand.cs`](../src/ProductCatalog.Application/Features/Products/Commands/CreateProduct/CreateProductCommand.cs) and [`GetProductsQuery.cs`](../src/ProductCatalog.Application/Features/Products/Queries/GetProducts/GetProductsQuery.cs).
3. **Inspect `ProductCatalog.Infrastructure`:**
   - Read [`ProductConfiguration.cs`](../src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductConfiguration.cs) and [`AuditableAndSoftDeleteInterceptor.cs`](../src/ProductCatalog.Infrastructure/Persistence/Interceptors/AuditableAndSoftDeleteInterceptor.cs).
   - Read [`ProductRepository.cs`](../src/ProductCatalog.Infrastructure/Persistence/Repositories/ProductRepository.cs) and [`UnitOfWork.cs`](../src/ProductCatalog.Infrastructure/Persistence/UnitOfWork.cs).
4. **Finish in `ProductCatalog.Api`:**
   - Read [`ProductsController.cs`](../src/ProductCatalog.Api/Controllers/ProductsController.cs), [`ResultExtensions.cs`](../src/ProductCatalog.Api/Extensions/ResultExtensions.cs), [`GlobalExceptionHandler.cs`](../src/ProductCatalog.Api/Middleware/GlobalExceptionHandler.cs), and finally [`Program.cs`](../src/ProductCatalog.Api/Program.cs).

By the time you reach `Program.cs`, every registration will click immediately.

---

## Lesson 1: Rich Domain Models vs. Anemic Models (Why Setters Are `private`)

In many CRUD apps, entities are just bags of `{ get; set; }` properties—what Martin Fowler calls an **Anemic Domain Model**:

```csharp
// Anemic model: any caller anywhere can corrupt state
product.StockQuantity = -5;
product.Status = ProductStatus.Published; // published with negative stock!
```

When setters are public, every service or controller has to remember to enforce the same rules. Eventually, one endpoint forgets.

Look at [`Product.cs`](../src/ProductCatalog.Domain/Entities/Product.cs) instead:
- Every property uses `private set;` (and collections like `_optionGroups` are exposed as `IReadOnlyCollection<ProductOptionGroup>`).
- Creation goes through `Product.Create(...)`, and stock changes go through `AdjustStock(int quantityDelta)`.
- Inside `AdjustStock`, the entity itself rejects negative resulting stock and automatically flips `Status` from `Published` to `OutOfStock` when stock hits `0` (and back to `Published` when stock rises above `0`).

Because the invariant lives inside `Product`, **no handler or controller can put a product into an illegal state**, even accidentally.

---

## Lesson 2: Value Objects & Avoiding Primitive Obsession

Passing raw `string` and `decimal` values everywhere ("primitive obsession") forces you to repeat trimming, casing, rounding, and regex checks across validators, services, and repositories.

Instead, I modeled three domain concepts as immutable `sealed record` value objects:

- **[`Money.cs`](../src/ProductCatalog.Domain/ValueObjects/Money.cs):** Rejects negative amounts, validates `Enum.IsDefined(currency)`, rounds to 2 decimal places (`MidpointRounding.AwayFromZero`), and refuses to add two `Money` values with different currencies.
- **[`Sku.cs`](../src/ProductCatalog.Domain/ValueObjects/Sku.cs):** Automatically trims, uppercases, checks length (`3..32`), and enforces `^[A-Z0-9-]+$` via a compile-time `[GeneratedRegex]`.
- **[`Slug.cs`](../src/ProductCatalog.Domain/ValueObjects/Slug.cs):** Normalizes spaces/underscores to single hyphens, lowercases, trims leading/trailing hyphens, and enforces `^[a-z0-9]+(?:-[a-z0-9]+)*$`.

Once a `Product` holds a `Slug` and `Sku` rather than raw `string`s, any code holding a `Product` knows those values are already canonical and valid.

---

## Lesson 3: CQRS Without Over-Engineering

A common misconception among mid-level developers is that **CQRS (Command Query Responsibility Segregation)** means running two databases, RabbitMQ, and Event Sourcing. It doesn't.

At its core, CQRS simply means **do not mix state-changing writes with read queries**:
- **Commands** (`CreateProductCommand`, `AdjustProductStockCommand`, `DeleteProductCommand`) mutate state, run FluentValidation rules, check business invariants, and call `SaveChangesAsync`.
- **Queries** (`GetProductsQuery`, `GetProductByIdQuery`) never mutate state, bypass heavy write validation, use `.AsNoTracking()`, and shape data directly into read DTOs.

Separating reads from writes keeps each handler short (often 30–60 lines) and makes it effortless to optimize reads later (for example, adding caching or raw Dapper SQL in a query repository) without touching any write logic.

---

## Lesson 4: Pipeline Behaviors & Cross-Cutting Concerns

Look at [`ProductsController.cs`](../src/ProductCatalog.Api/Controllers/ProductsController.cs) and [`CreateProductCommandHandler`](../src/ProductCatalog.Application/Features/Products/Commands/CreateProduct/CreateProductCommand.cs): neither class contains logging boilerplate or manual `validator.ValidateAsync(...)` calls.

That is handled centrally by Mediator's pipeline behaviors registered in [`Program.cs`](../src/ProductCatalog.Api/Program.cs):

1. [`LoggingBehavior<TMessage, TResponse>`](../src/ProductCatalog.Application/Common/Behaviors/LoggingBehavior.cs) wraps every request with structured start/completion logs and elapsed timing via `Stopwatch.GetTimestamp()`.
2. [`ValidationBehavior<TMessage, TResponse>`](../src/ProductCatalog.Application/Common/Behaviors/ValidationBehavior.cs) resolves all `IValidator<TMessage>` instances from DI, runs them, and throws `ApplicationValidationException` if any fail—so invalid commands never even reach the handler.

### Real-World `Mediator` v3 Gotchas to Watch Out For
I use Martin Othamar's source-generated `Mediator` (`3.0.2`) rather than MediatR. Two details matter in practice:

1. **`ServiceLifetime.Scoped` is mandatory:** By default, `Mediator.SourceGenerator` can register handlers as singletons. Because our handlers inject `IUnitOfWork` (which wraps EF Core's **scoped** `ProductCatalogDbContext`), leaving it as singleton would cause a captive-dependency exception. Setting `options.ServiceLifetime = ServiceLifetime.Scoped;` in `Program.cs` fixes this cleanly.
2. **`ValueTask<TResponse>` return types:** Unlike MediatR's `Task<T>`, `Mediator` v3 handlers and behaviors return `ValueTask<TResponse>` to avoid unnecessary heap allocations on synchronous or cached paths.

---

## Lesson 5: Result Pattern vs. Throwing Exceptions for Flow Control

Should a missing category throw `NotFoundException` or return `Result.Failure(...)`? Here is the rule of thumb I follow in this codebase:

- **Use `Result` / `Result<T>` for expected business outcomes:** Missing IDs (`Error.NotFound`), duplicate SKUs/slugs (`Error.Conflict`), or deleting a category that still has products (`Error.Conflict`). Returning `Result` makes failure cases part of the method's type signature and avoids expensive exception stack unwinding. [`ResultExtensions.cs`](../src/ProductCatalog.Api/Extensions/ResultExtensions.cs) maps those `ErrorType` values cleanly to `400`, `404`, `409`, or `500`.
- **Use Exceptions for pipeline halts & unexpected failures:**
  - `ApplicationValidationException` short-circuits invalid commands cleanly from `ValidationBehavior`.
  - `DomainException` guards invariant constructors (`Money.Create`, `Sku.Create`) when invalid state should never exist.
  - Any unhandled crash bubbles up to [`GlobalExceptionHandler.cs`](../src/ProductCatalog.Api/Middleware/GlobalExceptionHandler.cs), which formats RFC 7807 `ProblemDetails` consistently.

---

## Lesson 6: Repository & Unit of Work — Why and When to Use Them

You will hear experienced .NET engineers debate whether EF Core already *is* a Repository (`DbSet<T>`) and Unit of Work (`DbContext`). Here is my honest, balanced take:

- **Why I included `IRepository<T>` + `IUnitOfWork` here:**
  1. **Strict dependency purity:** `ProductCatalog.Application` has zero EF Core package references. Handlers talk to `IUnitOfWork` and `IProductRepository`, never `DbContext`.
  2. **Encapsulating complex query tuning:** Details like `.AsSplitQuery()`, `.AsNoTracking()`, dynamic sorting, and `ClearDefaultsInGroupAsync` stay inside [`ProductRepository.cs`](../src/ProductCatalog.Infrastructure/Persistence/Repositories/ProductRepository.cs) and [`ProductOptionRepository.cs`](../src/ProductCatalog.Infrastructure/Persistence/Repositories/ProductOptionRepository.cs), keeping handlers clean.
  3. **Explicit transactions:** `IUnitOfWork` exposes `BeginTransactionAsync`, `CommitTransactionAsync`, and `RollbackTransactionAsync` for multi-step operations.
- **When you might skip them:** For a small microservice or Vertical Slice API where you intentionally allow EF Core inside Application handlers, injecting `DbContext` directly removes boilerplate. Choose abstractions for the size and lifespan of the system you are building.

---

## Lesson 7: EF Core Performance & SQL Server Details That Matter in Production

Look inside `ProductCatalog.Infrastructure` and you will find four subtle production habits that pay huge dividends at scale:

1. **`Guid.CreateVersion7()` + `ValueGeneratedNever()`:**
   Random v4 `Guid.NewGuid()` keys insert into random pages of a SQL Server clustered index, causing page splits and fragmentation. `BaseEntity` uses .NET's `Guid.CreateVersion7()` (time-ordered UUIDv7), and each EF configuration sets `.ValueGeneratedNever()` because the domain creates the ID before `SaveChangesAsync`.
2. **`.AsNoTracking()` on Read Queries:**
   Every list, search, and read-only detail query calls `.AsNoTracking()`, skipping EF Core's change-tracker snapshot allocation when you only plan to serialize DTOs.
3. **`.AsSplitQuery()` on Nested `Include` Graphs:**
   In `ProductRepository.GetByIdWithDetailsAsync`, loading `Product -> Category` + `OptionGroups -> Options` with a single SQL `JOIN` causes **Cartesian explosion** (repeating product and category columns for every combination of options). `.AsSplitQuery()` splits it into clean, indexed queries per collection.
4. **`AuditableAndSoftDeleteInterceptor` + `TimeProvider`:**
   Injecting .NET's built-in `TimeProvider` instead of calling `DateTime.UtcNow` directly makes timestamps consistent across a single `SaveChanges` batch and trivially testable with `FakeTimeProvider`—while [`AuditableAndSoftDeleteInterceptor.cs`](../src/ProductCatalog.Infrastructure/Persistence/Interceptors/AuditableAndSoftDeleteInterceptor.cs) guarantees `CreatedAtUtc` is never overwritten and `DbSet.Remove(...)` calls convert safely to soft deletes.

---

## Lesson 8: How to Add a New Feature End-to-End (A Mini Checklist)

Want to practice by adding a new feature—say **`Brands`** or **`ProductTags`**—without breaking Clean Architecture? Follow these 7 steps:

1. **Domain:** Add the entity (inheriting `BaseEntity` with `private` setters and static `Create(...)`) in `ProductCatalog.Domain/Entities/`, plus its `IRepository` interface in `ProductCatalog.Domain/Interfaces/`, and expose it on `IUnitOfWork`.
2. **Application DTO & Mapping:** Add `Dtos/<Feature>Dto.cs` and `Mappings/<Feature>Mappings.cs` inside `ProductCatalog.Application/Features/<Feature>/`.
3. **Application CQRS:** Add Commands (with `AbstractValidator<TCommand>`), Queries, and Handlers returning `ValueTask<Result<T>>`.
4. **Infrastructure Configuration:** Add `IEntityTypeConfiguration<T>` in `Persistence/Configurations/` (table name, `ValueGeneratedNever()`, `HasQueryFilter(e => !e.IsRemoved)`, filtered unique indexes with `[IsRemoved] = 0`, `DeleteBehavior.Restrict`), plus `DbSet<T>` on `ProductCatalogDbContext`.
5. **Infrastructure Repository & DI:** Implement the repository in `Persistence/Repositories/`, register it in `ProductCatalog.Infrastructure/DependencyInjection.cs`, and wire it into `UnitOfWork`.
6. **Migration:** Generate the Code-First migration (`dotnet ef migrations add Add<Feature> ...`).
7. **API Contract & Controller:** Add Request records in `ProductCatalog.Api/Contracts/<Feature>/` and a thin `[ApiController]` injecting `ISender` with `[ProducesResponseType]` attributes—and `Mediator.SourceGenerator` + OpenAPI will pick everything up automatically on build!

---

*Back to [Architecture & Design Decisions](architecture.md) or [How to Run & Test](how-to-run.md).*
