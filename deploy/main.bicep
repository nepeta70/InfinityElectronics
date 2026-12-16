
@description('API container image tag to deploy')
param apiImageTag string

@description('ERP Sync worker container image tag to deploy')
param workerImageTag string = apiImageTag

@description('Azure region')
param location string = resourceGroup().location

@description('ERP products feed URL')
param erpProductsUrl string

@description('ERP categories feed URL')
param erpCategoriesUrl string

@secure()
@description('PostgreSQL administrator login')
param postgresAdministratorLogin string

@secure()
@description('PostgreSQL administrator password')
param postgresAdministratorPassword string

@secure()
@description('PostgreSQL connection string, shared by API and Sync')
param postgresConnectionString string

@secure()
@description('Redis connection string, shared by API and Sync')
param redisConnectionString string

@secure()
@description('Redis server password')
param redisPassword string

@secure()
@description('Microsoft provider authentication secret')
param microsoftProviderAuthenticationSecret string

@secure()
@description('API key used to protect the API')
param apiKey string

@secure()
@description('GitHub PAT (read:packages) used by Container Apps to pull from GHCR')
param ghcrPullToken string

var registryBase = 'ghcr.io/nepeta70/infinity-electronics'

// Existing Container Apps Environment

resource containerEnv 'Microsoft.App/managedEnvironments@2026-07-01' existing = {
  name: 'infinity'
}

// PostgreSQL Flexible Server

resource postgres 'Microsoft.DBforPostgreSQL/flexibleServers@2026-10-01' = {
  name: 'infinity-postgres'
  location: location
  sku: {
    name: 'Standard_B1ms'
    tier: 'Burstable'
  }
  properties: {
    administratorLogin: postgresAdministratorLogin
    administratorLoginPassword: postgresAdministratorPassword
    version: '18'
    backup: {
      immutableBackup: 'Disabled'
      backupRetentionDays: 7
      geoRedundantBackup: 'Disabled'
    }
    highAvailability: {
      mode: 'Disabled'
    }
    network: {
      publicNetworkAccess: 'Enabled'
    }
    storage: {
      storageSizeGB: 32
      type: 'Premium_LRS'
      tier: 'P4'
      iops: 120
      autoGrow: 'Disabled'
    }
    authConfig: {
      passwordAuth: 'Enabled'
      activeDirectoryAuth: 'Disabled'
    }
    dataEncryption: {
      type: 'SystemManaged'
    }
    fipsMode: 'Disabled'
  }
}

// Redis Container App

resource redis 'Microsoft.App/containerApps@2026-07-01' = {
  name: 'redis'
  location: location
  properties: {
    managedEnvironmentId: containerEnv.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      maxInactiveRevisions: 10
      secrets: [
        {
          name: 'redis-pwd'
          value: redisPassword
        }
      ]
      ingress: {
        external: false
        targetPort: 6379
        exposedPort: 6379
        transport: 'tcp'
        stickySessions: {
          affinity: 'none'
        }
        traffic: [
          {
            latestRevision: true
            weight: 100
          }
        ]
      }
    }
    template: {
      containers: [
        {
          name: 'redis'
          image: 'docker.io/library/redis:alpine'
          command: [
            'sh'
            '-c'
          ]
          args: [
            'exec redis-server --requirepass "$REDIS_PASSWORD" --loglevel warning'
          ]
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
          env: [
            {
              name: 'REDIS_PASSWORD'
              secretRef: 'redis-pwd'
            }
          ]
          probes: [
            {
              type: 'Liveness'
              tcpSocket: {
                port: 6379
              }
              failureThreshold: 3
              initialDelaySeconds: 0
              periodSeconds: 10
              successThreshold: 1
              timeoutSeconds: 5
            }
            {
              type: 'Readiness'
              tcpSocket: {
                port: 6379
              }
              failureThreshold: 48
              initialDelaySeconds: 0
              periodSeconds: 5
              successThreshold: 1
              timeoutSeconds: 5
            }
            {
              type: 'Startup'
              tcpSocket: {
                port: 6379
              }
              failureThreshold: 240
              initialDelaySeconds: 1
              periodSeconds: 1
              successThreshold: 1
              timeoutSeconds: 3
            }
          ]
        }
      ]
      scale: {
        minReplicas: 0
        maxReplicas: 1
        cooldownPeriod: 300
        pollingInterval: 30
        rules: [
          {
            name: 'tcp-scaler'
            tcp: {
              metadata: {
                concurrentConnections: '10'
              }
            }
          }
        ]
      }
    }
  }
}

resource redisResiliencyPolicy 'Microsoft.App/containerApps/resiliencyPolicies@2026-03-02-preview' = {
  parent: redis
  name: 'redis-resiliency'
  properties: {
    tcpConnectionPool: {
      maxConnections: 100
    }
    tcpRetryPolicy: {
      maxConnectAttempts: 3
    }
    timeoutPolicy: {
      connectionTimeoutInSeconds: 5
      responseTimeoutInSeconds: 15
    }
  }
}

// API Container App

resource api 'Microsoft.App/containerApps@2026-07-01' = {
  name: 'infinity-api'
  location: location
  properties: {
    managedEnvironmentId: containerEnv.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      maxInactiveRevisions: 10
      registries: [
      {
        server: 'ghcr.io'
        username: 'nepeta70'
        passwordSecretRef: 'ghcr-token'
      }]
      secrets: [
        {
          name: 'ghcr-token'
          value: ghcrPullToken
        }
        {
          name: 'connectionstring-postgres'
          value: postgresConnectionString
        }
        {
          name: 'connectionstring-redis'
          value: redisConnectionString
        }
        {
          name: 'microsoft-provider-authentication-secret'
          value: microsoftProviderAuthenticationSecret
        }
        { name: 'api-key', value: apiKey }
      ]
      ingress: {
        external: true
        targetPort: 5080
        exposedPort: 0
        transport: 'Auto'
        stickySessions: {
          affinity: 'none'
        }
        traffic: [
          {
            latestRevision: true
            weight: 100
          }
        ]
      }
    }
    template: {
      scale: {
        minReplicas: 0
        maxReplicas: 2
        cooldownPeriod: 300
        pollingInterval: 30
        rules: [
          {
            name: 'http-scaler'
            http: {
              metadata: {
                concurrentRequests: '10'
              }
            }
          }
        ]
      }
      containers: [
        {
          name: 'infinity-api'
          image: '${registryBase}/api:${apiImageTag}'
          resources: {
            cpu: json('0.5')
            memory: '1Gi'
          }
          env: [
            {
              name: 'ASPNETCORE_ENVIRONMENT'
              value: 'Production'
            }
            {
              name: 'ConnectionStrings__Postgres'
              secretRef: 'connectionstring-postgres'
            }
            {
              name: 'ConnectionStrings__Redis'
              secretRef: 'connectionstring-redis'
            }
            {
              name: 'Logging__LogLevel__Default'
              value: 'Warning'
            }
            {
              name: 'Logging__LogLevel__Microsoft.AspNetCore'
              value: 'Warning'
            }
            {
              name: 'ApiSecurity__ApiKey'
              value: ''
            }
          ]
          probes: [
            {
              type: 'Liveness'
              tcpSocket: {
                port: 5080
              }
              failureThreshold: 3
              initialDelaySeconds: 0
              periodSeconds: 10
              successThreshold: 1
              timeoutSeconds: 5
            }
            {
              type: 'Readiness'
              tcpSocket: {
                port: 5080
              }
              failureThreshold: 48
              initialDelaySeconds: 0
              periodSeconds: 5
              successThreshold: 1
              timeoutSeconds: 5
            }
            {
              type: 'Startup'
              tcpSocket: {
                port: 5080
              }
              failureThreshold: 240
              initialDelaySeconds: 1
              periodSeconds: 1
              successThreshold: 1
              timeoutSeconds: 3
            }
          ]
        }
      ]    
    }
  }
}

resource apiResiliencyPolicy 'Microsoft.App/containerApps/resiliencyPolicies@2026-03-02-preview' = {
  parent: api
  name: 'infinity-api-resiliency'
  properties: {
    timeoutPolicy: {
      connectionTimeoutInSeconds: 10
      responseTimeoutInSeconds: 60
    }
    httpRetryPolicy: {
      maxRetries: 3
      retryBackOff: {
        initialDelayInMilliseconds: 1000
        maxIntervalInMilliseconds: 10000
      }
      matches: {
        errors: [ '5xx' ]
      }
    }
    circuitBreakerPolicy: {
      consecutiveErrors: 5
      intervalInSeconds: 10
      maxEjectionPercent: 100
    }
    httpConnectionPool: {
      http1MaxPendingRequests: 1024
      http2MaxRequests: 1024
    }
  }
}

// ERP Sync Worker Container App

resource syncWorker 'Microsoft.App/containerApps@2026-07-01' = {
  name: 'infinity-sync'
  location: location
  properties: {
    managedEnvironmentId: containerEnv.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      maxInactiveRevisions: 10
      registries: [
        {
          server: 'ghcr.io'
          username: 'nepeta70'
          passwordSecretRef: 'ghcr-token'
        }
      ]
      secrets: [
        {
          name: 'ghcr-token'
          value: ghcrPullToken
        }
        {
          name: 'connectionstring-postgres'
          value: postgresConnectionString
        }
        {
          name: 'connectionstring-redis'
          value: redisConnectionString
        }
      ]
    }
    template: {
      scale: {
        minReplicas: 0
        maxReplicas: 1
        cooldownPeriod: 300
        pollingInterval: 30
      }
      containers: [
        {
          name: 'infinity-sync'
          image: '${registryBase}/sync:${workerImageTag}'
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
          env: [
            { name: 'Erp__ProductsUrl',  value: erpProductsUrl }
            { name: 'Erp__CategoriesUrl', value: erpCategoriesUrl }
            {
              name: 'SyncWorker__Interval'
              value: '24:00:00'
            }
            {
              name: 'ConnectionStrings__Postgres'
              secretRef: 'connectionstring-postgres'
            }
            {
              name: 'ConnectionStrings__Redis'
              secretRef: 'connectionstring-redis'
            }
            {
              name: 'Logging__LogLevel__Default'
              value: 'Warning'
            }
            {
              name: 'Logging__LogLevel__Microsoft.AspNetCore'
              value: 'Warning'
            }
          ]
        }
      ]
    }
  }
}

output apiUrl string = 'https://${api.properties.configuration.ingress.fqdn}'
output postgresFqdn string = postgres.properties.fullyQualifiedDomainName
