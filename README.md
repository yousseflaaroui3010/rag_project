# 🧠 Cortex - Enterprise RAG Chatbot

**An IQ 300 internal knowledge assistant powered by Phi-3 & Qdrant**

Cortex is an enterprise-grade Retrieval Augmented Generation (RAG) chatbot built with .NET 9, Clean Architecture, and local-first AI. Zero data leakage. All processing happens locally.

## 🎯 Features

- **🔐 Identity-First Retrieval**: Role-based access control (RBAC) with group-level permissions
- **📄 Multi-Format Support**: PDF, CSV, TXT, Markdown
- **🤖 Local LLM**: Phi-3-Mini via Ollama (no cloud dependencies)
- **🗂️ Vector Storage**: Qdrant for semantic search
- **🏗️ Clean Architecture**: Strict separation of concerns (Domain → Application → Infrastructure → Presentation)
- **⚡ Real-time Streaming**: Token-by-token LLM response streaming
- **🎨 ADHD-Friendly**: Bold formatting, bullets, concise responses

## 📐 Architecture

```
Cortex.sln
├── 01. Core (Domain Layer)
│   └── Cortex.Domain          # Entities, Enums, Interfaces
├── 02. Application
│   └── Cortex.Application     # Use Cases, DTOs, Services
├── 03. Infrastructure
│   └── Cortex.Infrastructure  # Qdrant, Ollama, File Extractors, Identity
└── 04. Presentation
    └── Cortex.CLI             # Console Interface
```

## 🚀 Quick Start

### Prerequisites

1. **.NET 9 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/9.0)
2. **Docker Desktop** - [Download](https://www.docker.com/products/docker-desktop)
3. **Ollama** - [Download](https://ollama.ai)

### Step 1: Install Ollama Models

```bash
# Install Phi-3 Mini (4GB)
ollama pull phi3:mini

# Install embedding model (274MB)
ollama pull nomic-embed-text

# Verify installation
ollama list
```

### Step 2: Start Qdrant Vector Database

```bash
# From the project root directory
docker-compose up -d

# Verify Qdrant is running
curl http://localhost:6333
```

### Step 3: Build the Project

```bash
dotnet build Cortex.sln
```

### Step 4: Run Cortex

```bash
cd src/04.Presentation/Cortex.CLI
dotnet run
```

## 📚 Usage

### Basic Commands

```bash
# View help
/help

# Ingest a document
/ingest C:\path\to\document.pdf
/ingest ./data/salary.csv

# Switch user (test different permission levels)
/user jdoe

# Clear screen
/clear

# Exit
/exit
```

### Chat with Your Documents

Simply type your question:

```
> What are the salary trends for Q4?
```

Cortex will:
1. Create an embedding of your question
2. Search the vector database (filtered by your access groups)
3. Retrieve relevant chunks
4. Generate a response using Phi-3

## 🗂️ File Permissions (Phase 1)

Permissions are currently derived from filenames:

| Filename Contains | Allowed Groups |
|-------------------|----------------|
| `salary`, `payroll`, `hr` | HR, Managers, Admin |
| `confidential`, `private` | Managers, Admin |
| _All others_ | Employees, Managers, HR, Admin |

## 👥 Default Users

Edit `users.json` to add/modify users:

```json
[
  {
    "Username": "admin",
    "Title": "System Administrator",
    "Groups": ["Admin", "Managers", "HR", "Employees"]
  },
  {
    "Username": "jdoe",
    "Title": "HR Manager",
    "Groups": ["HR", "Employees"]
  },
  {
    "Username": "bsmith",
    "Title": "Intern",
    "Groups": ["Employees"]
  }
]
```

## ⚙️ Configuration

Edit `appsettings.json`:

```json
{
  "AI": {
    "ModelId": "phi3:mini",
    "EmbeddingModel": "nomic-embed-text",
    "Endpoint": "http://localhost:11434",
    "Temperature": 0.4
  },
  "Qdrant": {
    "Endpoint": "http://localhost:6333",
    "CollectionName": "cortex_memory",
    "VectorDimension": 768
  }
}
```

## 📝 CSV Handling

CSV files are converted to natural language:

**Input CSV:**
```csv
Employee,Salary,Department
Alice,75000,Engineering
Bob,65000,HR
```

**Stored as:**
```
Employee: Alice. Salary: 75000. Department: Engineering
Employee: Bob. Salary: 65000. Department: HR
```

Each row becomes one chunk for precise retrieval.

## 🔄 Development Phases

### ✅ Phase 1: Foundation (Current)
- [x] Clean Architecture scaffolding
- [x] Docker Compose for Qdrant
- [x] Ollama integration (Phi-3 + embeddings)
- [x] File extractors (CSV, TXT, MD, PDF stub)
- [x] Basic ingestion
- [x] Chat with streaming
- [x] Mock permission provider

### 🔜 Phase 2: Real-time & Security
- [ ] FileSystemWatcher (automatic ingestion)
- [ ] Background worker for watchdog
- [ ] Windows ACL integration (file-level permissions)
- [ ] Deduplication (MD5 hashing)

### 🔜 Phase 3: ML Feedback Loop
- [ ] User feedback (thumbs up/down)
- [ ] ML.NET ranking model
- [ ] Result reranking

## 🛠️ Troubleshooting

### Qdrant Connection Error
```bash
# Check if Qdrant is running
docker ps | grep qdrant

# Restart Qdrant
docker-compose restart
```

### Ollama Model Not Found
```bash
# Pull models again
ollama pull phi3:mini
ollama pull nomic-embed-text

# Verify
ollama list
```

### Config Files Not Copying
The `.csproj` file should include:
```xml
<ItemGroup>
  <None Update="appsettings.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
  <None Update="users.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

## 📊 Sample Data

Create a test CSV file:

```bash
# Create data directory
mkdir C:\CortexData

# Create salary.csv (HR access only)
cat > C:\CortexData\salary.csv << EOF
Employee,Salary,Department,Hire Date
Alice Johnson,85000,Engineering,2020-01-15
Bob Smith,72000,HR,2019-06-22
Carol Williams,95000,Engineering,2018-03-10
EOF
```

Then ingest it:
```bash
/ingest C:\CortexData\salary.csv
```

## 🧪 Testing Permissions

```bash
# As admin (can see everything)
> /user admin
> What are the salaries?
# ✅ Shows results

# As intern (restricted access)
> /user bsmith
> What are the salaries?
# ❌ "I couldn't find any relevant information..."
```

## 📦 Project Structure

```
src/
├── 01.Core/Cortex.Domain/
│   ├── Entities/        # User, Document, ChatMessage
│   ├── Enums/          # UserRole, FileType
│   └── Interfaces/     # IRagService, IVectorStore, etc.
├── 02.Application/Cortex.Application/
│   ├── DTOs/           # ChatRequest, ChatResponse
│   ├── UseCases/       # ChatWithDocument, IngestFile
│   └── Services/       # RagService (orchestrator)
├── 03.Infrastructure/Cortex.Infrastructure/
│   ├── AI/             # OllamaService
│   ├── Persistence/    # QdrantVectorStore
│   ├── FileSystem/     # CSV/PDF/TXT/MD Extractors
│   └── Identity/       # MockPermissionProvider
└── 04.Presentation/Cortex.CLI/
    ├── Program.cs      # DI setup
    ├── CortexCli.cs    # Main CLI loop
    ├── appsettings.json
    └── users.json
```

## 🔐 Security Model

**Identity-First Retrieval:**
1. User connects → System loads user profile (groups: `["HR", "Employees"]`)
2. Document ingested → Metadata tagged with `allowed_groups: ["HR", "Managers"]`
3. Search query → Qdrant filter: `user.groups INTERSECT document.allowed_groups`
4. Results returned → Only matching documents

## 🎨 Cortex Persona

- **IQ**: 300
- **Style**: Direct, concise, dry humor
- **Formatting**: ADHD-friendly (bold, bullets, short paragraphs)
- **Behavior**: Only answers from provided context, cites sources

## 🤝 Contributing

This is an internal enterprise tool. For feature requests or bugs, contact the development team.

## 📄 License

Internal use only. All rights reserved.

## 📞 Support

For issues or questions:
1. Check the troubleshooting section above
2. Review logs in the console output
3. Verify Qdrant and Ollama are running
4. Contact: your-team@company.com

---

**Built with**: .NET 9 | Ollama | Qdrant | Clean Architecture | ❤️
