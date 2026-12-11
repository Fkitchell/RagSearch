import uuid
from datetime import datetime, timezone
from seedlib.cosmos_client import CosmosDocsClient
from seedlib.azure_openai_client import AzureOpenAIClient
from seedlib.chunking import load_docs, chunk_text, DOCS_DIR

openai_client = AzureOpenAIClient()
cosmos = CosmosDocsClient()

docs = load_docs()
if not docs:
    raise SystemExit(f"No .txt files found in {DOCS_DIR}")
total_chunks = 0
for doc_name, text in docs:
    chunks = chunk_text(text, 500, 100)
    vectors = openai_client.embed(chunks)
    uploaded_at = datetime.now(timezone.utc).isoformat()
    guid = str(uuid.uuid5(uuid.NAMESPACE_URL, doc_name))
    doc_cost, total_cost = 0.0, 0.0
    for i, (chunk, vector) in enumerate(zip(chunks, vectors, strict=True)):
        charge = cosmos.upsert(
            {
                "id": f"{guid}:{i}",
                "documentId": guid,
                "chunkIndex": i,
                "title": doc_name.replace("-", " "),
                "author": "Aesop",
                "fileType": "txt",
                "content": chunk,
                "embedding": vector,
                "embeddingModel": openai_client.embedding_model_name,
                "version": 2,
                "activeVersion": 2,
                "uploadedAt": uploaded_at,
            }
        )
        doc_cost += charge
        total_cost += charge
        total_chunks += 1
    print(
        f"{doc_name}: upserted {len(chunks)} chunks, {doc_cost:.2f} RU, avg: {doc_cost/len(chunks):.2f} RU/chunk"
    )
    doc_cost = 0.0
print(
    f"TOTAL: {total_chunks} chunks, {total_cost:.2f} RU, avg: {total_cost/total_chunks:.2f} RU/chunk"
)
