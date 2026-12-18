# Data Model & End-to-End Workflows

In this guide, I document the relational database schema, how domain value objects map to SQL Server columns, and the exact step-by-step path requests take from HTTP input through Mediator, FluentValidation, Domain invariants, EF Core, and back out as JSON.

---

## 1. Domain & Database Schema Overview

Every table in SQL Server is configured through Fluent `IEntityTypeConfiguration<T>` classes inside `ProductCatalog.Infrastructure/Persistence/Configurations/`—keeping database concerns completely out of `ProductCatalog.Domain`.

```mermaid
erDiagram
    Categories {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar Slug
        nvarchar Description
        int DisplayOrder
        uniqueidentifier ParentCategoryId FK
        bit IsRemoved
        bit IsActive
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    Products {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar Slug
        nvarchar Sku
        nvarchar ShortDescription
        nvarchar Description
        decimal BasePriceAmount
        nvarchar BasePriceCurrency
        int StockQuantity
        nvarchar Status
        uniqueidentifier CategoryId FK
        bit IsRemoved
        bit IsActive
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    ProductOptionGroups {
        uniqueidentifier Id PK
        uniqueidentifier ProductId FK
        nvarchar Name
        nvarchar Description
        nvarchar SelectionType
        bit IsRequired
        int DisplayOrder
        bit IsRemoved
        bit IsActive
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    ProductOptions {
        uniqueidentifier Id PK
        uniqueidentifier ProductOptionGroupId FK
        nvarchar Name
        nvarchar Value
        nvarchar SkuSuffix
        decimal PriceAdjustmentAmount
        nvarchar PriceAdjustmentCurrency
        int StockQuantity
        bit IsDefault
        int DisplayOrder
        bit IsRemoved
        bit IsActive
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    Categories ||--o{ Categories : "ParentCategoryId (Restrict)"
    Categories ||--o{ Products : "CategoryId (Restrict)"
    Products ||--o{ ProductOptionGroups : "ProductId (Restrict)"
    ProductOptionGroups ||--o{ ProductOptions : "ProductOptionGroupId (Restrict)"
```

### 1.1 `BaseEntity` Identity, Audit, and Lifecycle Fields
All four entities inherit `BaseEntity` (`src/ProductCatalog.Domain/Common/BaseEntity.cs`):

| Property | SQL Server Type | Purpose |
| :--- | :--- | :--- |
| `Id` | `uniqueidentifier` | Generated in C# via `Guid.CreateVersion7()` with `ValueGeneratedNever()` so keys append sequentially in SQL Server clustered indexes. |
| `IsRemoved` | `bit` (default `0`) | Soft-delete flag controlled via `MarkAsRemoved(utcNow)` and `Restore(utcNow)`. |
| `IsActive` | `bit` (default `1`) | Visibility/activation toggle controlled via `Activate()` and `Deactivate()`. |
| `CreatedAtUtc` | `datetime2` | Stamped automatically on `EntityState.Added` by `AuditableAndSoftDeleteInterceptor`. |
| `UpdatedAtUtc` | `datetime2` (nullable) | Stamped automatically on `EntityState.Modified` and soft deletes; `CreatedAtUtc` is explicitly protected against overwrites (`IsModified = false`). |

### 1.2 Value Object Persistence (`Money`, `Slug`, `Sku`)
I wrapped key domain primitives in immutable `sealed record` value objects and mapped them in EF Core as follows:

- **`Money`** (`Product.BasePrice` and `ProductOption.PriceAdjustment`): Mapped via EF Core `OwnsOne(...)` into the owning entity's table so there are no extra joins:
  - `Products`: `BasePriceAmount` (`decimal(18,2)`) and `BasePriceCurrency` (`nvarchar(3)` string conversion: `"USD"`, `"EUR"`, `"GBP"`, `"IRR"`).
  - `ProductOptions`: `PriceAdjustmentAmount` (`decimal(18,2)`) and `PriceAdjustmentCurrency` (`nvarchar(3)`).
- **`Slug`** (`Category.Slug`, `Product.Slug`): Mapped via `HasConversion(slug => slug.Value, value => Slug.Create(value))` (`nvarchar(150)`), enforcing lowercase hyphenated formatting (`^[a-z0-9]+(?:-[a-z0-9]+)*$`, length 2–150).
- **`Sku`** (`Product.Sku`): Mapped via `HasConversion(sku => sku.Value, value => Sku.Create(value))` (`nvarchar(32)`), normalizing to trimmed uppercase (`^[A-Z0-9-]+$`, length 3–32).
- **Enums (`ProductStatus`, `OptionSelectionType`)**: Stored as strings (`nvarchar(32)`) via `HasConversion<string>()` so database rows remain human-readable during SQL inspection.

### 1.3 Why Every Foreign Key Uses `DeleteBehavior.Restrict`
SQL Server rejects schemas with multiple cascade paths (especially on self-referencing tables like `Categories.ParentCategoryId`). Beyond that, because this system uses **soft deletion** (`IsRemoved = true`), physical `ON DELETE CASCADE` would silently wipe rows if a hard delete ever occurred. Configuring `DeleteBehavior.Restrict` on every relationship protects referential integrity while letting the domain and application layers orchestrate explicit soft-delete rules.

### 1.4 Global Query Filters + Filtered Unique Indexes
Every entity configuration applies:

```csharp
builder.HasQueryFilter(e => !e.IsRemoved);
```

This guarantees that standard `DbSet<T>` reads automatically exclude soft-deleted rows. To keep uniqueness intact without blocking reuse of deleted identifiers, SQL Server unique indexes use `[IsRemoved] = 0`:

- `Categories`: Unique index on `Slug` (`[IsRemoved] = 0`)
- `Products`: Unique indexes on `Slug` (`[IsRemoved] = 0`) and `Sku` (`[IsRemoved] = 0`)
- `ProductOptionGroups`: Composite unique index on `(ProductId, Name)` (`[IsRemoved] = 0`)
- `ProductOptions`: Composite unique index on `(ProductOptionGroupId, Name)` (`[IsRemoved] = 0`)

If a product with SKU `PROBOOK-16-WS` is soft-deleted, a new active product can safely reuse `PROBOOK-16-WS` without hitting a SQL unique constraint violation.

---

## 2. End-to-End Request Lifecycle

Every HTTP request follows one predictable path across all four layers:

```mermaid
sequenceDiagram
    autonumber
    actor Client as Client / Swagger UI
    participant Ctrl as API Controller
    participant Med as Mediator (ISender)
    participant Log as LoggingBehavior
    participant Val as ValidationBehavior
    participant Hdl as Command/Query Handler
    participant Dom as Domain Entity / VOs
    participant Uow as Repositories & UnitOfWork
    participant Int as AuditableAndSoftDeleteInterceptor
    participant Db as SQL Server

    Client->>Ctrl: HTTP Request (JSON / Query Params)
    Ctrl->>Med: sender.Send(commandOrQuery, ct)
    Med->>Log: Handle(message, next, ct)
    Log->>Val: next(message, ct)
    Val->>Val: Run FluentValidation validators
    alt Validation fails
        Val-->>Client: ApplicationValidationException -> GlobalExceptionHandler -> 400 ValidationProblemDetails
    else Validation succeeds
        Val->>Hdl: next(message, ct)
        Hdl->>Uow: Check existence / uniqueness or load graph
        Uow->>Db: Parameterized SELECT (filtered by IsRemoved = 0)
        Db-->>Uow: Entity / bool
        alt Business rule conflict or missing entity
            Hdl-->>Ctrl: Result.Failure(Error)
            Ctrl-->>Client: ResultExtensions -> 404 or 409 ProblemDetails
        else Valid domain state
            Hdl->>Dom: Factory / Mutation (Product.Create, AdjustStock, etc.)
            Hdl->>Uow: AddAsync / Update + SaveChangesAsync(ct)
            Uow->>Int: SavingChangesAsync()
            Int->>Int: Stamp CreatedAtUtc / UpdatedAtUtc via TimeProvider
            Uow->>Db: Parameterized INSERT / UPDATE
            Db-->>Uow: Rows affected
            Hdl-->>Log: Result.Success(Dto)
            Log-->>Ctrl: Elapsed ms logged -> Result<Dto>
            Ctrl-->>Client: 200 OK / 201 Created / 204 No Content
        end
    end
```

### 2.1 Walkthrough A — The Write Path (`POST /api/v1/products`)

Here is every step that occurs when a client sends `POST /api/v1/products`:

1. **JSON Deserialization:** ASP.NET Core deserializes the HTTP body into `CreateProductRequest`. Because `Program.cs` registers `JsonStringEnumConverter`, fields like `"currency": "USD"` and `"status": "Published"` bind directly to `Currency.USD` and `ProductStatus.Published`.
2. **Controller Dispatch:** `ProductsController.Create` maps `CreateProductRequest` into `CreateProductCommand` and dispatches it via `await sender.Send(command, cancellationToken)`. The controller holds no database references.
3. **Logging Entry:** `LoggingBehavior<CreateProductCommand, Result<ProductDetailDto>>` logs `"Handling CreateProductCommand"` and records `Stopwatch.GetTimestamp()`.
4. **Input Validation:** `ValidationBehavior` runs `CreateProductCommandValidator` (`Name` required/max 200, `Sku` 3–32 chars matching `^[A-Za-z0-9-]+$`, `BasePrice >= 0`, `StockQuantity >= 0`, valid enums, non-empty `CategoryId`) **before** `CreateProductCommandHandler` is ever invoked.
5. **Application Consistency Checks:** `CreateProductCommandHandler` checks:
   - Target category exists via `unitOfWork.Categories.GetByIdAsync(command.CategoryId, cancellationToken)` (returns `Error.NotFound` if missing).
   - `Sku` uniqueness via `ExistsBySkuAsync(...)` (returns `Error.Conflict` on collision).
   - `Slug` uniqueness via `ExistsBySlugAsync(...)` (auto-generating from `Name` if `Slug` was omitted; returns `Error.Conflict` on collision).
6. **Domain Construction & Invariants:** `Money.Create(...)` rounds the price to 2 decimal places, and `Product.Create(...)` validates all invariants, assigns a `Guid.CreateVersion7()` ID via `BaseEntity`, and automatically sets `Status = ProductStatus.OutOfStock` if `Status == ProductStatus.Published` with `StockQuantity == 0`.
7. **Persistence & Audit Interception:** `unitOfWork.Products.AddAsync(product, cancellationToken)` stages the entity, and `unitOfWork.SaveChangesAsync(cancellationToken)` invokes `AuditableAndSoftDeleteInterceptor`, which calls `product.SetCreatedAudit(utcNow)` using `TimeProvider`.
8. **SQL Execution:** EF Core generates a parameterized `INSERT INTO [Products] ...` statement (mapping `BasePrice` into `BasePriceAmount` and `BasePriceCurrency`) and executes it via SQL Server's retry-enabled execution strategy (`EnableRetryOnFailure(maxRetryCount: 3)`).
9. **Mapping & Completion:** The handler calls `product.ToDetailDto(category)` to build an immutable `ProductDetailDto` and returns `Result<ProductDetailDto>.Success(...)`. `LoggingBehavior` logs completion and elapsed milliseconds.
10. **HTTP Response:** `ProductsController` calls `result.ToActionResult(dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto))`, returning **HTTP `201 Created`**, a `Location` header pointing to `/api/v1/products/{id}`, and the serialized JSON body.

### 2.2 Walkthrough B — The Read Path (`GET /api/v1/products` & `GET /api/v1/products/{id}`)

- **Paginated List (`GET /api/v1/products`):**
  1. Query parameters bind to `GetProductsRequest` (`Search`, `CategoryId`, `Status`, `MinPrice`, `MaxPrice`, `IsActive`, `SortBy`, `SortDescending`, `PageNumber`, `PageSize`).
  2. `GetProductsQueryHandler` clamps `PageNumber` to `>= 1` and `PageSize` between `1` and `100`, and returns `Error.Validation` if `MinPrice > MaxPrice`.
  3. `ProductRepository.GetPagedAsync` builds an `.AsNoTracking()` query with `.Include(p => p.Category)`, applies SQL-translatable filters (`BasePrice.Amount >= minPrice`, `Status`, `CategoryId`, etc.)—with EF Core's global filter `!p.IsRemoved` applied automatically—counts total matching rows, sorts (`name`, `price`/`baseprice`, `stock`/`stockquantity`, `createdat`), and executes `Skip`/`Take`.
  4. Items are mapped via `product.ToDto()` into `PagedResult<ProductDto>` (with computed `TotalPages`, `HasPreviousPage`, `HasNextPage`) and returned as **HTTP `200 OK`**.

- **Detail Graph (`GET /api/v1/products/{id}` and `by-slug/{slug}`):**
  1. `ProductRepository.GetByIdWithDetailsAsync` uses `.AsNoTracking()` and `.AsSplitQuery()` when eager-loading `Category`, `OptionGroups` (ordered by `DisplayOrder`, `Name`), and nested `Options` (ordered by `DisplayOrder`, `Name`).
  2. `.AsSplitQuery()` issues separate clean SQL `SELECT` statements for `Products`+`Categories`, `ProductOptionGroups`, and `ProductOptions` rather than one giant `LEFT JOIN` that duplicates parent columns across every child option.
  3. If missing, the handler returns `Error.NotFound("Product.NotFound", ...)`, which `ResultExtensions` converts into **HTTP `404 Not Found`**.

### 2.3 Walkthrough C — The Error & Validation Paths

Every error response conforms to **RFC 7807 `ProblemDetails`**.

1. **Input Validation Failure (`ApplicationValidationException` -> `400 Bad Request`):**
   When FluentValidation rejects a command in `ValidationBehavior`, it throws `ApplicationValidationException`. `GlobalExceptionHandler` catches it and writes `ValidationProblemDetails`:
   ```json
   {
     "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
     "title": "Validation Failed",
     "status": 400,
     "detail": "One or more validation errors occurred.",
     "instance": "/api/v1/products",
     "errors": {
       "Sku": [
         "SKU is required.",
         "SKU may only contain letters, digits, and hyphens."
       ]
     }
   }
   ```
   Similarly, if a domain invariant raises `DomainException` directly (for example, malformed slug characters), `GlobalExceptionHandler` returns `400 Bad Request` with `"title": "Domain Rule Violation"`.

2. **Business Rule Conflict or Missing Resource (`Result.Failure` -> `409` or `404`):**
   When a handler returns `Error.Conflict("Product.DuplicateSku", ...)` or `Error.NotFound("Category.NotFound", ...)`, `ResultExtensions.ToProblemResult()` produces:
   ```json
   {
     "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
     "title": "Conflict",
     "status": 409,
     "detail": "A product with SKU 'PROBOOK-16-WS' already exists.",
     "code": "Product.DuplicateSku"
   }
   ```

3. **Unhandled Runtime Exception (`500 Internal Server Error`):**
   `GlobalExceptionHandler` logs the full exception with request method and path, and returns a safe `ProblemDetails` payload (showing `exception.Message` in `Development`, or `"An unexpected error occurred while processing the request."` in `Production`—never leaking stack traces).

### 2.4 Walkthrough D — The Soft Delete Cascade Flow

- **Deleting a Category (`DELETE /api/v1/categories/{id}`):**
  `DeleteCategoryCommandHandler` checks `HasProductsAsync` and `HasSubCategoriesAsync`. If any active product or subcategory references it, the handler returns `Error.Conflict` (**`409 Conflict`**) so orphaned catalog trees cannot happen. Otherwise, it calls `category.MarkAsRemoved(utcNow)` (`IsRemoved = true`, `IsActive = false`, `UpdatedAtUtc = utcNow`) and saves.
- **Deleting a Product (`DELETE /api/v1/products/{id}`):**
  `DeleteProductCommandHandler` loads the product graph with tracking enabled (`asNoTracking: false`), calls `product.MarkAsRemovedWithChildren(utcNow)`—which marks the `Product`, all of its `ProductOptionGroups`, and all nested `ProductOptions` as `IsRemoved = true` and `IsActive = false`—and commits via `IUnitOfWork.SaveChangesAsync`.
- **Deleting an Option Group (`DELETE /api/v1/option-groups/{id}`):**
  Loads the group with its options (`asNoTracking: false`), calls `group.MarkAsRemovedWithOptions(utcNow)`, and saves.
- **Deleting an Individual Option (`DELETE /api/v1/options/{id}`):**
  Calls `option.MarkAsRemoved(utcNow)` and saves.

---

## 3. Complete Endpoint Reference

All endpoints accept and return `application/json` with no authentication headers required.

| Resource | Method | Route | Controller Action | Mediator Request | Status Codes |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Categories** | `GET` | `/api/v1/categories` | `CategoriesController.GetAll` | `GetCategoriesQuery` | `200` |
| **Categories** | `GET` | `/api/v1/categories/{id:guid}` | `CategoriesController.GetById` | `GetCategoryByIdQuery` | `200`, `404` |
| **Categories** | `GET` | `/api/v1/categories/by-slug/{slug}` | `CategoriesController.GetBySlug` | `GetCategoryBySlugQuery` | `200`, `400`, `404` |
| **Categories** | `POST` | `/api/v1/categories` | `CategoriesController.Create` | `CreateCategoryCommand` | `201`, `400`, `404`, `409` |
| **Categories** | `PUT` | `/api/v1/categories/{id:guid}` | `CategoriesController.Update` | `UpdateCategoryCommand` | `200`, `400`, `404`, `409` |
| **Categories** | `PATCH` | `/api/v1/categories/{id:guid}/status` | `CategoriesController.ToggleStatus` | `ToggleCategoryStatusCommand` | `200`, `400`, `404` |
| **Categories** | `DELETE` | `/api/v1/categories/{id:guid}` | `CategoriesController.Delete` | `DeleteCategoryCommand` | `204`, `404`, `409` |
| **Products** | `GET` | `/api/v1/products` | `ProductsController.GetAll` | `GetProductsQuery` | `200`, `400` |
| **Products** | `GET` | `/api/v1/products/{id:guid}` | `ProductsController.GetById` | `GetProductByIdQuery` | `200`, `404` |
| **Products** | `GET` | `/api/v1/products/by-slug/{slug}` | `ProductsController.GetBySlug` | `GetProductBySlugQuery` | `200`, `400`, `404` |
| **Products** | `POST` | `/api/v1/products` | `ProductsController.Create` | `CreateProductCommand` | `201`, `400`, `404`, `409` |
| **Products** | `PUT` | `/api/v1/products/{id:guid}` | `ProductsController.Update` | `UpdateProductCommand` | `200`, `400`, `404`, `409` |
| **Products** | `PATCH` | `/api/v1/products/{id:guid}/status` | `ProductsController.UpdateStatus` | `UpdateProductStatusCommand` | `200`, `400`, `404` |
| **Products** | `PATCH` | `/api/v1/products/{id:guid}/stock` | `ProductsController.AdjustStock` | `AdjustProductStockCommand` | `200`, `400`, `404` |
| **Products** | `DELETE` | `/api/v1/products/{id:guid}` | `ProductsController.Delete` | `DeleteProductCommand` | `204`, `404` |
| **Option Groups** | `GET` | `/api/v1/products/{productId:guid}/option-groups` | `ProductOptionGroupsController.GetByProductId` | `GetProductOptionGroupsByProductIdQuery` | `200`, `404` |
| **Option Groups** | `GET` | `/api/v1/option-groups/{id:guid}` | `ProductOptionGroupsController.GetById` | `GetProductOptionGroupByIdQuery` | `200`, `404` |
| **Option Groups** | `POST` | `/api/v1/products/{productId:guid}/option-groups` | `ProductOptionGroupsController.Create` | `CreateProductOptionGroupCommand` | `201`, `400`, `404`, `409` |
| **Option Groups** | `PUT` | `/api/v1/option-groups/{id:guid}` | `ProductOptionGroupsController.Update` | `UpdateProductOptionGroupCommand` | `200`, `400`, `404`, `409` |
| **Option Groups** | `DELETE` | `/api/v1/option-groups/{id:guid}` | `ProductOptionGroupsController.Delete` | `DeleteProductOptionGroupCommand` | `204`, `404` |
| **Options** | `GET` | `/api/v1/option-groups/{optionGroupId:guid}/options` | `ProductOptionsController.GetByGroupId` | `GetProductOptionsByGroupIdQuery` | `200`, `404` |
| **Options** | `GET` | `/api/v1/options/{id:guid}` | `ProductOptionsController.GetById` | `GetProductOptionByIdQuery` | `200`, `404` |
| **Options** | `POST` | `/api/v1/option-groups/{optionGroupId:guid}/options` | `ProductOptionsController.Create` | `CreateProductOptionCommand` | `201`, `400`, `404`, `409` |
| **Options** | `PUT` | `/api/v1/options/{id:guid}` | `ProductOptionsController.Update` | `UpdateProductOptionCommand` | `200`, `400`, `404`, `409` |
| **Options** | `DELETE` | `/api/v1/options/{id:guid}` | `ProductOptionsController.Delete` | `DeleteProductOptionCommand` | `204`, `404` |
| **Diagnostics & Docs** | `GET` | `/health` | Health Checks (`ProductCatalogDbContext`) | — | `200`, `503` |
| **Diagnostics & Docs** | `GET` | `/openapi/v1.json` | Built-in OpenAPI Spec | — | `200` |
| **Diagnostics & Docs** | `GET` | `/swagger` | Swagger UI (`/` redirects here) | — | `200` |

---

*Next: Ready to launch and test? Follow [How to Run & Test](how-to-run.md).*
