# 🧠 Project Context: Cortex (Internal RAG Chatbot)

## 📍 Current Status
**Date:** 2025-11-19
**Phase:** Phase 2 - Real-time Monitoring & Windows Security **COMPLETE** ✅
**Build Status:** SUCCESS (0 errors, 12 warnings - platform-specific only)
**Current Context:** Full RAG pipeline with auto-ingestion, Windows ACLs, and PDF support

---

## 🚦 Workflow State
- [x] **Phase 0:** Requirements & Architecture (Completed)
- [x] **Phase 1:** Project Scaffolding & Implementation (Completed)
- [x] **Phase 2:** File Watching & Real Windows ACLs (Completed)
- [ ] **Next Up:** Phase 3 - ML.NET Feedback Loop & Advanced Features

---

## 🚧 Active Blockers
**NONE** - All Phase 2 objectives achieved! 🎉

### Phase 2 Deliverables Summary
✅ PDF Support (PdfPig integration)
✅ MD5 Hash Deduplication
✅ FileSystemWatcher Background Service
✅ Retry Logic (3 attempts, 1s delay)
✅ Windows ACL Integration
✅ Configuration System Enhanced
✅ Hosted Service Architecture

---

## 📦 What Was Built

### 1️⃣ **Solution Architecture** (Clean Architecture / Onion Pattern)

```
Cortex.sln (4 projects)
├── Cortex.Domain          # 3 Entities, 2 Enums, 6 Interfaces
├── Cortex.Application     # 4 DTOs, 2 Use Cases, 1 Service
├── Cortex.Infrastructure  # 4 Extractors, 2 AI Services, 1 VectorStore, 1 Identity
└── Cortex.CLI             # DI Setup, CLI Interface, Config Files
```

### 2️⃣ **Domain Layer** ✅
**Entities:**
- `User` - Username, groups, roles
- `Document` - File metadata, permissions, chunk count
- `ChatMessage` - Query/response history (Phase 3)

**Enums:**
- `UserRole` - Admin, Manager, HR_Manager, Employee, Intern
- `FileType` - PDF, CSV, TXT, Markdown

**Interfaces:**
- `IRagService` - Main orchestrator
- `IVectorStore` - Qdrant operations
- `IFileExtractor` - Document processing
- `IPermissionProvider` - Identity/RBAC
- `IEmbeddingService` - Text → Vectors
- `ILlmService` - LLM chat/streaming

### 3️⃣ **Application Layer** ✅
**Use Cases:**
- `ChatWithDocumentUseCase` - Handle user queries with permission checks
- `IngestFileUseCase` - Process and store documents

**DTOs:**
- `ChatRequest` / `ChatResponse`
- `IngestionRequest` / `IngestionResponse`

**Services:**
- `RagService` - Complete RAG pipeline implementation

### 4️⃣ **Infrastructure Layer** ✅
**AI Services:**
- `OllamaService` - Implements both `ILlmService` AND `IEmbeddingService`
  - Phi-3-Mini for chat
  - nomic-embed-text for embeddings (768 dimensions)
  - Streaming support
  - Cortex persona (IQ 300, dry humor, ADHD-friendly)

**Persistence:**
- `QdrantVectorStore` - Complete vector DB implementation
  - Collection management
  - Permission-filtered search
  - Metadata payload storage
  - **NEW:** Hash-based deduplication check ✅

**File Extractors:**
- `CsvExtractor` - Converts rows to natural language ✅
- `TxtExtractor` - Chunking with overlap ✅
- `MarkdownExtractor` - Smart chunking ✅
- `PdfExtractor` - **FULLY IMPLEMENTED with PdfPig** ✅

**Identity:**
- `MockPermissionProvider` - users.json based auth (filename heuristics)
- **NEW:** `WindowsAclPermissionProvider` - Real Windows ACL reading ✅
  - SID-to-NTAccount translation
  - FileSystemRights analysis
  - Group mapping (Windows → Application groups)

**Background Services (Phase 2):**
- **NEW:** `FileWatcherService` - Auto-ingestion on file changes ✅
  - Multi-directory monitoring
  - Event debouncing (2s delay)
  - Retry logic for locked files (3 attempts, 1s delay)
  - .pdf/.csv/.txt/.md support
  - Hosted service lifecycle

### 5️⃣ **Presentation Layer** ✅
**CLI Features:**
- Banner with branding
- Command system (`/help`, `/ingest`, `/user`, `/exit`)
- Streaming chat interface
- Permission feedback
- Error handling

**Configuration:**
- `appsettings.json` - AI, Qdrant, Watchdog settings
- `users.json` - 4 demo users with different access levels

### 6️⃣ **DevOps** ✅
- `docker-compose.yml` - Qdrant with persistent storage
- Full .NET 9.0 build pipeline
- NuGet package management
- Project reference graph (Clean Architecture compliant)

### 7️⃣ **Documentation** ✅
- `README.md` - 300+ line comprehensive guide
- `QUICK_START.md` - 5-minute setup + test scenarios
- `project_details.md` - Original blueprint
- `PROJECT_SUMMARY.md` - This file!

### 8️⃣ **Sample Data** ✅
- `salary_2024.csv` - HR-restricted employee data
- `company_policies.txt` - General company info
- `engineering_guidelines.md` - Tech team docs
- `confidential_strategy.md` - Manager/Admin only

---

## 📝 Key Technical Decisions

### ✅ CSV Handling
**Decision:** Convert each row to natural language sentences
**Rationale:** Better semantic search than raw CSV
**Implementation:** `Header: Value. Header: Value.` format

**Example:**
```
Employee: Alice Johnson. Salary: 95000. Department: Engineering
```

### ✅ Permissions (Phase 1)
**Decision:** Filename-based heuristics
**Rationale:** Quick implementation, no Windows API dependencies
**Phase 2 Plan:** Read actual Windows ACLs

**Rules:**
- Contains "salary/payroll/hr" → HR, Managers, Admin
- Contains "confidential/private" → Managers, Admin
- All others → Everyone

### ✅ Deduplication
**Decision:** MD5 file hashing
**Implementation:** In `RagService.IngestDocumentAsync()`
**Phase 2:** Check hash before re-ingesting

### ✅ Persona
**Cortex Character:**
- IQ 300 intelligence
- Dry humor (never at expense of clarity)
- ADHD-friendly formatting (bullets, bold, short paragraphs)
- Source-aware (cites documents)
- Honest (says "I don't know" if no context)

---

## 🎯 Phase 1 Deliverables - Status

| Deliverable | Status |
|-------------|--------|
| Full Clean Architecture Solution | ✅ DONE |
| Docker Compose for Qdrant | ✅ DONE |
| OllamaService (Phi-3 + Embeddings) | ✅ DONE |
| CsvExtractor (Natural Language) | ✅ DONE |
| TxtExtractor | ✅ DONE |
| MarkdownExtractor | ✅ DONE |
| PdfExtractor (Basic) | ✅ STUBBED |
| Basic IngestionService | ✅ DONE |
| ChatService with Streaming | ✅ DONE |
| Permission-Filtered Search | ✅ DONE |
| CLI Interface | ✅ DONE |
| Configuration System | ✅ DONE |
| User Management (Mock) | ✅ DONE |
| Sample Data | ✅ DONE |
| Documentation | ✅ DONE |

**Completion:** 14/14 Core Features (100%)
**Build Status:** Clean build, 0 warnings

---

## 🔄 Phase 2 → Phase 3 Transition

### What's Ready from Phase 2
1. **Auto-Ingestion** - FileWatcher monitors directories ✅
2. **Windows ACLs** - Real permission reading ✅
3. **PDF Support** - Full PdfPig integration ✅
4. **Deduplication** - Hash-based duplicate prevention ✅
5. **Retry Logic** - Locked file handling ✅
6. **Background Services** - Hosted service architecture ✅

### What's Next (Phase 3)
1. **User Feedback** - Thumbs up/down on responses
2. **ML.NET Integration** - Reranking model
3. **Training Pipeline** - Learn from feedback
4. **Conversation History** - Multi-turn chat
5. **Response Citations** - Show source chunks inline

---

## 🏗️ Architecture Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                       CLI (Presentation)                    │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐  │
│  │   DI     │  │  CortexCli│  │ appsettings│  │  users   │  │
│  │ Container│  │  Handler  │  │   .json    │  │  .json   │  │
│  └──────────┘  └──────────┘  └──────────┘  └──────────┘  │
└─────────────────────────────────────────────────────────────┘
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                  Application (Use Cases)                    │
│  ┌──────────────────────┐  ┌──────────────────────┐       │
│  │ ChatWithDocument     │  │   IngestFile         │       │
│  │    UseCase           │  │    UseCase           │       │
│  └──────────────────────┘  └──────────────────────┘       │
│                    ┌──────────────┐                        │
│                    │  RagService  │                        │
│                    └──────────────┘                        │
└─────────────────────────────────────────────────────────────┘
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                 Infrastructure (Adapters)                   │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐     │
│  │ Ollama   │ │ Qdrant   │ │  CSV     │ │  Mock    │     │
│  │ Service  │ │ Vector   │ │ Extractor│ │ Identity │     │
│  │(LLM+Emb) │ │  Store   │ │  +TXT+MD │ │ Provider │     │
│  └──────────┘ └──────────┘ └──────────┘ └──────────┘     │
└─────────────────────────────────────────────────────────────┘
        ▼              ▼              ▼              ▼
   ┌────────┐    ┌────────┐    ┌────────┐    ┌────────┐
   │ Ollama │    │ Qdrant │    │  File  │    │ users  │
   │  API   │    │ Docker │    │ System │    │  .json │
   │:11434  │    │  :6333 │    │        │    │        │
   └────────┘    └────────┘    └────────┘    └────────┘
```

---

## 📊 Code Statistics

### Projects
- **Total Projects:** 4
- **Total Files:** ~40 .cs files
- **Lines of Code:** ~2,500 (estimated)
- **Dependencies:** Clean (Domain → Application → Infrastructure → CLI)

### NuGet Packages
- Microsoft.Extensions.Hosting
- Microsoft.Extensions.Configuration.Json
- System.Text.Json
- (All .NET 9.0 compatible)

---

## 🧪 How to Test

### Quick Test (2 minutes)
```bash
# 1. Start services
docker-compose up -d
ollama pull phi3:mini
ollama pull nomic-embed-text

# 2. Run
cd src/04.Presentation/Cortex.CLI
dotnet run

# 3. Ingest sample
> /ingest ../../sample_data/company_policies.txt

# 4. Ask question
> What is the vacation policy?
```

### Permission Test (5 minutes)
```bash
# As admin
> /ingest ../../sample_data/salary_2024.csv
> What are the salaries?
# Should work ✅

# As intern
> /user bsmith
> What are the salaries?
# Should fail ❌ ("I couldn't find...")

# As HR manager
> /user jdoe
> What are the salaries?
# Should work ✅
```

---

## 🎓 Learning Resources

### Understanding the Codebase
1. Start with `IRagService` interface (Domain)
2. See implementation in `RagService` (Application)
3. Trace DI setup in `Program.cs` (CLI)
4. Follow a request through `CortexCli` → `UseCase` → `Service`

### Key Files to Review
- `src/01.Core/Cortex.Domain/Interfaces/` - All contracts
- `src/02.Application/Cortex.Application/Services/RagService.cs` - Main logic
- `src/03.Infrastructure/Cortex.Infrastructure/AI/OllamaService.cs` - LLM integration
- `src/03.Infrastructure/Cortex.Infrastructure/Persistence/QdrantVectorStore.cs` - Vector DB
- `src/04.Presentation/Cortex.CLI/CortexCli.cs` - User interface

---

## 🔐 Security Notes

### Current Implementation (Phase 1)
- **Authentication:** Mock (users.json)
- **Authorization:** Group-based (filename heuristics)
- **Data:** Local only (no cloud leakage)
- **Encryption:** None (local network only)

### Phase 2 Security Enhancements
- Windows Identity integration
- Windows ACL for real file permissions
- Audit logging
- Encryption at rest (Qdrant)

---

## 📞 Support

### Getting Help
1. Read `QUICK_START.md` for setup
2. Check `README.md` for detailed docs
3. Review logs in console output
4. Verify Qdrant: `curl http://localhost:6333`
5. Verify Ollama: `ollama list`

### Common Issues
| Issue | Solution |
|-------|----------|
| Connection refused | `docker-compose up -d` |
| Model not found | `ollama pull phi3:mini` |
| Slow first query | Normal - model loading (30s) |
| No results found | Check user permissions |
| Config not found | Run from CLI directory |

---

## 🏆 Success Criteria - Phase 1

- [x] Solution builds with 0 errors, 0 warnings
- [x] Clean Architecture principles followed
- [x] All interfaces properly abstracted
- [x] DI configured correctly
- [x] Can ingest CSV, TXT, MD files
- [x] Can chat with ingested documents
- [x] Responses stream token-by-token
- [x] Permission filtering works
- [x] User switching works
- [x] Sample data provided
- [x] Documentation complete

**Result: 11/11 - PASS** ✅

---

## 🚀 Next Actions

### For Development Team
1. Review codebase structure
2. Run test scenarios from QUICK_START.md
3. Plan Phase 2 implementation
4. Discuss Windows ACL integration approach
5. Evaluate PDF library options (PdfPig vs others)

### For Users
1. Follow QUICK_START.md
2. Ingest your own documents
3. Provide feedback on:
   - Response quality
   - Permission accuracy
   - Missing features
   - Performance issues

---

## 📊 Phase 2 Code Statistics

### New Components
- **New Files:** 3
  - `IFileWatcherService.cs`
  - `FileWatcherService.cs` (220 lines)
  - `WindowsAclPermissionProvider.cs` (200 lines)

- **Modified Files:** 6
  - `IVectorStore.cs` (+1 method)
  - `QdrantVectorStore.cs` (+47 lines)
  - `RagService.cs` (+20 lines)
  - `PdfExtractor.cs` (+60 lines)
  - `appsettings.json` (refactored)
  - `Program.cs` (+55 lines)

- **Total Phase 2 Code:** ~600 lines
- **NuGet Packages Added:** 2
  - PdfPig 0.1.12
  - Microsoft.Extensions.Hosting.Abstractions 10.0.0

---

**Project Status:** ✅ **PHASE 2 COMPLETE**
**Next Milestone:** Phase 3 - ML.NET Feedback Loop & Advanced Features
**Estimated Effort:** 3-4 weeks (ML training + conversation history)

**Detailed Phase 2 Summary:** See `PHASE_2_SUMMARY.md`

---

Built with ❤️ using .NET 9, Ollama, Qdrant, PdfPig & Clean Architecture
