# Deployment Strategy

## Target Platform

**Azure** is the recommended cloud provider for InfinityElectronics because it aligns well with .NET workloads, managed PostgreSQL, Container Apps, and Azure DevOps pipelines.

## Environment Topology

| Environment | Purpose | Notes |
|-------------|---------|-------|
| `dev` | Developer integration | Single replica, smaller DB SKU |
| `staging` | Pre-production validation | Production-like sizing, synthetic load tests |
| `prod` | Customer-facing | Multi-zone, autoscaling, WAF enabled |

## Infrastructure Components

1. **Azure Container Apps** — hosts API and ERP sync worker as separate apps
2. **Azure Database for PostgreSQL Flexible Server** — catalog database
3. **Azure Cache for Redis** — optional response cache layer
4. **Azure Front Door** — global entry point, TLS, routing, edge caching
5. **Azure Key Vault** — API keys and connection strings
6. **Azure Monitor + Application Insights** — metrics, logs, alerts
7. **Azure Container Registry** — immutable container images

## CI/CD Pipeline Stages

```mermaid
flowchart LR
    A[Commit] --> B[Build & Test]
    B --> C[Container Image Build]
    C --> D[Push to ACR]
    D --> E[Deploy Staging Revision]
    E --> F[Smoke Tests]
    F --> G[Progressive Traffic Shift]
    G --> H[Production Complete]
    F -->|Failure| I[Rollback Revision]
```

### Stage details

1. **Build & Test**
   - `dotnet restore`
   - `dotnet build --configuration Release`
   - `dotnet test --configuration Release --no-build`
2. **Containerize**
   - Build API and Integration images from multi-stage Dockerfiles
   - Tag with commit SHA and `latest`
3. **Deploy**
   - Update Container App revision with new image
   - Inject secrets from Key Vault via managed identity
4. **Verify**
   - Hit `/api/v1/products?page=1&pageSize=1`
   - Confirm sync worker logs successful ERP import
5. **Release**
   - Shift traffic using Container Apps revision weights

## Zero-Downtime Deployment

- API containers are stateless; new revisions can start before old ones drain.
- Use **revision traffic splitting** rather than stopping the current revision.
- Database schema changes use backward-compatible migrations deployed before app rollout.
- Sync worker deployments can use `minReplicas: 0` so only one active sync runs at a time.

## Rollback Strategy

1. Re-route 100% traffic to the previous healthy revision (seconds-level rollback).
2. If schema migration caused issues, restore PostgreSQL point-in-time backup to a staging slot and fail over.
3. Pipeline automatically fails forward only after smoke tests pass.

## Secrets and Configuration

| Setting | Storage |
|---------|---------|
| `ConnectionStrings:Catalog` | Key Vault secret → Container App env var |
| `ApiSecurity:ApiKey` | Key Vault secret |
| `Erp:CategoriesUrl` / `Erp:ProductsUrl` | App configuration / environment variables |

## Sample Commands

```bash
# Build and test locally
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release

# Run API locally
dotnet run --project src/InfinityElectronics.Api

# Run ERP sync worker locally
dotnet run --project src/InfinityElectronics.Integration
```

## Observability Checklist

- Alert when API 5xx rate exceeds 1% for 5 minutes
- Alert when ERP sync fails twice consecutively
- Dashboard for p95 latency on product listing and detail endpoints
- Track orphan category reference count after each sync
