# 🚀 Quick Start Guide - Cortex RAG Chatbot

## ⚡ 5-Minute Setup

### 1. Prerequisites Check

```bash
# Check .NET version (need 9.0+)
dotnet --version

# Check Docker
docker --version

# Check Ollama
ollama --version
```

### 2. Install AI Models (One-time, ~5GB download)

```bash
ollama pull phi3:mini
ollama pull nomic-embed-text
```

### 3. Start Qdrant Database

```bash
# From project root
docker-compose up -d

# Wait 10 seconds, then verify
curl http://localhost:6333
```

### 4. Build & Run

```bash
# Build
dotnet build

# Run
cd src/04.Presentation/Cortex.CLI
dotnet run
```

## 🧪 Test Drive (3 minutes)

### Step 1: Ingest Sample Data

In Cortex CLI:
```bash
# Ingest company policies (everyone can access)
> /ingest ../../sample_data/company_policies.txt

# Ingest salary data (HR only)
> /ingest ../../sample_data/salary_2024.csv

# Ingest engineering docs (everyone can access)
> /ingest ../../sample_data/engineering_guidelines.md

# Ingest confidential strategy (Managers & Admins only)
> /ingest ../../sample_data/confidential_strategy.md
```

Wait for each ingestion to complete (shows "✅ Successfully ingested").

### Step 2: Test as Admin

```bash
# You're already logged in as admin
> What is the vacation policy?
# Should return: 15-25 days based on tenure

> What are the salary ranges?
# Should return: Salaries from the CSV

> What's our Q1 2025 revenue target?
# Should return: $50M from confidential_strategy.md
```

### Step 3: Test Permission Filtering

```bash
# Switch to intern (limited access)
> /user bsmith

# Try accessing HR data
> What are the salaries?
# Should return: "I couldn't find any relevant information..."

# Try accessing general policies
> What is the vacation policy?
# Should work! Returns 15-25 days

# Switch to HR manager
> /user jdoe

# Now try salaries again
> What are the salaries?
# Should work! Returns salary data

# Try confidential strategy
> What's our Q1 revenue target?
# Should fail! HR managers can't access confidential docs
```

## 📊 Expected Behavior

### ✅ What Works
- Ingesting CSV, TXT, MD files
- Streaming LLM responses
- Permission-based filtering
- User switching
- Natural language CSV queries

### ⚠️ Phase 1 Limitations
- PDF extraction is stubbed (will be implemented with PdfPig)
- No automatic file watching (Phase 2)
- Permissions based on filename heuristics (Phase 2 will use Windows ACLs)

## 🎯 Sample Questions to Try

### For Everyone
```
What is the remote work policy?
How many vacation days do I get?
What are the code review requirements?
What's our tech stack?
```

### For HR/Admin Only
```
What is Alice Johnson's salary?
Who has the highest performance rating?
What's the average salary in engineering?
```

### For Managers/Admin Only
```
What's our Q1 2025 revenue target?
What are our competitive advantages?
What's the budget for engineering?
```

## 🐛 Troubleshooting

### "Connection refused" Error
```bash
# Check if Qdrant is running
docker ps

# If not, start it
docker-compose up -d
```

### "Model not found" Error
```bash
# Re-pull the models
ollama pull phi3:mini
ollama pull nomic-embed-text

# Verify
ollama list
```

### No Config Files Found
```bash
# Make sure you're in the CLI directory
cd src/04.Presentation/Cortex.CLI

# Or run with full path
dotnet run --project src/04.Presentation/Cortex.CLI/Cortex.CLI.csproj
```

### Slow First Query
The first query after startup takes ~30 seconds because:
1. Qdrant collection initialization
2. Model loading in Ollama
3. First embedding generation

Subsequent queries are much faster (~2-5 seconds).

## 🎨 CLI Tips

- **Streaming**: Responses stream token-by-token for better UX
- **Bold Text**: Key information is highlighted in bold
- **Sources**: Future versions will cite source documents
- **History**: No conversation memory yet (Phase 2)

## 🔄 Next Steps

1. Ingest your own documents
2. Add users to `users.json`
3. Test different permission scenarios
4. Explore the codebase (Clean Architecture!)

## 📞 Need Help?

1. Check `README.md` for detailed documentation
2. Review `project_details.md` for architecture
3. Examine logs in console output

**Happy chatting with Cortex! 🧠**
