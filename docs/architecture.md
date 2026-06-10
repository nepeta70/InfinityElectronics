# InfinityElectronics — Architecture

## Overview

InfinityElectronics is designed as a cloud-native e-commerce catalog platform that can absorb Black Friday and holiday traffic spikes while keeping ERP product data synchronized and serving a fast, documented API to the storefront.

The solution separates **read-optimized API traffic** from **ERP integration workloads** so each can scale independently.

## High-Level Architecture

```mermaid
flowchart TB
    subgraph Clients
        FE[Storefront / SPA]
        Partners[Partner Integrations]
    end

    subgraph Edge
        CDN[Azure Front Door / CDN]
        WAF[Web Application Firewall]
    end

    subgraph AppTier[Application Tier - Azure Container Apps]
        API[Catalog API<br/>ASP.NET Core 10]
        Sync[ERP Sync Worker<br/>.NET Worker Service]
    end

    subgraph DataTier[Data Tier]
        PG[(Azure PostgreSQL Flexible Server)]
        Redis[(Azure Cache for Redis)]
    end

    subgraph Integration[ERP Integration]
        ERP[InfinityElectronics ERP]
        Blob[ERP Export Endpoints]
    end

    subgraph Ops[Operations]
        KV[Azure Key Vault]
        Monitor[Azure Monitor / App Insights]
        Pipeline[Azure DevOps CI/CD]
    end

    FE --> CDN --> WAF --> API
    Partners --> WAF
    API --> Redis
    API --> PG
    Sync --> Blob
    Blob --> ERP
    Sync --> PG
    API --> KV
    Sync --> KV
    API --> Monitor
    Sync --> Monitor
    Pipeline --> AppTier
```

## Components

| Component | Responsibility | Scaling approach |
|-----------|----------------|------------------|
| **Catalog API** | Product listing and detail endpoints for the storefront | Horizontal pod autoscaling on CPU, request rate, and p95 latency |
| **ERP Sync Worker** | Periodic import and upsert of categories/products | Scale to zero between sync windows; increase replicas for large backfills |
| **PostgreSQL** | System of record for catalog data | Read replicas for API read traffic; connection pooling via PgBouncer |
| **Redis** | Hot product/detail cache | Cluster mode for HA; TTL-based cache invalidation after sync |
| **Azure Front Door** | Global load balancing, TLS termination, caching | Built-in anycast edge network |
| **Key Vault** | API keys, DB credentials, ERP secrets | Managed identity access from Container Apps |

## Data Integration Flow

```mermaid
sequenceDiagram
    participant Worker as ERP Sync Worker
    participant ERP as ERP Export API
    participant DB as PostgreSQL

    Worker->>ERP: GET /categories
    ERP-->>Worker: Category JSON feed
    Worker->>ERP: GET /products
    ERP-->>Worker: Product JSON feed
    Worker->>Worker: Upsert categories
    Worker->>Worker: Create placeholder categories for orphan refs
    Worker->>Worker: Upsert products
    Worker->>DB: Commit transaction
    Note over Worker,DB: Metrics emitted for orphan refs and sync duration
```

### Conflict and consistency strategy

1. **ERP is the source of truth** for catalog attributes (title, price, description, category, image).
2. **Upsert by stable ERP ID** ensures idempotent imports and safe retries.
3. **Categories are synchronized before products** to preserve referential integrity.
4. **Orphan category references** (present in product feed but missing in category feed) create placeholder categories and increment a monitoring counter for data-quality follow-up.
5. **Periodic sync** (default every 15 minutes) balances freshness with ERP load; webhook or queue-driven sync can be added for near-real-time updates.

## API Design

| Endpoint | Purpose |
|----------|---------|
| `GET /api/v1/products` | Paginated listing with optional `categoryId`, `search`, `minPrice`, `maxPrice` |
| `GET /api/v1/products/{id}` | Product detail for PDP rendering |

Security measures in this implementation:

- Optional `X-Api-Key` header for partner/frontend access
- Problem Details (`RFC 7807`) for error responses
- OpenAPI specification exposed in development via Scalar

## Scaling, Fault Tolerance, and High Availability

### Scaling

- **API**: Stateless containers behind Front Door; autoscale on concurrent requests and CPU.
- **Database**: Vertical scaling for write bursts; read replicas for listing traffic.
- **Cache**: Redis absorbs repeated PDP and PLP reads during campaigns.

### Fault tolerance

- Health probes on API containers with automatic restart.
- Sync worker retries with structured logging; failed sync does not impact API availability.
- Database backups with point-in-time restore.

### High availability

- Multi-zone Container Apps environment.
- PostgreSQL zone-redundant HA option.
- Redis with replication.

## Zero-Downtime Deployments

1. Build and test in CI.
2. Deploy new container revision with **traffic weight 0%**.
3. Run smoke tests against the new revision URL.
4. Shift traffic gradually (10% → 50% → 100%).
5. Roll back by restoring previous revision weights if error rate or latency degrades.

## Local Development Mapping

The repository uses SQLite locally for fast onboarding. Production maps the same EF Core model to PostgreSQL without code changes—only the connection string differs.

| Production service | Local equivalent |
|--------------------|------------------|
| Azure Container Apps (API) | `InfinityElectronics.Api` |
| Azure Container Apps (Worker) | `InfinityElectronics.Integration` |
| PostgreSQL | SQLite file `catalog.db` |
| Redis | Not required locally (optional future enhancement) |
| Key Vault API key | `appsettings.Development.json` |
