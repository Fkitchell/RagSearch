@export()
var AzOpenAiDeploymentName = 'ragsearch-embedding'

@export()
var CosmosDBSqlDatabaseName = 'CosmosDB_RAG'

@export()
var CosmosDBSqlContainerName = 'VectorSearch'

@export()
func CosmosDBLeasesContainerName() string => 'leases'

@export()
func RagSearchContainerAppEnvName(suffix string) string => 'cae-ragsearch-${suffix}'

@export()
func RagSearchManagedIdentityName(suffix string) string => 'id-ragsearch-${suffix}'

@export()
func CosmosDBAccountName(suffix string) string => 'cosmos-ragsearch-${suffix}'

@export()
func OpenAIServiceName(suffix string) string => toLower('oai-ragsearch-${suffix}')

@export()
func RagSearchACRName(suffix string) string => 'cr-ragsearch${suffix}'

@export()
func RedisClusterName(suffix string) string => 'amr-ragsearch-${suffix}'

@export()
func PostgresServerName(suffix string) string => 'psql-ragsearch-${suffix}'
