# pgvector HNSW index for the `embedding` table

Semantic search (`RetirevalService`) and the estimate probe
(`CountWithinThresholdAsync`) order by cosine distance. Without an index this is a
full sequential scan across the ~100K-row corpus.

Mirrored in `IslamCopilot.Core/Data/IslamicDbContext.cs` (`OnModelCreating`,
`ix_embedding_hnsw`) so EF migrations keep it in sync.

## Raw SQL

```sql
CREATE INDEX IF NOT EXISTS ix_embedding_hnsw
    ON embedding USING hnsw (vector vector_cosine_ops);
```

Run once against the `IslamicChatBot` database:

```bash
docker exec -it IslamicChatBot-pgvector psql -U bidengine -d IslamicChatBot -c \
  "CREATE INDEX IF NOT EXISTS ix_embedding_hnsw ON embedding USING hnsw (vector vector_cosine_ops);"
```

Verify with `EXPLAIN` that semantic queries use an index scan instead of a seq scan.
