using Azure.Identity;
using Sales.MultiAgents;
using DotNetEnv;
using Microsoft.Extensions.Configuration;

// Load environment variables from .env file
Env.Load();

// Build configuration to read from environment variables
var configuration = new ConfigurationBuilder()
    .AddEnvironmentVariables()
    .Build();

Console.WriteLine("🤖 Sales.MultiAgents Sequential Orchestration System Ready");
Console.WriteLine("📋 Initializing Sequential Agent Workflow...");

// Configuration - Read from environment variables
var endpoint = configuration["AZURE_AI_ENDPOINT"] ?? 
    throw new InvalidOperationException("AZURE_AI_ENDPOINT not found in environment variables");
var modelDeploymentName = configuration["AZURE_MODEL_DEPLOYMENT_NAME"] ?? 
    throw new InvalidOperationException("AZURE_MODEL_DEPLOYMENT_NAME not found in environment variables");

Console.WriteLine($"🌐 Using endpoint: {endpoint}");
Console.WriteLine($"🧠 Using model: {modelDeploymentName}");

// Create and initialize the sequential agents in workflow order
Console.WriteLine("\n🔄 Creating Sequential Agent Pipeline:");
Console.WriteLine("   1️⃣ SalesAgent → Furniture Analysis Specialist");
Console.WriteLine("   2️⃣ PriceAgent → Pricing & Budget Specialist");
Console.WriteLine("   3️⃣ PDFAgent → Quotation Generation Specialist");

using var salesAgent = new SalesAgent(endpoint, modelDeploymentName);
using var priceAgent = new PriceAgent(endpoint, modelDeploymentName);
using var pdfAgent = new PDFAgent(endpoint, modelDeploymentName);

try
{
    Console.WriteLine("\n⚡ Initializing Sequential Agent Pipeline...");
    await salesAgent.InitializeAsync();
    await priceAgent.InitializeAsync();
    await pdfAgent.InitializeAsync();
    Console.WriteLine("✅ All agents in the sequential pipeline initialized successfully!");

    // SEQUENTIAL AGENT ORCHESTRATION WORKFLOW
    // Each agent processes the output from the previous agent in the pipeline
    
    // Step 1: SalesAgent - Furniture image analysis and consultation
    var imagePath = "./img/home.png";
    string salesAnalysis = "";
    string priceAnalysis = "";

    if (File.Exists(imagePath))
    {
        Console.WriteLine("\n🎯 === STEP 1: Sales Agent Analysis (Image Processing) ===");
        Console.WriteLine("👁️  Processing furniture image through AI vision analysis...");
        
        await foreach (var response in salesAgent.AnalyzeFurnitureImageAsync(imagePath))
        {
            salesAnalysis += response.Content + "\n";
            Console.WriteLine($"📋 Sales Agent: {response.Content}");
        }

        Console.WriteLine("\n💰 === STEP 2: Price Agent Analysis (Sequential Processing) ===");
        Console.WriteLine("📊 Processing sales analysis for pricing and budget planning...");
        
        await foreach (var response in priceAgent.AnalyzeFurniturePricingAsync(imagePath, "mid-range budget"))
        {
            priceAnalysis += response.Content + "\n";
            Console.WriteLine($"💵 Price Agent: {response.Content}");
        }
    }

    // Step 3: PDFAgent - Generate professional quotation from combined analysis
    Console.WriteLine("\n📄 === STEP 3: PDF Agent - Quotation Generation (Final Sequential Step) ===");
    Console.WriteLine("🔄 Combining sales and price analysis for professional quotation...");
    
    // Create customer information for quotation
    var customerInfo = @"Customer Name: Kinfey Lo
Customer Address: 123 Main Street, Anytown, State 12345
Email: kinfeylo@microsoft.com
Phone: (555) 123-4567
Project: Modern Living Room Furniture";

    // Generate structured quotation by combining outputs from previous agents in sequence
    string quotationContent = "";
    Console.WriteLine("🔗 Integrating sequential agent outputs for comprehensive quotation...");
    
    await foreach (var response in pdfAgent.GenerateQuotationStructureAsync(
        salesAnalysis + "\n" + priceAnalysis, customerInfo))
    {
        quotationContent += response.Content + "\n";
        Console.WriteLine($"📝 PDF Agent: {response.Content}");
    }

    // Step 4: Generate final PDF document from sequential agent workflow
    Console.WriteLine("\n🎯 === STEP 4: Final PDF Generation (Sequential Workflow Output) ===");
    Console.WriteLine("📤 Creating professional PDF from complete sequential analysis...");
    
    var outputPath = "./output/furniture_quotation.pdf";
    var result = await pdfAgent.GeneratePDFFromTextAsync(
        quotationContent, 
        outputPath, 
        "Sequential Agent Analysis - Furniture Consultation Quotation");

    if (result.Success)
    {
        Console.WriteLine($"✅ Sequential workflow PDF generated successfully: {result.FilePath}");
        Console.WriteLine($"📄 {result.Message}");
    }
    else
    {
        Console.WriteLine($"❌ Sequential workflow PDF generation failed: {result.Message}");
    }

    // Step 5: Generate additional structured PDF using data objects
    Console.WriteLine("\n📊 === STEP 5: Structured Data PDF Generation ===");
    Console.WriteLine("🏗️  Creating structured PDF using data-driven approach...");
    
    var sampleQuotation = pdfAgent.CreateSampleQuotation();
    var structuredOutputPath = "./output/structured_quotation.pdf";
    
    var structuredResult = await pdfAgent.GeneratePDFFromQuotationAsync(sampleQuotation, structuredOutputPath);
    
    if (structuredResult.Success)
    {
        Console.WriteLine($"✅ Structured PDF generated successfully: {structuredResult.FilePath}");
        Console.WriteLine($"📊 {structuredResult.Message}");
    }
    else
    {
        Console.WriteLine($"❌ Structured PDF generation failed: {structuredResult.Message}");
    }

    Console.WriteLine("\n🎉 === Sequential Agent Orchestration Workflow Completed ===");
    Console.WriteLine("🔄 Sequential Flow: SalesAgent → PriceAgent → PDFAgent");
    Console.WriteLine("💰 Total estimated cost from sequential price analysis included in PDFs");
    Console.WriteLine("📋 Check the ./output/ folder for generated PDF files");
    Console.WriteLine("✨ Sequential multi-agent collaboration successful!");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Sequential Agent Orchestration Error: {ex.Message}");
    Console.WriteLine("🔧 Please check your Azure AI configuration and network connectivity.");
}