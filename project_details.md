🏛️ Project Cortex: Master Technical Blueprint
The project's name is RAG_ChatBOT
1. Executive Summary

Cortex is an enterprise-grade, internal RAG chatbot built on .NET 8 using Clean Architecture principles. It provides secure, role-aware access to proprietary data (PDF, CSV, TXT, MD) via a local LLM (Phi-3-Mini).

Core Constraint: Zero Data Leakage. All processing is local.

Security Model: "Identity-First Retrieval." Data is indexed with ACLs; retrieval is strictly filtered by the user's derived roles.

Architecture: Monolithic Application with strict separation of concerns (Domain 
→
→
 Application 
→
→
 Infrastructure 
→
→
 Presentation).

2. The Physical Architecture (Enterprise Standard)

We will use Clean Architecture (Onion Architecture). Dependencies flow inward.

code
Text
download
content_copy
expand_less
Cortex.sln
│
├── 01. Core (The "Domain")
│   ├── Cortex.Domain
│   │   ├── Entities           <-- (User, Document, ChatMessage)
│   │   ├── Enums              <-- (UserRole, FileType)
│   │   └── Interfaces         <-- (IRagService, IFileWatcher, IPermissionProvider)
│   │
├── 02. Application (The "Business Logic")
│   ├── Cortex.Application
│   │   ├── UseCases           <-- (ChatWithDocument, IngestFile, RankResults)
│   │   ├── DTOs               <-- (ChatRequest, ChatResponse)
│   │   └── Services           <-- (Orchestrator logic)
│   │
├── 03. Infrastructure (The "Plumbing")
│   ├── Cortex.Infrastructure
│   │   ├── Persistence        <-- (Qdrant Implementation)
│   │   ├── AI                 <-- (Ollama / Semantic Kernel Setup)
│   │   ├── FileSystem         <-- (PdfPig, CsvHelper, Watchdog)
│   │   └── Identity           <-- (MockEntraID / WindowsIdentity)
│   │
├── 04. Presentation (The "Entry Point")
│   ├── Cortex.CLI
│   │   ├── Program.cs         <-- (DI Container, Host Builder)
│   │   ├── Workers            <-- (BackgroundService for Watchdog)
│   │   └── appsettings.json   <-- (Config, Prompts, User Registry)
│   │
└── docker-compose.yml         <-- (Qdrant Service)
3. Technical Specifications
A. The Data Strategy

CSV Handling (Key-Value Pairs):

Logic: Iterate rows. For each non-null cell, format as Header: Value.

Chunking: 1 Row = 1 Chunk. This ensures "Sales for Jan" stays together.

File Locking & Temp Files:

Filter: Ignore files starting with ~$, .tmp, or .log.

Retry Policy: If a file is locked (IOException), wait 1 second, retry up to 3 times.

Permissions (The "Identity-First" Logic):

Ingestion: Watchdog reads the file's "Allowed Groups" (Simulated via config for Phase 1, Windows ACLs for Phase 2).

Storage: Qdrant Payload field allowed_groups: ["HR", "Managers"].

Retrieval: User connects 
→
→
 System looks up User Roles 
→
→
 Search Query includes Filter: allowed_groups INTERSECT user_roles.

B. The AI Engine

Model: Phi-3-Mini-4k-Instruct (via Ollama).

Orchestrator: Microsoft Semantic Kernel.

Persona (System Prompt):

Directives: IQ 300, Dry Humor, ADHD Formatting (Bullets, Bold).

Temperature: 0.4.

Top_P: 0.9.

4. The Workflow (Data Flow)
Loop A: The Watchdog (Background Service)

Event: FileSystemWatcher detects Changed on salary.csv.

Debounce: Wait 500ms.

Check: Is file locked? Is file temp?

Hash: Calculate MD5. If matches DB, skip.

Extract: CsvExtractor converts rows to text.

Identify: Get Access Groups for salary.csv (e.g., "HR").

Embed & Store: Save vectors to Qdrant with payload {"groups": ["HR"]}.

Loop B: The Chat (Main Thread)

Login: User runs app. System detects User: jdoe.

Hydrate: System loads jdoe profile: Role: HR_Manager.

Input: User asks "What are the salary trends?"

Search: Embed query. Search Qdrant with filter groups MUST match "HR_Manager".

Rerank: (Phase 3) ML.NET scores the results.

Generate: LLM receives context + prompt.

Output: Stream response to CLI.

5. Phased Development Roadmap
Phase 1: The Foundation (Skeleton & Ingestion)

Objective: A working CLI that ingests files and answers questions based on a hardcoded "Admin" user.

Deliverables:

Full Clean Architecture Solution structure.

Docker Compose for Qdrant.

OllamaService connected to Phi-3.

CsvExtractor and PdfExtractor logic.

Basic IngestionService (Manual trigger).

Phase 2: The Watchdog & Security

Objective: Real-time monitoring and Role-Based Access.

Deliverables:

WatchdogWorker (Background Service).

IdentityService (Simulating Entra ID via users.json).

Qdrant Payload Filtering logic.

Phase 3: The Feedback Loop

Objective: ML.NET integration.

Deliverables:

User Feedback mechanism (Thumbs up/down).

ML.NET Ranking Model training pipeline.

6. Configuration & Mock Data (Phase 1)

users.json (Simulating Entra ID):

code
JSON
download
content_copy
expand_less
[
  { "Username": "jdoe", "Title": "HR Manager", "Groups": ["HR", "Employees"] },
  { "Username": "bsmith", "Title": "Intern", "Groups": ["Employees"] }
]

appsettings.json:

code
JSON
download
content_copy
expand_less
{
  "AI": {
    "ModelId": "phi3:mini",
    "Endpoint": "http://localhost:11434",
    "Temperature": 0.4
  },
  "Qdrant": {
    "Endpoint": "http://localhost:6333",
    "CollectionName": "cortex_memory"
  },
  "Watchdog": {
    "TargetFolder": "C:\\CortexData",
    "SupportedExtensions": [".pdf", ".csv", ".txt", ".md"]
  }
}
🔄 Context Switching File

This is the file you will use to track me.

code
Markdown
download
content_copy
expand_less
# 🧠 Project Context: Cortex (Enterprise RAG)

## 📍 Current Status
**Date:** 2025-11-18
**Phase:** Phase 1 - Architecture Setup
**Current Context:** Blueprint approved. Moving to Physical Implementation.

## 🚦 Workflow State
*   [x] **Phase 0:** Requirements & Blueprint (Completed).
*   [ ] **Working on:** Phase 1 - Solution Scaffolding (Clean Architecture).
*   [ ] **Next Up:** Docker Setup & Core Domain Interfaces.

## 📝 Technical Specs
*   **Architecture:** Clean Architecture (Domain, App, Infra, Presentation).
*   **Auth:** Auto-extraction via `users.json` (Mock Entra ID).
*   **CSV:** Key-Value pair extraction per row.
*   **Model:** Phi-3-Mini (Local).

## 🔗 Key Decisions
*   **One App:** Watchdog runs as a BackgroundService within the CLI app.
*   **Security:** Strict Payload Filtering based on User Groups.

This is it. The plan is locked. The architecture is enterprise-grade. The logic handles your CSVs and Security requirements specifically.