# Product Catalog REST API

A simple, production-minded CRUD REST API built with **C# / .NET 8 (Minimal API)** and **PostgreSQL 16**, fully containerized with Docker. Built for the VisionTech Tech Lead assessment (Requirement #1: *"Deploy a simple REST API application using C# on Linux"*).

The focus is clean code and best practices — layered architecture, DTO separation, DI, EF Core migrations, validation, a global error envelope, and a real DB health check — not just "it runs".

---

## Stack

| Component | Choice |
|---|---|
| Runtime | .NET 8 (LTS) |
| API style | Minimal API |
| Database | PostgreSQL 16 |
| Data access | EF Core 8 + Npgsql |
| Container | Docker multi-stage (runtime-only image, non-root) |
| Docs | Swagger / OpenAPI |

---

## Architecture

```
HTTP request
   │
   ▼
Global Exception Middleware   ← consistent JSON error envelope
   │
   ▼
Endpoints (ProductEndpoints)  ← routing + input validation + HTTP status codes
   │
   ▼
Service (IProductService)     ← business logic, DTO ↔ entity mapping
   │
   ▼
AppDbContext (EF Core)        ← PostgreSQL
```

```
rest-api/
├── RestApi.csproj
├── Program.cs                 # composition root + pipeline + startup migration
├── appsettings.json           # no secrets; connection string comes from env
├── Models/
│   ├── Product.cs             # entity
│   └── Dtos.cs                # ProductRequest / ProductResponse
├── Data/AppDbContext.cs       # EF Core context + seed data
├── Services/ProductService.cs # IProductService + impl
├── Endpoints/ProductEndpoints.cs
├── Middleware/ExceptionHandlingMiddleware.cs
├── Migrations/                # EF Core migrations (InitialCreate + snapshot)
├── Dockerfile
├── docker-compose.yml
└── README.md
```

### Best practices applied
- **Layered architecture** — endpoints → service → DbContext; nothing piled into `Program.cs`.
- **DTOs separated from the entity** — `ProductRequest` / `ProductResponse` decouple the API contract from the DB model.
- **Dependency Injection** — `DbContext` and `IProductService` are injected.
- **EF Core migrations** — schema is version-controlled and reproducible; seed data included.
- **Input validation** + correct HTTP status codes (`201` with `Location`, `204`, `404`, `400` validation problem).
- **Global exception middleware** — consistent JSON error envelope, no leaked stack traces.
- **Real health check** — `/health` opens a DB connection and reports `Healthy`/`Unhealthy`.
- **12-factor config** — connection string read from `ConnectionStrings__Default` env var, never hardcoded or committed.

---

## API

| Method | Path | Description | Response |
|---|---|---|---|
| GET | `/api/products` | List all products | `200` + array |
| GET | `/api/products/{id}` | Get one product | `200` / `404` |
| POST | `/api/products` | Create a product | `201` + `Location` |
| PUT | `/api/products/{id}` | Update a product | `200` / `404` |
| DELETE | `/api/products/{id}` | Delete a product | `204` / `404` |
| GET | `/health` | Health check (verifies DB connection) | `200` / `503` |
| GET | `/swagger` | Interactive API docs | `200` |

**Product**

| Field | Type | Notes |
|---|---|---|
| `id` | int | PK, auto-increment |
| `name` | string | required, ≤ 200 chars |
| `price` | decimal | required, ≥ 0 |
| `stock` | int | required, ≥ 0 |
| `createdAt` | timestamp (UTC) | set automatically on create |

Error envelope (consistent JSON):
```json
{ "error": { "code": "not_found", "message": "Product 99 was not found." } }
```

---

## Run locally (Mac)

### Option A — everything in Docker (recommended)
```bash
cp .env.example .env        # optional; defaults work out of the box
docker compose up --build
```
Then open: <http://localhost:5080/swagger>

The API waits for Postgres to be healthy, runs migrations automatically (creating the `products` table + seed data), and starts listening on port `5080`.

### Option B — `dotnet run` against a Postgres container
```bash
# 1) start just Postgres
docker run --name restapi-pg -e POSTGRES_DB=restapi \
  -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres \
  -p 5432:5432 -d postgres:16-alpine

# 2) run the API (uses appsettings.Development.json → localhost:5432)
dotnet run
```
Swagger: <http://localhost:5080/swagger>

> Migrations run automatically at startup. To run them manually instead:
> `dotnet tool install --global dotnet-ef` then `dotnet ef database update`.

### Quick smoke test
```bash
curl http://localhost:5080/health
curl http://localhost:5080/api/products
curl -X POST http://localhost:5080/api/products \
  -H 'Content-Type: application/json' \
  -d '{"name":"USB-C Hub","price":320000,"stock":15}'
```
(`RestApi.http` has ready-to-run requests for VS Code / Rider.)

---

## Deploy to the VPS (OVH Ubuntu — `15.235.207.188`)

The host only needs Docker — no .NET or Postgres installed directly. A dedicated Postgres container keeps this assignment isolated from the existing `0xhuman-postgres` data.

```bash
# on the VPS
git clone <repo-url> rest-api && cd rest-api

# set a real DB password (not committed)
cp .env.example .env
nano .env                      # set POSTGRES_PASSWORD

docker compose up --build -d
docker ps                      # restapi-app + restapi-postgres should be Up
```

Verify: <http://15.235.207.188:5080/swagger>

```bash
# open the firewall port if accessing publicly (OVH/ufw)
sudo ufw allow 5080/tcp
# ...or skip the public port and use an SSH tunnel instead:
# ssh -L 5080:localhost:5080 user@15.235.207.188
```

**Update flow:** `git pull && docker compose up --build -d`

**Persistence check (demo):** data lives in the `restapi_pgdata` named volume.
```bash
docker compose restart api     # restart the app — data still there
docker compose down            # stop containers — volume preserved
docker compose up -d           # back up with the same data
```
(Use `docker compose down -v` only if you want to wipe the database volume.)

---

## Notes & decisions
- **Auto-migration at startup** with retry/backoff so the API tolerates Postgres still warming up.
- **Postgres port is not published** to the host in compose by default — only the API reaches it over the internal network. Uncomment the `ports` block in `docker-compose.yml` to inspect it directly.
- **Non-root container user** for the runtime image.
- Connection string is **only** ever supplied via environment variable / compose; `appsettings.json` ships empty.

## Future improvements (out of scope)
Auth (JWT), pagination & filtering, response caching (Redis), and CI/CD (GitHub Actions → build image → deploy on push).
