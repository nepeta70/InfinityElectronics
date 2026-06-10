# InfinityElectronics — Architecture

## Overview

InfinityElectronics is designed as a cloud-native e-commerce catalog platform that can absorb Black Friday and holiday traffic spikes while keeping ERP product data synchronized and serving a fast, documented API to the storefront.

The platform explicitly separates **read-optimized API traffic** from **write-heavy ERP integration workloads** so each can scale independently without resource contention.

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
        PG[(Azure PostgreSQL Flexible Server v18)]
        Redis[(Azure Cache for Redis)]
    end

    subgraph Integration[ERP Integration]
        ERP[InfinityElectronics ERP]
        Blob[ERP Export Endpoints]
    end

    subgraph Ops[Operations]
        KV[Azure Key Vault]
        Monitor[Azure Monitor / App Insights]
        Pipeline[GitHub Actions CI/CD]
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