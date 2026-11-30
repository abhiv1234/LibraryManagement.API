# LibraryManagement.API

ASP.NET Core (.NET 10) Web API for running a library: catalog, members, borrowing, reservations and fines.
Layered as Controllers → Services → Repositories → EF Core (SQL Server).

## Features

| Area | What it does |
|------|--------------|
| **Auth** | Register / login with JWT bearer tokens, change password, roles `Admin`, `Librarian`, `Member`. Passwords are PBKDF2-hashed. Login/register are rate limited. |
| **Catalog** | Books, authors, categories (CRUD). Public search by title / ISBN / author, filter by author, category and availability, sort and paginate. Soft delete for books. |
| **Members** | List/search, profile update, activate/deactivate, role change (admin), membership renewal, admin-created staff accounts. |
| **Loans** | Borrow, return, renew. Rules: active-member + valid membership, max active loans, no overdue loans, no unpaid fines, no duplicate borrow, copies held for reservations are respected. |
| **Fines** | Late returns create a fine (`FinePerDay` × started days). Members pay their own fines; unpaid fines block borrowing. |
| **Reservations** | Queue for books with no free copies. A returned copy is held for the next member for `ReservationHoldDays`; unclaimed holds expire (background worker) and pass to the next in line. |
| **Reports** | Staff dashboard: stock, members, active/overdue loans, open reservations, unpaid fines, top borrowed books. |
| **Ops** | Global exception middleware with a uniform `ApiResponse` envelope, validation errors in the same shape, CORS, `/health`, Swagger with a Bearer box (Development). |

## Getting started

```bash
# 1. Configure secrets (a dev key is already in appsettings.Development.json)
dotnet user-secrets init --project LibraryManagement.API
dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>" --project LibraryManagement.API
dotnet user-secrets set "Seed:AdminPassword" "<admin password>" --project LibraryManagement.API

# 2. Run (Development creates the schema automatically and seeds an admin + categories)
dotnet run --project LibraryManagement.API
```

Swagger UI: `https://localhost:7200/swagger`. Development seed login: `admin@library.local` / `Admin@12345`
(change it - `Seed:AdminPassword`).

### Database

* **Local quick start**: `Database:AutoCreate = true` (set in `appsettings.Development.json`) builds the schema from the model.
* **Migrations (recommended before production)**:
  ```bash
  dotnet tool install --global dotnet-ef
  dotnet ef migrations add InitialCreate --project LibraryManagement.API
  ```
  then set `Database:ApplyMigrations = true` and `Database:AutoCreate = false`. If you already created the
  database with `AutoCreate`, drop it first (`dotnet ef database drop`) so migrations can create it cleanly.
* Connection string: `ConnectionStrings:DefaultConnection` (SQL Server).

### Configuration (`appsettings.json`)

```jsonc
"Library": {
  "MaxActiveLoans": 5, "LoanDays": 14, "MaxRenewals": 2,
  "FinePerDay": 5.0, "ReservationHoldDays": 3, "MembershipYears": 1
},
"Jwt": { "Key": "", "Issuer": "...", "Audience": "...", "ExpiryMinutes": 60 },
"Cors": { "AllowedOrigins": [ "https://my-frontend.example" ] }
```

## API overview

All responses use `{ "success": bool, "message": string?, "data": ..., "errors": [..]? }`.
Lists return `data: { items, page, pageSize, totalCount, totalPages }` (`?page=1&pageSize=10`).

| Endpoint | Access |
|----------|--------|
| `POST /api/auth/register`, `POST /api/auth/login` | public |
| `GET /api/auth/me`, `POST /api/auth/change-password` | signed in |
| `GET /api/books`, `GET /api/books/{id}`, same for `/authors`, `/categories` | public |
| `POST/PUT/DELETE /api/books`, `/authors`, `/categories` | Admin, Librarian |
| `GET /api/members`, `PATCH /api/members/{id}/status`, `POST /api/members/{id}/renew-membership` | Admin, Librarian |
| `GET/PUT /api/members/{id}` | self or staff |
| `POST /api/members`, `PATCH /api/members/{id}/role`, `DELETE /api/members/{id}` | Admin |
| `GET /api/loans`, `GET /api/loans/{id}`, `POST /api/loans/borrow`, `POST /api/loans/{id}/renew` | signed in (members see only their own) |
| `POST /api/loans/{id}/return`, `GET /api/loans/overdue` | Admin, Librarian |
| `GET /api/reservations`, `POST /api/reservations`, `POST /api/reservations/{id}/cancel` | signed in (members see only their own) |
| `GET /api/fines`, `POST /api/fines/{id}/pay` | signed in (members see only their own) |
| `GET /api/reports/dashboard` | Admin, Librarian |
| `GET /health` | public |

Sample requests: `LibraryManagement.API/LibraryManagement.API.http`.

## Tests

```bash
dotnet test
```

xUnit tests run the real services against an in-memory EF database and cover the borrowing, return/fine,
renewal, reservation-queue and catalog rules.
