# CLAUDE.md - Smart Islamic Chat Bot

## Project Overview
- .NET 10 console application for Islamic knowledge retrieval and Q&A
- Uses OpenAI embeddings + pgvector for semantic search across Quran and Hadith
- PostgreSQL database with Entity Framework Core
- Microsoft.Extensions.AI for LLM integration

## Architecture
- **ChatClients/** — AI, Chat, Embedding, QueryUnderstanding clients
- **Ingestion/** — IngestionService for embedding and storing data
- **Retrieval/** — RetrievalService + RerankerService for fetching relevant content
- **Planner/** — Query planner that orchestrates retrieval
- **Builder/** — ContextBuilder for assembling LLM context
- **Data/** — IslamicDbContext + Repository
- **Models/** — Entities, DTOs, Enums

## Rules
- Always run `/graphify update` at the end of any session where code was modified
- This keeps the knowledge graph in sync with the codebase
