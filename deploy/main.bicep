@description('Environment name (prod, staging)')
param environment string = 'prod'

@description('Azure region')
param location string = resourceGroup().location

@description('Container image tag to deploy')
param imageTag string

var prefix = 'infinity-${environment}'

// ── Container Apps Environment (with Log Analytics) ─────────────────────────
resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2022-10-01' = {
  name: '${prefix}-logs'
  location: location
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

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
    administratorLoginPassword: 'ReplaceWithKeyVaultRef!'  // Use Key Vault in prod
    highAvailability: { mode: environment == 'prod' ? 'ZoneRedundant' : 'Disabled' }
    backup: { backupRetentionDays: 7, geoRedundantBackup: 'Enabled' }
  }
}

// ── Container App ────────────────────────────────────────────────────────────
resource api 'Microsoft.App/containerApps@2023-05-01' = {
  name: '${prefix}-api'
  location: location
  properties: {
    managedEnvironmentId: containerEnv.id
    configuration: {
      activeRevisionsMode: 'Multiple'   // Enables blue-green
      ingress: {
        external: true
        targetPort: 8080
        transport: 'http'
      }
    }
    template: {
      revisionSuffix: 'rev-${uniqueString(imageTag)}'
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
          image: 'ghcr.io/your-org/infinity-electronics/api:${imageTag}'
          resources: { cpu: json('0.5'), memory: '1Gi' }
          env: [
            { name: 'ASPNETCORE_ENVIRONMENT', value: environment }
            { name: 'ConnectionStrings__Redis', value: '${redis.properties.hostName}:6380,ssl=true,password=${redis.listKeys().primaryKey}' }
            { name: 'Erp__ProductsUrl', value: 'https://ncrecruitmentpubweu.blob.core.windows.net/cases/ecom/products-sample-v1.json' }
            { name: 'Erp__CategoriesUrl', value: 'https://ncrecruitmentpubweu.blob.core.windows.net/cases/ecom/categories-sample-v1.json' }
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

output apiUrl string = 'https://${api.properties.configuration.ingress.fqdn}'
