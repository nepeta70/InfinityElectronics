# InfinityElectronics E-commerce Platform

.NET 10 solution for the Novicell case study: scalable catalog API, ERP data integration, and cloud deployment artifacts for InfinityElectronics.

## Solution Structure

```
src/
  InfinityElectronics.Domain/          Shared entities, DTOs, and abstractions
  InfinityElectronics.Infrastructure/  EF Core persistence, ERP client, sync logic
  InfinityElectronics.Api/               Product listing & detail REST API
  InfinityElectronics.ERP.Sync/       Background ERP synchronization worker
tests/
  InfinityElectronics.Api.Tests/
  InfinityElectronics.ERP.Sync.Tests/
docs/
  architecture.md                      High-level design and diagrams
  deployment.md                        CI/CD and Azure deployment approach
deploy/
  main.bicep						
  docker-compose.yml				   For local testing with Docker	
  azure-pipelines.yml                  Sample pipeline
  Dockerfile.api / Dockerfile.erp
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Quick Start

```bash
# Restore, build, and test
dotnet restore
dotnet build
dotnet test

# Run the catalog API (seeds from ERP on first startup if database is empty)
dotnet run --project src/InfinityElectronics.Api

# Run the ERP sync worker (periodic background import)
dotnet run --project src/InfinityElectronics.ERP.Sync
```

API documentation (development): [http://localhost:5080/scalar/v1](http://localhost:5080/scalar/v1)

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/api/v1/products` | Paginated product listing |
| `GET` | `/api/v1/products/{id}` | Product detail |

### Listing query parameters

- `page` (default: 1)
- `pageSize` (default: 20, max: 100)
- `categoryId`
- `search`
- `minPrice`
- `maxPrice`

### Authentication

When `ApiSecurity:ApiKey` is configured, pass the key in the `X-Api-Key` header. Development default: `dev-local-api-key`.

### Examples

```bash
curl -H "X-Api-Key: dev-local-api-key" "http://localhost:5080/api/v1/products?page=1&pageSize=5"
curl -H "X-Api-Key: dev-local-api-key" "http://localhost:5080/api/v1/products/el-01"
```

## ERP Data Integration

The integration worker fetches sample ERP exports:

- Categories: `categories-sample-v1.json`
- Products: `products-sample-v1.json`

Synchronization uses an **upsert-by-ID** strategy:

1. Import categories
2. Create placeholder categories for orphan product references
3. Import products
4. Emit metrics for data-quality issues (orphan category refs)

## Documentation

- [Architecture](docs/architecture.md) — components, scaling, HA, diagrams
- [Deployment](docs/deployment.md) — Azure CI/CD, zero-downtime, rollback

## Case Study Mapping

| Requirement | Deliverable |
|-------------|-------------|
| Architecture design | `docs/architecture.md` with Mermaid diagrams |
| ERP data integration | `InfinityElectronics.ERP.Sync` + `ProductSyncService` |
| Product APIs | `InfinityElectronics.Api` minimal API endpoints |
| Deployment strategy | `docs/deployment.md`, `deploy/azure-pipelines.yml`, Dockerfiles |
| API documentation | OpenAPI + Scalar UI (development) |
| Unit tests | `tests/` projects |
| Security | API key middleware |
