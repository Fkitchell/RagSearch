
@export()
var AzOpenAiDeploymentName = 'ragsearch-embedding'

@export()
var CosmosDBSqlDatabaseName = 'CosmosDB_RAG'

@export()
var CosmosDBSqlContainerName = 'VectorSearch'

@export()
func CosmosDBLeasesContainerName() string => 'leases'

@export()
var RagSearchContainerAppEnvName = 'RagSearchContainerAppEnv'

@export()
var RagSearchManagedIdentityName = 'RagSearch_MI'

@export()
func CosmosDBAccountName(suffix string) string => 'ragsearchcosmosdb${suffix}'

@export()
func OpenAIServiceName(suffix string) string => toLower('OpenAiService${suffix}')

@export()
func RagSearchACRName(suffix string) string => 'ragsearch${suffix}'

@export()
func RedisClusterName(suffix string) string => 'redis-ragsearch-${suffix}'
