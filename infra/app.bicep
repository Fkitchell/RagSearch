import * as names from 'names.bicep'

param imageTag string = ''

var rgLocation string = resourceGroup().location

var rgIdSuffix = uniqueString(resourceGroup().id)

resource RagSearchApiManagedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2018-11-30' existing = {
  name: names.RagSearchApiManagedIdentityName(rgIdSuffix)
}

resource IngestFunctionIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2018-11-30' existing = {
  name: names.IngestManagedIdentityName(rgIdSuffix)
}

resource ContainerAppEnv 'Microsoft.App/managedEnvironments@2026-07-01' existing = {
  name: names.RagSearchContainerAppEnvName(rgIdSuffix)
}

resource RagSearchACR 'Microsoft.ContainerRegistry/registries@2025-11-01' existing = {
  name: names.RagSearchACRName(rgIdSuffix)
}

resource CosmosDBAccount 'Microsoft.DocumentDB/databaseAccounts@2026-03-15' existing = {
  name: names.CosmosDBAccountName(rgIdSuffix)
}

resource OpenAIService 'Microsoft.CognitiveServices/accounts@2025-10-01-preview' existing = {
  name: names.OpenAIServiceName(rgIdSuffix)
}

resource azOpenAiDeployment 'Microsoft.CognitiveServices/accounts/deployments@2025-10-01-preview' existing = {
  name: names.AzOpenAiDeploymentName
  parent: OpenAIService
}

resource RedisCluster 'Microsoft.Cache/redisEnterprise@2026-09-01' existing = {
  name: names.RedisClusterName(rgIdSuffix)
}

resource RagSearchStorageAccount 'Microsoft.Storage/storageAccounts@2026-09-01' existing = {
  name: names.StorageAccountName(rgIdSuffix)
}

resource RagSearchAppInsights 'Microsoft.Insights/components@2020-02-02' existing = {
  name: names.AppInsightsName(rgIdSuffix)
}

resource serviceBusNamespace 'Microsoft.ServiceBus/namespaces@2026-01-01' existing = {
  name: names.SBNamespaceName(rgIdSuffix)
}

resource ContainerApp 'Microsoft.App/containerApps@2026-07-01' = {
  name: names.ContainerAppName(rgIdSuffix)
  location: rgLocation
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${RagSearchApiManagedIdentity.id}': {}
    }
  }
  properties: {
    workloadProfileName: 'Consumption'
    managedEnvironmentId: ContainerAppEnv.id
    configuration: {
      ingress: {
        external: true
        targetPort: 8080
        exposedPort: 0
        traffic: [
          { latestRevision: true, weight: 100 }
        ]
      }
      registries: [
        {
          server: RagSearchACR.properties.loginServer
          identity: RagSearchApiManagedIdentity.id
        }
      ]
    }
    template: {
      scale: {
        cooldownPeriod: 300
        maxReplicas: 5
        minReplicas: 0
        pollingInterval: 30
        rules: [
          {
            name: 'http-scale-rule'
            http: {
              metadata: {
                concurrentRequests: '50'
              }
            }
          }
        ]
      }
      containers: [
        {
          name: 'ragsearch-container'
          image: '${RagSearchACR.properties.loginServer}/ragsearch-api:${imageTag}'
          env: [
            { name: 'AZURE_CLIENT_ID', value: RagSearchApiManagedIdentity.properties.clientId }
            { name: 'EntraId__TenantId', value: tenant().tenantId }
            { name: 'Cosmos__Endpoint', value: CosmosDBAccount.properties.documentEndpoint }
            { name: 'Cosmos__DatabaseName', value: names.CosmosDBSqlDatabaseName }
            { name: 'Cosmos__ContainerName', value: names.CosmosDBSqlContainerName }
            { name: 'OpenAI__DeploymentName', value: azOpenAiDeployment.name }
            { name: 'OpenAI__EmbeddingModelName', value: azOpenAiDeployment.properties.model.name }
            { name: 'OpenAI__Uri', value: OpenAIService.properties.endpoint }
            { name: 'RateLimit__PermitLimit', value: '50' }
            { name: 'RateLimit__QueueLimit', value: '50' }
            { name: 'Redis__HostName', value: RedisCluster.properties.hostName }
            { name: 'Redis__Port', value: '10000' }
            { name: 'ChangeFeed__Enabled', value: 'true' }
            { name: 'ChangeFeed__ProcessorName', value: 'cache-invalidation' }
            { name: 'ChangeFeed__LeaseContainerName', value: names.CosmosDBLeasesContainerName() }
          ]
          probes: [
            {
              type: 'Liveness'
              httpGet: {
                path: '/api/health'
                port: 8080
              }
              initialDelaySeconds: 7
              periodSeconds: 3
            }
            {
              type: 'Readiness'
              httpGet: {
                path: '/api/health'
                port: 8080
              }
              initialDelaySeconds: 0
              periodSeconds: 5
              failureThreshold: 3
              successThreshold: 1
              timeoutSeconds: 5
            }
            {
              failureThreshold: 3
              httpGet: {
                path: '/api/health'
                port: 8080
              }
              initialDelaySeconds: 1
              periodSeconds: 1
              successThreshold: 1
              timeoutSeconds: 3
              type: 'Startup'
            }
          ]
          resources: {
            cpu: 1
            memory: '2Gi'
          }
        }
      ]
    }
  }
}

resource IngestionFunctionPlan 'Microsoft.Web/serverfarms@2025-03-01' = {
  name: names.IngestPlanName(rgIdSuffix)
  location: rgLocation
  kind: 'functionapp'
  sku: {
    name: 'FC1'
    tier: 'FlexConsumption'
  }
  properties: {
    reserved: true
  }
}

resource IngestionFunction 'Microsoft.Web/sites@2025-03-01' = {
  name: names.IngestFunctionAppName(rgIdSuffix)
  location: rgLocation
  kind: 'functionapp,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${IngestFunctionIdentity.id}': {}
    }
  }
  properties: {
    serverFarmId: IngestionFunctionPlan.id
    httpsOnly: true
    functionAppConfig: {
      deployment: {
        storage: {
          type: 'blobContainer'
          value: '${RagSearchStorageAccount.properties.primaryEndpoints.blob}${names.IngestDeploymentContainerName(rgIdSuffix)}'
          authentication: {
            type: 'UserAssignedIdentity'
            userAssignedIdentityResourceId: IngestFunctionIdentity.id
          }
        }
      }
      scaleAndConcurrency: {
        instanceMemoryMB: 2048
        maximumInstanceCount: 5
      }
      runtime: {
        name: 'python'
        version: '3.13'
      }
    }
    siteConfig: {
      appSettings: [
        { name: 'AzureWebJobsStorage__accountName', value: RagSearchStorageAccount.name }
        { name: 'AzureWebJobsStorage__credential', value: 'managedidentity' }
        { name: 'AzureWebJobsStorage__clientId', value: IngestFunctionIdentity.properties.clientId }
        { name: 'ServiceBusConnection__fullyQualifiedNamespace', value: '${serviceBusNamespace.name}.servicebus.windows.net' }
        { name: 'ServiceBusConnection__credential', value: 'managedidentity' }
        { name: 'ServiceBusConnection__clientId', value: IngestFunctionIdentity.properties.clientId }
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: RagSearchAppInsights.properties.ConnectionString }
        { name: 'APPLICATIONINSIGHTS_AUTHENTICATION_STRING', value: 'ClientId=${IngestFunctionIdentity.properties.clientId};Authorization=AAD' }
      ]
    }
  }
}
