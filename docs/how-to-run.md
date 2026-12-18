# How to Run & Test the API

Follow this guide to get **ProductCatalogCleanArchitecture** connected to SQL Server, migrated, seeded, and running in under five minutes—then walk through the API interactively in Swagger UI.

---

## 1. Prerequisites

Make sure you have the following installed locally:

1. **.NET 11 SDK** (`11.0.x` — verify with `dotnet --version`).
2. **SQL Server** (any of these three options works):
   - **SQL Server LocalDB** (comes with Visual Studio on Windows),
   - **SQL Server Express / Developer Edition**, or
   - **Docker** (to spin up SQL Server in a container in seconds).
3. **EF Core CLI (`dotnet-ef`)** *(optional for normal `Development` runs, needed only if you run migrations manually)*:
   ```bash
   dotnet tool install --global dotnet-ef
   dotnet ef --version
   ```

---

## 2. Database Configuration (`appsettings.Local.json`)

The repository ships with a default LocalDB connection string in [`src/ProductCatalog.Api/appsettings.json`](../src/ProductCatalog.Api/appsettings.json):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=ProductCatalogDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

In [`Program.cs`](../src/ProductCatalog.Api/Program.cs), I load `appsettings.Local.json` as an optional override (`optional: true, reloadOnChange: true`), and I listed `appsettings.Local.json` in [`.gitignore`](../.gitignore). That way, you can keep your own SQL Server host or local password in `src/ProductCatalog.Api/appsettings.Local.json` without ever committing machine-specific secrets to Git.

### Option A: SQL Server LocalDB (Windows Default)
No `appsettings.Local.json` is needed if LocalDB is installed. If LocalDB is stopped, start the default instance:

```powershell
sqllocaldb start mssqllocaldb
```

### Option B: Local SQL Server Express or Developer Edition
Create `src/ProductCatalog.Api/appsettings.Local.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=ProductCatalogDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

*(For SQL Server Developer Edition default instance, use `Server=localhost;` instead of `Server=localhost\\SQLEXPRESS;`.)*

### Option C: SQL Server in Docker (Cross-Platform)
Start a local SQL Server container:

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong!Passw0rd" \
  -p 1433:1433 --name product-catalog-sql \
  -d mcr.microsoft.com/mssql/server:2022-latest
```

Then create `src/ProductCatalog.Api/appsettings.Local.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=ProductCatalogDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

---

## 3. Database Migrations & Automatic Seeding

### What Happens Automatically in `Development`
When `ASPNETCORE_ENVIRONMENT` is `Development`, [`Program.cs`](../src/ProductCatalog.Api/Program.cs) creates an async DI scope on startup and runs:

1. `await dbContext.Database.MigrateAsync();` — creates `ProductCatalogDb` and applies all pending migrations (starting with `InitialCreate`).
2. `await DatabaseSeeder.SeedAsync(dbContext);` — idempotently inserts sample catalog data if `Categories` is empty:
   - **Categories:** `Electronics`, `Laptops`, and `Accessories`
   - **Products:** `ProBook 16 Workstation` (`PROBOOK-16-WS`, `$1,899.00`) with `Memory` and `Storage` option groups, and `Mechanical Wireless Keyboard` (`MECH-KB-WL01`, `$149.00`) with `Switch Type` and `Add-ons` option groups.

If SQL Server is unreachable during startup, the API logs a clear warning instead of crashing silently so you can fix the connection and restart or run `dotnet ef database update`.

### Manual EF Core CLI Commands
Run these from the **repository root**:

```bash
# Apply all pending migrations to the configured SQL Server database
dotnet ef database update \
  --project src/ProductCatalog.Infrastructure \
  --startup-project src/ProductCatalog.Api

# Add a new migration after changing Domain entities or EF configurations
dotnet ef migrations add <MigrationName> \
  --project src/ProductCatalog.Infrastructure \
  --startup-project src/ProductCatalog.Api \
  --output-dir Persistence/Migrations

# Remove the last unapplied migration
dotnet ef migrations remove \
  --project src/ProductCatalog.Infrastructure \
  --startup-project src/ProductCatalog.Api
```

---

## 4. Ways to Run the Application

### Way 1: .NET CLI
From the repository root:

```bash
dotnet restore
dotnet build --configuration Release
dotnet run --project src/ProductCatalog.Api
```

For hot-reload while editing code:

```bash
dotnet watch --project src/ProductCatalog.Api
```

By default, [`launchSettings.json`](../src/ProductCatalog.Api/Properties/launchSettings.json) binds:
- **HTTP:** `http://localhost:5146`
- **HTTPS (when using the `https` profile):** `https://localhost:7286;http://localhost:5146`

### Way 2: Visual Studio / JetBrains Rider / VS Code
1. Open `ProductCatalog.slnx`.
2. Set **`ProductCatalog.Api`** as the startup project.
3. Run using the `https` or `http` launch profile.

---

## 5. Testing End-to-End with Swagger UI

Once the API is running, open your browser to:

- **Swagger UI:** `http://localhost:5146/swagger` (or `https://localhost:7286/swagger`; visiting `/` redirects straight to `/swagger`)
- **OpenAPI Specification:** `http://localhost:5146/openapi/v1.json`
- **Database Health Check:** `http://localhost:5146/health`

No tokens or login headers are required. Walk through these 8 steps in Swagger UI to exercise every layer of the architecture:

### Step 1: Inspect Seeded Data
1. Call `GET /api/v1/categories` -> confirms `Electronics`, `Laptops`, and `Accessories` are seeded.
2. Call `GET /api/v1/products` -> confirms `ProBook 16 Workstation` and `Mechanical Wireless Keyboard` are returned.
3. Copy the `id` of `ProBook 16 Workstation` and call `GET /api/v1/products/{id}` -> inspect the nested `optionGroups` (`Memory`, `Storage`) and their `options`.

### Step 2: Create a New Category
Call `POST /api/v1/categories` with:

```json
{
  "name": "Displays & Monitors",
  "description": "Color-accurate studio and developer monitors.",
  "displayOrder": 4
}
```

Notice `slug` was omitted, so `Category.Create` automatically generates `"displays-monitors"`. Copy the returned `id` as `<categoryId>`.

### Step 3: Create a Product in That Category
Call `POST /api/v1/products` with your `<categoryId>`:

```json
{
  "name": "UltraSharp 32 4K Monitor",
  "sku": "MON-US32-4K",
  "basePrice": 899.00,
  "categoryId": "<categoryId>",
  "shortDescription": "32-inch IPS Black 4K USB-C hub monitor.",
  "description": "Factory-calibrated 4K display with 98% DCI-P3 coverage and 90W USB-C power delivery.",
  "currency": "USD",
  "stockQuantity": 10,
  "status": "Published"
}
```

Verify you receive **HTTP `201 Created`** with a `Location` header and a generated `id` (copy it as `<productId>`).

### Step 4: Add a `SingleSelect` Option Group
Call `POST /api/v1/products/<productId>/option-groups` with:

```json
{
  "name": "Stand Type",
  "description": "Choose factory desk stand or VESA arm mount.",
  "selectionType": "SingleSelect",
  "isRequired": true,
  "displayOrder": 1
}
```

Copy the returned `id` as `<optionGroupId>`.

### Step 5: Add Options and Test `SingleSelect` Default Switching
1. Call `POST /api/v1/option-groups/<optionGroupId>/options`:
   ```json
   {
     "name": "Ergonomic Tilt-Swivel Stand",
     "value": "Stand",
     "skuSuffix": "STD",
     "priceAdjustment": 0.00,
     "currency": "USD",
     "stockQuantity": 10,
     "isDefault": true,
     "displayOrder": 1
   }
   ```
2. Call `POST /api/v1/option-groups/<optionGroupId>/options` again with `isDefault: true`:
   ```json
   {
     "name": "Articulating Desk Arm",
     "value": "DeskArm",
     "skuSuffix": "ARM",
     "priceAdjustment": 120.00,
     "currency": "USD",
     "stockQuantity": 5,
     "isDefault": true,
     "displayOrder": 2
   }
   ```
3. Call `GET /api/v1/option-groups/<optionGroupId>/options` -> verify `"Articulating Desk Arm"` is now `isDefault: true` and `"Ergonomic Tilt-Swivel Stand"` was automatically flipped to `isDefault: false`.

### Step 6: Test Automatic Stock & Status Synchronization
1. Call `PATCH /api/v1/products/<productId>/stock` with `{ "quantityDelta": -10 }`.
   Notice `stockQuantity` drops to `0` and `status` automatically transitions from `"Published"` to `"OutOfStock"`.
2. Call `PATCH /api/v1/products/<productId>/stock` with `{ "quantityDelta": 5 }`.
   Notice `stockQuantity` becomes `5` and `status` automatically transitions back to `"Published"`.

### Step 7: Trigger Validation (`400`) & Conflict (`409`) Responses
1. Call `POST /api/v1/products` with `"sku": "!!"` and `"basePrice": -5` -> returns **HTTP `400 Bad Request`** (`ValidationProblemDetails` from `ValidationBehavior` + `GlobalExceptionHandler`).
2. Call `POST /api/v1/products` with `"sku": "MON-US32-4K"` (the SKU you already created) -> returns **HTTP `409 Conflict`** (`ProblemDetails` with `"code": "Product.DuplicateSku"`).

### Step 8: Soft Delete & SKU Reuse
1. Call `DELETE /api/v1/products/<productId>` -> returns **HTTP `204 No Content`**.
2. Call `GET /api/v1/products/<productId>` -> returns **HTTP `404 Not Found`** (filtered out by `!IsRemoved`).
3. Re-run `POST /api/v1/products` using the exact same `"sku": "MON-US32-4K"` -> succeeds with **HTTP `201 Created`** thanks to the `[IsRemoved] = 0` filtered unique index!

---

## 6. Troubleshooting Common Issues

- **SQL Server / LocalDB not started (`error: 52` or `error: 26`):**
  Verify SQL Server or LocalDB is running (`sqllocaldb info mssqllocaldb`, then `sqllocaldb start mssqllocaldb`), or switch to SQL Server in Docker using Option C above.
- **Certificate / TLS Error (`The certificate chain was issued by an authority that is not trusted`):**
  Ensure `TrustServerCertificate=True;` is included in your `DefaultConnection` string for local development.
- **Port `5146` or `7286` already in use:**
  Override the listening URL temporarily from the CLI:
  ```bash
  dotnet run --project src/ProductCatalog.Api --urls "http://localhost:5299"
  ```
- **`dotnet ef` command not found:**
  Install the EF Core CLI tool globally (`dotnet tool install --global dotnet-ef`) and reopen your terminal so the `.dotnet/tools` directory is on your `PATH`.

---

*Want to understand the engineering principles behind all of this? Continue to [Engineering Guide](engineering-guide.md).*
