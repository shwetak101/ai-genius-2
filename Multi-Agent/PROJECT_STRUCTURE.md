# Project Structure Overview

```
SK_Multi_Agent/Sales.MultiAgents/
├── 📁 Agents/                          # Sequential Agent Implementation
│   ├── 🤖 AgentBase.cs                 # Abstract base class for all agents
│   ├── 🎯 SalesAgent.cs                # Step 1: Furniture analysis specialist
│   ├── 💰 PriceAgent.cs                # Step 2: Pricing and budget specialist
│   └── 📄 PDFAgent.cs                  # Step 3: Quotation generation specialist
├── 🔧 Program.cs                       # Sequential orchestration workflow
├── 📋 Sales.MultiAgents.csproj         # Project configuration with dependencies
├── 🔐 .env                             # Environment variables (Azure AI config)
├── 📝 .env.example                     # Configuration template
├── 🚫 .gitignore                       # Git ignore file
├── 📖 README.md                        # Complete project documentation
├── 📁 img/                             # Sample images for testing
│   ├── home.png                        # Test furniture image 1
│   └── home2.png                       # Test furniture image 2
├── 📁 output/                          # Generated PDF quotations
│   ├── furniture_quotation.pdf         # Sequential workflow output
│   └── structured_quotation.pdf        # Structured data output
└── 📁 bin/Debug/net9.0/                # Build artifacts
    └── ...

## Sequential Agent Flow
SalesAgent → PriceAgent → PDFAgent → PDF Output

## Key Features
✅ Sequential Agent Orchestration with Microsoft Semantic Kernel
✅ Azure AI Foundry integration with GPT-4o
✅ Professional PDF generation with iTextSharp
✅ Environment-based configuration with .env files
✅ Comprehensive error handling and logging
✅ Image analysis and text processing capabilities
```
