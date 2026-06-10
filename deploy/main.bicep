@description('Environment name (prod, staging)')
param environment string = 'prod'

@description('Azure region')
param location string = resourceGroup().location

@description('API container image tag to deploy')
param apiImageTag string

@description('ERP Sync worker container image tag to deploy')
param workerImageTag string = apiImageTag

var prefix = 'infinity-${environment}'
var registryBase = 'ghcr.io/your-org/infinity-electronics'

var postgresConnectionString = 'Host=${postgres.properties.fullyQualifiedDomainName};Database=infinityelectronics;Username=infinityadmin;Password=ReplaceWithKeyVaultRef!;SSL Mode=Require'
var redisConnectionString = '${redis.properties.hostName}:6380,ssl=true,password=${redis.listKeys().primaryKey}'

// ── Log Analytics ────────────────────────────────────────────────────────────
resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2022-10-01' = {
  name: '${prefix}-logs'
  location: location
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

// ── Container Apps Environment ───────────────────────────────────────────────
resource containerEnv 'Microsoft.App/managedEnvironments@2023-05-01' = {
  name: '${prefix}-env'
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logAnalytics.properties.customerId
        sharedKey: logAnalytics.listKeys().primarySharedKey
      }
    }
  }
}

// ── Azure Cache for Redis ────────────────────────────────────────────────────
resource redis 'Microsoft.Cache/redis@2023-08-01' = {
  name: '${prefix}-redis'
  location: location
  properties: {
    sku: { name: 'Standard', family: 'C', capacity: 1 }
    enableNonSslPort: false
    minimumTlsVersion: '1.2'
  }
}

// ── PostgreSQL Flexible Server ───────────────────────────────────────────────
resource postgres 'Microsoft.DBforPostgreSQL/flexibleServers@2023-06-01-preview' = {
  name: '${prefix}-postgres'
  location: location
  sku: { name: 'Standard_D2s_v3', tier: 'GeneralPurpose' }
  properties: {
    version: '16'
    administratorLogin: 'infinityadmin'
    administratorLoginPassword: 'ReplaceWithKeyVaultRef!'
    highAvailability: { mode: environment == 'prod' ? 'ZoneRedundant' : 'Disabled' }
    backup: { backupRetentionDays: 7, geoRedundantBackup: 'Enabled' }
  }
}

// ── API Container App ────────────────────────────────────────────────────────
resource api 'Microsoft.App/containerApps@2023-05-01' = {
  name: '${prefix}-api'
  location: location
  properties: {
    managedEnvironmentId: containerEnv.id
    configuration: {
      activeRevisionsMode: 'Multiple'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'http'
      }
    }
    template: {
      revisionSuffix: 'rev-${uniqueString(apiImageTag)}'
      scale: {
        minReplicas: environment == 'prod' ? 2 : 1
        maxReplicas: 20
        rules: [
          {
            name: 'http-scaling'
            http: { metadata: { concurrentRequests: '50' } }
          }
        ]
      }
      containers: [
        {
          name: 'api'
          image: '${registryBase}/api:${apiImageTag}'
          resources: { cpu: json('0.5'), memory: '1Gi' }
          env: [
            { name: 'ASPNETCORE_ENVIRONMENT',        value: environment }
            { name: 'ConnectionStrings__Postgres',    value: postgresConnectionString }
            { name: 'ConnectionStrings__Redis',       value: redisConnectionString }
            { name: 'Erp__ProductsUrl',    value: 'https://ncrecruitmentpubweu.blob.core.windows.net/cases/ecom/products-sample-v1.json' }
            { name: 'Erp__CategoriesUrl',  value: 'https://ncrecruitmentpubweu.blob.core.windows.net/cases/ecom/categories-sample-v1.json' }
          ]
          probes: [
            {
              type: 'Liveness'
              httpGet: { path: '/health', port: 8080 }
              initialDelaySeconds: 10
              periodSeconds: 30
            }
            {
              type: 'Readiness'
              httpGet: { path: '/health', port: 8080 }
              initialDelaySeconds: 5
              periodSeconds: 10
            }
          ]
        }
      ]
    }
  }
}

// ── ERP Sync Worker Container App ────────────────────────────────────────────
// No ingress — this is a background worker, not HTTP-facing.
// Single replica: the sync is write-heavy (upsert); running multiple replicas
// would cause concurrent writes to the same rows without coordination.
resource syncWorker 'Microsoft.App/containerApps@2023-05-01' = {
  name: '${prefix}-sync'
  location: location
  properties: {
    managedEnvironmentId: containerEnv.id
    configuration: {
      activeRevisionsMode: 'Single'   // Only one revision active — no blue-green needed for a worker
    }
    template: {
      revisionSuffix: 'rev-${uniqueString(workerImageTag)}'
      scale: {
        minReplicas: 1
        maxReplicas: 1    // Never scale out — concurrent syncs would race on upserts
      }
      containers: [
        {
          name: 'sync'
          image: '${registryBase}/sync:${workerImageTag}'
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
          env: [
            { name: 'DOTNET_ENVIRONMENT',          value: environment }
            { name: 'ConnectionStrings__Postgres',  value: postgresConnectionString }
            { name: 'ConnectionStrings__Redis',     value: redisConnectionString }
            { name: 'Erp__ProductsUrl',    value: 'https://ncrecruitmentpubweu.blob.core.windows.net/cases/ecom/products-sample-v1.json' }
            { name: 'Erp__CategoriesUrl',  value: 'https://ncrecruitmentpubweu.blob.core.windows.net/cases/ecom/categories-sample-v1.json' }
          ]
          probes: [
            {
              // Liveness only — no readiness needed since the worker receives no traffic.
              // If the process hangs, Container Apps will restart it.
              type: 'Liveness'
              httpGet: { path: '/health', port: 8081 }
              initialDelaySeconds: 15
              periodSeconds: 60
              failureThreshold: 3
            }
          ]
        }
      ]
    }
  }
}

// ── Outputs ──────────────────────────────────────────────────────────────────
output apiUrl string = 'https://${api.properties.configuration.ingress.fqdn}'
