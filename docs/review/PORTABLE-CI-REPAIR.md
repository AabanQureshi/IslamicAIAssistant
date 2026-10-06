# Portable CI repair

The audit's first host-safety PR exposed three pre-existing failures in the engine tests.
Two expected Quran source labels to remain in topical search keywords despite the existing
domain stop-word filter. The third expected broad retrieval to omit all source text, despite
the existing StructuredStrategy deliberately including ten full source records.

The tests now verify meaningful topic retention/deduplication, a bounded ten-record evidence
set, and correspondence between rendered evidence and UsedContents. Production behavior
is unchanged by this slice.

Ubuntu CI builds AppHost (and its API/portal references) plus SliceFactory directly instead
of restoring mobile platform projects. App database integration tests are marked explicitly
and excluded from the portable suite; they are not represented as passing tests. Disposable
database coverage and platform-specific MAUI build jobs remain separate backlog tasks.

This feature excludes the user's uncommitted agent migration. Local verification: all 42
engine unit tests and 33 portable app tests passed, and SliceFactory built successfully.
The portal browser runtime assets were restored with approved network access. Dependency
advisories and existing compiler warnings remain outside this slice.
