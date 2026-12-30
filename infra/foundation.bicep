import * as names from 'names.bicep'

param myPrincipalId string = ''
param myPrincipalName string = ''
param unrestrictedRegion string = 'eastus2'

var location = resourceGroup().location
var rgIdSuffix = uniqueString(resourceGroup().id)

resource logAnalyticsWorkspace 'Microsoft.OperationalInsights/workspaces@2020-10-01' = {
  name: names.LogAnalyticsWorkspaceName(rgIdSuffix)
  location: location
  properties: {
    retentionInDays: 30
    sku: {
      name: 'pergb2018'
    }
  }
}

resource RagSearchACR 'Microsoft.ContainerRegistry/registries@2025-11-01' = {
  name: names.RagSearchACRName(rgIdSuffix)
  location: location
  sku: {
    name: 'Basic'
  }
  properties: {
    encryption: {
      status: 'disabled'
    }
    dataEndpointEnabled: false
    networkRuleBypassAllowedForTasks: false
    adminUserEnabled: false
    roleAssignmentMode: 'LegacyRegistryPermissions'
  }
}

resource RagSearchApiManagedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2018-11-30' = {
  name: names.RagSearchApiManagedIdentityName(rgIdSuffix)
  location: location
}

resource RagSearchIngestionManagedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2018-11-30' = {
  name: names.IngestManagedIdentityName(rgIdSuffix)
  location: location
}

resource ACRRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(RagSearchACR.id, RagSearchApiManagedIdentity.id, 'acrpull')
  scope: RagSearchACR
  properties: {
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '7f951dda-4ed3-4680-a7ca-43fe172d538d'
    )
    principalType: 'ServicePrincipal'
    principalId: RagSearchApiManagedIdentity.properties.principalId
  }
}

resource RedisApiAccess 'Microsoft.Cache/redisEnterprise/databases/accessPolicyAssignments@2026-09-01' = {
  parent: RedisDb
  name: guid(RedisDb.id, RagSearchApiManagedIdentity.id, 'default')
  properties: {
    accessPolicyName: 'default'
    user: {
      objectId: RagSearchApiManagedIdentity.properties.principalId
    }
  }
}

resource RedisDevAccess 'Microsoft.Cache/redisEnterprise/databases/accessPolicyAssignments@2026-09-01' = if (myPrincipalId != '') {
  parent: RedisDb
  name: guid(RedisDb.id, myPrincipalId, 'default')
  properties: {
    accessPolicyName: 'default'
    user: {
      objectId: myPrincipalId
    }
  }
  dependsOn: [
    RedisApiAccess
  ]
}

resource ServiceBusReceiverRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (myPrincipalId != '') {
  name: guid(serviceBusQueue.id, myPrincipalId, 'Azure Service Bus Data Receiver')
  scope: serviceBusQueue
  properties: {
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '4f6d3b9b-027b-4f4c-9142-0e5a2a2247e0'
    )
    principalType: 'User'
    principalId: myPrincipalId
  }
}

resource IngestionFuncSBReceiverRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(serviceBusQueue.id, RagSearchIngestionManagedIdentity.id, 'Azure Service Bus Data Receiver')
  scope: serviceBusQueue
  properties: {
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '4f6d3b9b-027b-4f4c-9142-0e5a2a2247e0'
    )
    principalType: 'ServicePrincipal'
    principalId: RagSearchIngestionManagedIdentity.properties.principalId
  }
}

resource RagSearchIngestionContainerRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(RagSearchStorageAccount.id, RagSearchIngestionManagedIdentity.id, 'Storage Blob Data Owner')
  scope: RagSearchStorageAccount
  properties: {
    principalId: RagSearchIngestionManagedIdentity.properties.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      'b7e6dc6d-f1e8-4753-8033-0f276bb0955b'
    )
  }
}

resource RagSearchIngestionAppInsightsRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(RagSearchAppInsights.id, RagSearchIngestionManagedIdentity.id, 'Monitoring Metrics Publisher')
  scope: RagSearchAppInsights
  properties: {
    principalType: 'ServicePrincipal'
    principalId: RagSearchIngestionManagedIdentity.properties.principalId
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '3913510d-42f4-4e42-8a64-420c390055eb'
    )
  }
}

resource ServiceBusSenderRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (myPrincipalId != '') {
  name: guid(serviceBusQueue.id, myPrincipalId, 'Azure Service Bus Data Sender')
  scope: serviceBusQueue
  properties: {
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '69a216fc-b8fb-44d8-bc22-1f3c2cd27a39'
    )
    principalType: 'User'
    principalId: myPrincipalId
  }
}

resource MyACRRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (myPrincipalId != '') {
  name: guid(RagSearchACR.id, myPrincipalId, 'owner')
  scope: RagSearchACR
  properties: {
    principalId: myPrincipalId
    principalType: 'User'
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '8e3af657-a8ff-443c-a75c-2fe8c4bcb635'
    )
  }
}

resource OpenAIServiceRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(OpenAIService.id, RagSearchApiManagedIdentity.id, 'cognitive-services-contributor')
  scope: OpenAIService
  properties: {
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd'
    )
    principalType: 'ServicePrincipal'
    principalId: RagSearchApiManagedIdentity.properties.principalId
  }
}

resource CosmosDBSQLDataContributorRoleAssignment 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2026-03-15' = {
  parent: CosmosDBAccount
  name: guid(
    RagSearchApiManagedIdentity.id,
    CosmosDBAccount.name,
    CosmosDBSqlDatabase.name,
    'Cosmos DB Built-in Data Contributor'
  )
  properties: {
    principalId: RagSearchApiManagedIdentity.properties.principalId
    roleDefinitionId: resourceId(
      'Microsoft.DocumentDB/databaseAccounts/sqlRoleDefinitions',
      CosmosDBAccount.name,
      '00000000-0000-0000-0000-000000000002'
    )
    scope: '${CosmosDBAccount.id}/dbs/${CosmosDBSqlDatabase.name}'
  }
}

resource CosmosDBSqlDataRoleAssignment 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2026-03-15' = if (myPrincipalId != '') {
  parent: CosmosDBAccount
  name: guid(myPrincipalId, CosmosDBAccount.name, CosmosDBSqlDatabase.name, 'Cosmos DB Built-in Data Contributor')
  properties: {
    principalId: myPrincipalId
    roleDefinitionId: resourceId(
      'Microsoft.DocumentDB/databaseAccounts/sqlRoleDefinitions',
      CosmosDBAccount.name,
      '00000000-0000-0000-0000-000000000002'
    )
    scope: '${CosmosDBAccount.id}/dbs/${CosmosDBSqlDatabase.name}'
  }
}

resource ContainerAppEnv 'Microsoft.App/managedEnvironments@2026-07-01' = {
  name: names.RagSearchContainerAppEnvName(rgIdSuffix)
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logAnalyticsWorkspace.properties.customerId
        sharedKey: logAnalyticsWorkspace.listKeys().primarySharedKey
      }
    }
    environmentMode: 'WorkloadProfiles'
    peerAuthentication: {
      mtls: {
        enabled: false
      }
    }
    peerTrafficConfiguration: { encryption: { enabled: false } }
    publicNetworkAccess: 'Enabled'
    workloadProfiles: [
      {
        name: 'Consumption'
        workloadProfileType: 'Consumption'
      }
    ]
  }
}

var accountName = names.OpenAIServiceName(rgIdSuffix)

resource OpenAIService 'Microsoft.CognitiveServices/accounts@2026-11-01' = {
  name: accountName
  location: location
  kind: 'OpenAI'
  properties: {
    customSubDomainName: accountName
    disableLocalAuth: true
    publicNetworkAccess: 'Enabled'
  }
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${RagSearchApiManagedIdentity.id}': {}
    }
  }
  sku: {
    name: 'S0'
  }
}

resource AzOpenAiDeployment 'Microsoft.CognitiveServices/accounts/deployments@2025-10-01-preview' = {
  parent: OpenAIService
  name: names.AzOpenAiDeploymentName
  properties: {
    model: {
      name: 'text-embedding-3-small'
      format: 'OpenAI'
      version: '1'
    }
  }
  sku: {
    name: 'standard'
    capacity: 80
  }
}

resource CosmosDBAccount 'Microsoft.DocumentDB/databaseAccounts@2026-03-15' = {
  name: names.CosmosDBAccountName(rgIdSuffix)
  location: unrestrictedRegion
  kind: 'GlobalDocumentDB'
  properties: {
    databaseAccountOfferType: 'Standard'
    disableLocalAuth: true
    enableAutomaticFailover: false
    locations: [
      {
        locationName: unrestrictedRegion
        failoverPriority: 0
        isZoneRedundant: false
      }
    ]
    capabilities: [
      {
        name: 'EnableNoSQLVectorSearch'
      }
      {
        name: 'EnableServerless'
      }
    ]
  }
}

resource CosmosDBSqlDatabase 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2026-03-15' = {
  parent: CosmosDBAccount
  name: names.CosmosDBSqlDatabaseName
  properties: {
    resource: {
      id: 'CosmosDB_RAG'
    }
  }
}

resource CosmosDBLeasesContainer 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2026-03-15' = {
  parent: CosmosDBSqlDatabase
  name: names.CosmosDBLeasesContainerName()
  properties: {
    resource: {
      id: 'leases'
      partitionKey: {
        paths: ['/id']
        kind: 'Hash'
        version: 2
      }
    }
  }
}

resource CosmosDBSqlContainer 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2026-03-15' = {
  parent: CosmosDBSqlDatabase
  name: names.CosmosDBSqlContainerName
  properties: {
    resource: {
      id: 'VectorSearch'
      partitionKey: {
        paths: ['/documentId']
        kind: 'Hash'
        version: 2
      }
      vectorEmbeddingPolicy: {
        vectorEmbeddings: [
          {
            path: '/embedding'
            dataType: 'float32'
            distanceFunction: 'cosine'
            dimensions: 1536
          }
        ]
      }
      indexingPolicy: {
        includedPaths: [{ path: '/*' }]
        excludedPaths: [{ path: '/"_etag"/?' }, { path: '/embedding/*' }]
        vectorIndexes: [{ path: '/embedding', type: 'quantizedFlat' }]
      }
    }
  }
}

resource RedisCluster 'Microsoft.Cache/redisEnterprise@2026-09-01' = {
  name: names.RedisClusterName(rgIdSuffix)
  location: location
  sku: {
    name: 'Balanced_B0'
  }
  properties: {
    highAvailability: 'Disabled'
    publicNetworkAccess: 'Enabled'
    minimumTlsVersion: '1.2'
  }
}

resource RedisDb 'Microsoft.Cache/redisEnterprise/databases@2026-09-01' = {
  name: 'default'
  parent: RedisCluster
  properties: {
    accessKeysAuthentication: 'Disabled'
    clientProtocol: 'Encrypted'
    clusteringPolicy: 'OSSCluster'
    evictionPolicy: 'AllKeysLRU'
    port: 10000
  }
}

resource PostgresServer 'Microsoft.DBforPostgreSQL/flexibleServers@2026-10-01' = {
  name: names.PostgresServerName(rgIdSuffix)
  location: unrestrictedRegion
  sku: {
    name: 'Standard_B1ms'
    tier: 'Burstable'
  }
  properties: {
    version: '15'
    storage: {
      storageSizeGB: 32
    }
    highAvailability: {
      mode: 'Disabled'
    }
    authConfig: {
      activeDirectoryAuth: 'Enabled'
      passwordAuth: 'Disabled'
      tenantId: tenant().tenantId
    }
  }
}

resource PostgresAdmin 'Microsoft.DBforPostgreSQL/flexibleServers/administrators@2026-10-01' = if (myPrincipalId != '') {
  parent: PostgresServer
  name: myPrincipalId
  properties: {
    tenantId: tenant().tenantId
    principalType: 'User'
    principalName: myPrincipalName
  }
  dependsOn: [allowVector]
}

resource allowVector 'Microsoft.DBforPostgreSQL/flexibleServers/configurations@2026-10-01' = {
  parent: PostgresServer
  name: 'azure.extensions'
  properties: {
    source: 'user-override'
    value: 'VECTOR'
  }
}

resource serviceBusNamespace 'Microsoft.ServiceBus/namespaces@2026-01-01' = {
  name: names.SBNamespaceName(rgIdSuffix)
  location: location
  sku: {
    name: 'Basic'
    tier: 'Basic'
  }
}

resource serviceBusQueue 'Microsoft.ServiceBus/namespaces/queues@2026-01-01' = {
  name: names.SBQueueName
  parent: serviceBusNamespace
  properties: {
    maxDeliveryCount: 3
  }
}

resource RagSearchStorageAccount 'Microsoft.Storage/storageAccounts@2026-09-01' = {
  name: names.StorageAccountName(rgIdSuffix)
  location: location
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
  }
}

resource RagSearchBlobService 'Microsoft.Storage/storageAccounts/blobServices@2026-09-01' = {
  name: 'default'
  parent: RagSearchStorageAccount
}

resource IngestDeploymentContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2026-09-01' = {
  name: names.IngestDeploymentContainerName(rgIdSuffix)
  parent: RagSearchBlobService
}

resource RagSearchAppInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: names.AppInsightsName(rgIdSuffix)
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalyticsWorkspace.id
    DisableLocalAuth: true
  }
}
