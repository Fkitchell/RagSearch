@export()
var AzOpenAiDeploymentName = 'ragsearch-embedding'

@export()
var CosmosDBSqlDatabaseName = 'CosmosDB_RAG'

@export()
var CosmosDBSqlContainerName = 'VectorSearch'

@export()
var SBQueueName = 'sbq-ingestion'

@export()
func CosmosDBLeasesContainerName() string => 'leases'

@export()
func RagSearchContainerAppEnvName(suffix string) string => 'cae-ragsearch-${suffix}'

@export()
func RagSearchApiManagedIdentityName(suffix string) string => 'id-api-ragsearch-${suffix}'

@export()
func CosmosDBAccountName(suffix string) string => 'cosmos-ragsearch-${suffix}'

@export()
func OpenAIServiceName(suffix string) string => toLower('oai-ragsearch-${suffix}')

@export()
func RagSearchACRName(suffix string) string => 'crragsearch${suffix}'

@export()
func RedisClusterName(suffix string) string => 'amr-ragsearch-${suffix}'

@export()
func PostgresServerName(suffix string) string => 'psql-ragsearch-${suffix}'

@export()
func SBNamespaceName(suffix string) string => 'sbns-ragsearch-${suffix}'

@export()
func LogAnalyticsWorkspaceName(suffix string) string => 'log-ragsearch-${suffix}'

@export()
func ContainerAppName(suffix string) string => 'ca-api-ragsearch-${suffix}'

@export()
func IngestManagedIdentityName(suffix string) string => 'id-ingest-ragsearch-${suffix}'

@export()
func IngestFunctionAppName(suffix string) string => 'func-ingest-ragsearch-${suffix}'

@export()
func IngestPlanName(suffix string) string => 'asp-ingest-ragsearch-${suffix}'

@export()
func AppInsightsName(suffix string) string => 'appi-ragsearch-${suffix}'

@export()
func StorageAccountName(suffix string) string => 'st${suffix}'

@export()
func RagSearchContainerName(suffix string) string => 'app-package-ingest-${suffix}'
