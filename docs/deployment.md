# Deployment Strategy

## Target Platform

**Azure** is the recommended cloud provider for InfinityElectronics because it aligns well with .NET workloads, managed PostgreSQL, Container Apps, and Azure DevOps pipelines.

## Environment Topology

|Environment|Purpose|API Replicas|DB High Availability|Notes|
|-|-|-|-|-|
|`dev`|Developer integration|1|Disabled|Single replica, smaller DB SKU|
|`staging`|Pre-production validation|2|Disabled|Production-like sizing, synthetic load tests|
|`prod`|Customer-facing|2+|ZoneRedundant|Multi-zone, autoscaling, geo-redundant backups|

## Infrastructure Components

1. **Azure Container Apps** — hosts API (`infinity-{env}-api`) and ERP sync worker (`infinity-{env}-sync`) as separate apps
2. **Azure Database for PostgreSQL Flexible Server** (`infinity-{env}-postgres`) — catalog database (v16, `Standard\_D2s\_v3`, GeneralPurpose tier)
3. **Azure Cache for Redis** (`infinity-{env}-redis`) — response cache layer (`Standard`, `C1`, TLS 1.2 required)
4. **Azure Log Analytics** (`infinity-{env}-logs`) — centralized logging (30-day retention)
5. **Azure Monitor + Application Insights** — metrics, logs, alerts
6. **Azure Key Vault** — API keys and connection strings *(currently referenced as `ReplaceWithKeyVaultRef!` in Bicep)*
7. **Azure Front Door** — global entry point, TLS, routing, edge caching *(recommended, not in Bicep)*
8. **Azure Container Registry / GitHub Container Registry** — immutable container images (`ghcr.io/your-org/infinity-electronics`)

## Container App Specifications

### API Container App (`infinity-{env}-api`)

|Property|Value|
|-|-|
|Image|`ghcr.io/your-org/infinity-electronics/api:{apiImageTag}`|
|CPU|0.5|
|Memory|1Gi|
|Ingress|External, HTTP on port 8080|
|Active Revisions Mode|`Multiple` (supports blue-green / traffic splitting)|
|Min Replicas|1 (dev/staging), 2 (prod)|
|Max Replicas|20|
|Scaling Rule|HTTP — 50 concurrent requests per replica|
|Liveness Probe|`/health` on 8080, initial delay 10s, period 30s|
|Readiness Probe|`/health` on 8080, initial delay 5s, period 10s|

### ERP Sync Worker Container App (`infinity-{env}-sync`)

|Property|Value|
|-|-|
|Image|`ghcr.io/your-org/infinity-electronics/sync:{workerImageTag}`|
|CPU|0.25|
|Memory|0.5Gi|
|Ingress|None (background worker, not HTTP-facing)|
|Active Revisions Mode|`Single` (only one revision active)|
|Min/Max Replicas|1 / 1 (never scale out — concurrent syncs would race on upserts)|
|Liveness Probe|`/health` on 8081, initial delay 15s, period 60s, failure threshold 3|
|Readiness Probe|None (worker receives no traffic)|

## CI/CD Pipeline Stages

```mermaid
flowchart LR
    A\[Commit] --> B\[Build \& Test]
    B --> C\[Container Image Build]
    C --> D\[Push to GHCR]
    D --> E\[Deploy Staging Revision]
    E --> F\[Smoke Tests]
    F --> G\[Progressive Traffic Shift]
    G --> H\[Production Complete]
    F -->|Failure| I\[Rollback Revision]
```

### Stage Details

1. **Build \& Test**

   * `dotnet restore`
   * `dotnet build --configuration Release`
   * `dotnet test --configuration Release --no-build`
2. **Containerize**

   * Build API (`ghcr.io/your-org/infinity-electronics/api`) and Sync Worker (`ghcr.io/your-org/infinity-electronics/sync`) images from multi-stage Dockerfiles
   * Tag with commit SHA and `latest`
3. **Deploy**

   * Update Container App revision with new image tag (`apiImageTag` / `workerImageTag`)
   * Inject secrets from Key Vault via managed identity
   * API uses `revisionSuffix: rev-${uniqueString(apiImageTag)}` for traceability
4. **Verify**

   * Hit `/health` on API (port 8080)
   * Confirm sync worker `/health` endpoint (port 8081) responds and logs show successful ERP import
5. **Release**

   * Shift traffic using Container Apps revision weights (API only; worker is `Single` mode)

## Zero-Downtime Deployment

* API containers are stateless; new revisions can start before old ones drain.
* API uses `activeRevisionsMode: Multiple` enabling **revision traffic splitting** rather than stopping the current revision.
* Database schema changes use backward-compatible migrations deployed before app rollout.
* Sync worker uses `activeRevisionsMode: Single` with `minReplicas: 1` / `maxReplicas: 1` — only one active sync runs at a time to prevent concurrent upsert races.

## Rollback Strategy

1. Re-route 100% traffic to the previous healthy API revision (seconds-level rollback).
2. For the sync worker, revert to the previous image tag and redeploy (single revision mode ensures clean replacement).
3. If schema migration caused issues, restore PostgreSQL point-in-time backup (7-day retention, geo-redundant) to a staging slot and fail over.
4. Pipeline automatically fails forward only after smoke tests pass.

## Secrets and Configuration

|Setting|Storage|Bicep Reference|
|-|-|-|
|`ConnectionStrings\_\_Postgres`|Key Vault secret → Container App env var|`ReplaceWithKeyVaultRef!` placeholder|
|`ConnectionStrings\_\_Redis`|Key Vault secret → Container App env var|`redis.listKeys().primaryKey`|
|`ASPNETCORE\_ENVIRONMENT` / `DOTNET\_ENVIRONMENT`|Environment parameter|`environment`|
|`Erp\_\_ProductsUrl`|App configuration / environment variables|`https://ncrecruitmentpubweu.blob.core.windows.net/cases/ecom/products-sample-v1.json`|
|`Erp\_\_CategoriesUrl`|App configuration / environment variables|`https://ncrecruitmentpubweu.blob.core.windows.net/cases/ecom/categories-sample-v1.json`|

> \*\*Note:\*\* The Bicep file currently hardcodes the PostgreSQL admin password as `ReplaceWithKeyVaultRef!`. This should be replaced with a Key Vault reference before production use.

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

# Deploy via Azure CLI
az deployment group create   --resource-group infinity-prod-rg   --template-file main.bicep   --parameters environment=prod apiImageTag=abc123
```

## Observability Checklist

* Alert when API 5xx rate exceeds 1% for 5 minutes
* Alert when ERP sync fails twice consecutively
* Dashboard for p95 latency on product listing and detail endpoints
* Track orphan category reference count after each sync
* Monitor Container App replica count approaching `maxReplicas: 20`
* Alert on Log Analytics workspace ingestion rate anomalies

