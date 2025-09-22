#pragma warning disable SKEXP0110
using System.Diagnostics;
using Azure.AI.Agents.Persistent;
using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.AzureAI;
using Microsoft.SemanticKernel.ChatCompletion;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.Text.Json;

namespace Sales.MultiAgents;

/// <summary>
/// PDF generation agent implementation extending AgentBase
/// </summary>
public class PDFAgent : AgentBase
{
    /// <summary>
    /// Initialize the PDF agent with Azure AI configuration
    /// </summary>
    /// <param name="endpoint">Azure AI Foundry project endpoint</param>
    /// <param name="modelDeploymentName">Model deployment name (e.g., gpt-4o)</param>
    public PDFAgent(string endpoint, string modelDeploymentName) 
        : base(endpoint, modelDeploymentName)
    {
    }

    /// <summary>
    /// The name of the PDF agent
    /// </summary>
    protected override string AgentName => "furniture-pdf-agent";

    /// <summary>
    /// Instructions for the PDF generation agent
    /// </summary>
    protected override string AgentInstructions => 
        @"You are a professional document generation specialist. Your responsibilities include:
        1. Create well-structured and professional furniture quotations and reports
        2. Format content in a clear, organized manner suitable for PDF generation
        3. Include all necessary details like item descriptions, quantities, prices, and totals
        4. Provide properly formatted headers, sections, and summaries
        5. Ensure all financial calculations are accurate
        6. Include professional terms and conditions
        7. Format content with clear hierarchy and bullet points where appropriate
        Always structure your response in a format that can be easily converted to PDF with proper sections and formatting.";

    /// <summary>
    /// Data structure for furniture quotation items
    /// </summary>
    public class QuotationItem
    {
        public string ItemName { get; set; } = "";
        public string Description { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice => Quantity * UnitPrice;
    }

    /// <summary>
    /// Data structure for complete quotation
    /// </summary>
    public class FurnitureQuotation
    {
        public string CustomerName { get; set; } = "";
        public string CustomerAddress { get; set; } = "";
        public string QuotationNumber { get; set; } = "";
        public DateTime QuotationDate { get; set; } = DateTime.Now;
        public DateTime ValidUntil { get; set; } = DateTime.Now.AddDays(30);
        public List<QuotationItem> Items { get; set; } = new List<QuotationItem>();
        public decimal SubTotal => Items.Sum(i => i.TotalPrice);
        public decimal TaxRate { get; set; } = 0.10m; // 10% tax
        public decimal TaxAmount => SubTotal * TaxRate;
        public decimal GrandTotal => SubTotal + TaxAmount;
        public string Notes { get; set; } = "";
        public string TermsAndConditions { get; set; } = "";
    }

    /// <summary>
    /// Generate a structured quotation based on furniture analysis
    /// </summary>
    /// <param name="furnitureAnalysis">Analysis from SalesAgent or PriceAgent</param>
    /// <param name="customerInfo">Customer information</param>
    /// <returns>Async enumerable of structured quotation responses</returns>
    public async IAsyncEnumerable<ChatMessageContent> GenerateQuotationStructureAsync(string furnitureAnalysis, string customerInfo)
    {
        var message = $@"Based on the following furniture analysis and customer information, create a detailed, structured quotation:

FURNITURE ANALYSIS:
{furnitureAnalysis}

CUSTOMER INFORMATION:
{customerInfo}

Please create a professional quotation with the following structure:
1. Customer details
2. Quotation number and dates
3. Itemized list of furniture with descriptions, quantities, and prices
4. Subtotal, tax calculation, and grand total
5. Terms and conditions
6. Professional notes and recommendations

Format the response clearly with proper sections and ensure all pricing is realistic and well-calculated.";

        await foreach (var response in InvokeAsync(message))
        {
            yield return response;
        }
    }

    /// <summary>
    /// Generate PDF from quotation data
    /// </summary>
    /// <param name="quotation">Quotation data structure</param>
    /// <param name="outputPath">Output file path</param>
    /// <returns>Success status and file path</returns>
    public async Task<(bool Success, string Message, string? FilePath)> GeneratePDFFromQuotationAsync(FurnitureQuotation quotation, string outputPath)
    {
        try
        {
            // Ensure output directory exists
            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using (var fileStream = new FileStream(outputPath, FileMode.Create))
            {
                var document = new Document(PageSize.A4, 50, 50, 50, 50);
                var writer = PdfWriter.GetInstance(document, fileStream);
                
                document.Open();

                // Add company header
                await AddHeaderToPDF(document);

                // Add customer information
                AddCustomerInfo(document, quotation);

                // Add quotation details
                AddQuotationDetails(document, quotation);

                // Add items table
                AddItemsTable(document, quotation);

                // Add totals
                AddTotalsSection(document, quotation);

                // Add terms and conditions
                AddTermsAndConditions(document, quotation);

                document.Close();
            }

            return (true, "PDF generated successfully", outputPath);
        }
        catch (Exception ex)
        {
            return (false, $"Error generating PDF: {ex.Message}", null);
        }
    }

    /// <summary>
    /// Generate PDF from text content using AI formatting
    /// </summary>
    /// <param name="textContent">Raw text content to convert to PDF</param>
    /// <param name="outputPath">Output file path</param>
    /// <param name="title">Document title</param>
    /// <returns>Success status and file path</returns>
    public async Task<(bool Success, string Message, string? FilePath)> GeneratePDFFromTextAsync(string textContent, string outputPath, string title = "Furniture Quotation")
    {
        try
        {
            // Get AI to format the content better
            string formattedContent = "";
            await foreach (var response in FormatContentForPDFAsync(textContent))
            {
                formattedContent += response.Content;
            }

            // Ensure output directory exists
            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using (var fileStream = new FileStream(outputPath, FileMode.Create))
            {
                var document = new Document(PageSize.A4, 50, 50, 50, 50);
                var writer = PdfWriter.GetInstance(document, fileStream);
                
                document.Open();

                // Add title
                var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 18, new BaseColor(0, 0, 0));
                var titleParagraph = new Paragraph(title, titleFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 20
                };
                document.Add(titleParagraph);

                // Add date
                var dateFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(128, 128, 128));
                var dateParagraph = new Paragraph($"Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}", dateFont)
                {
                    Alignment = Element.ALIGN_RIGHT,
                    SpacingAfter = 20
                };
                document.Add(dateParagraph);

                // Add content
                var contentFont = FontFactory.GetFont(FontFactory.HELVETICA, 11, new BaseColor(0, 0, 0));
                
                // Split content into lines and format
                var lines = formattedContent.Split('\n');
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        document.Add(new Paragraph(" "));
                        continue;
                    }

                    var font = contentFont;
                    var alignment = Element.ALIGN_LEFT;

                    // Apply formatting based on content
                    if (line.Trim().StartsWith("===") || line.Trim().StartsWith("###"))
                    {
                        font = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, new BaseColor(0, 0, 0));
                        alignment = Element.ALIGN_CENTER;
                    }
                    else if (line.Trim().StartsWith("**") && line.Trim().EndsWith("**"))
                    {
                        font = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, new BaseColor(0, 0, 0));
                    }
                    else if (line.Trim().StartsWith("- ") || line.Trim().StartsWith("• "))
                    {
                        font = FontFactory.GetFont(FontFactory.HELVETICA, 11, new BaseColor(0, 0, 0));
                    }

                    var cleanLine = line.Trim().Replace("***", "").Replace("**", "").Replace("###", "").Replace("===", "");
                    
                    var paragraph = new Paragraph(cleanLine, font)
                    {
                        Alignment = alignment,
                        SpacingAfter = 5
                    };
                    
                    if (line.Trim().StartsWith("- ") || line.Trim().StartsWith("• "))
                    {
                        paragraph.IndentationLeft = 20;
                    }

                    document.Add(paragraph);
                }

                document.Close();
            }

            return (true, "PDF generated successfully from text content", outputPath);
        }
        catch (Exception ex)
        {
            return (false, $"Error generating PDF from text: {ex.Message}", null);
        }
    }

    /// <summary>
    /// Format content for better PDF presentation
    /// </summary>
    /// <param name="content">Raw content to format</param>
    /// <returns>Async enumerable of formatted content</returns>
    public async IAsyncEnumerable<ChatMessageContent> FormatContentForPDFAsync(string content)
    {
        var message = $@"Please format the following content for professional PDF presentation. 
        Add clear section headers, organize the information logically, and ensure proper formatting:

{content}

Please structure it with:
1. Clear section headers (use === for main headers, ### for sub-headers)
2. Bullet points for lists
3. Proper spacing and organization
4. Professional language and tone
5. Clear financial summaries if applicable";

        await foreach (var response in InvokeAsync(message))
        {
            yield return response;
        }
    }

    private Task AddHeaderToPDF(Document document)
    {
        // Company header
        var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16, new BaseColor(0, 0, 0));
        var header = new Paragraph("FURNITURE SOLUTIONS", headerFont)
        {
            Alignment = Element.ALIGN_CENTER,
            SpacingAfter = 10
        };
        document.Add(header);

        var subHeaderFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(128, 128, 128));
        var subHeader = new Paragraph("Professional Furniture Consultation & Sales", subHeaderFont)
        {
            Alignment = Element.ALIGN_CENTER,
            SpacingAfter = 20
        };
        document.Add(subHeader);
        
        return Task.CompletedTask;
    }

    private void AddCustomerInfo(Document document, FurnitureQuotation quotation)
    {
        var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 11, new BaseColor(0, 0, 0));
        var boldFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, new BaseColor(0, 0, 0));

        // Customer info table
        var table = new PdfPTable(2) { WidthPercentage = 100 };
        table.SetWidths(new float[] { 1, 1 });

        // Left column - Customer info
        var customerCell = new PdfPCell();
        customerCell.Border = Rectangle.NO_BORDER;
        customerCell.AddElement(new Paragraph("BILL TO:", boldFont));
        customerCell.AddElement(new Paragraph(quotation.CustomerName, normalFont));
        customerCell.AddElement(new Paragraph(quotation.CustomerAddress, normalFont));

        // Right column - Quotation info
        var quotationCell = new PdfPCell();
        quotationCell.Border = Rectangle.NO_BORDER;
        quotationCell.AddElement(new Paragraph($"Quotation #: {quotation.QuotationNumber}", normalFont));
        quotationCell.AddElement(new Paragraph($"Date: {quotation.QuotationDate:yyyy-MM-dd}", normalFont));
        quotationCell.AddElement(new Paragraph($"Valid Until: {quotation.ValidUntil:yyyy-MM-dd}", normalFont));

        table.AddCell(customerCell);
        table.AddCell(quotationCell);
        table.SpacingAfter = 20;

        document.Add(table);
    }

    private void AddQuotationDetails(Document document, FurnitureQuotation quotation)
    {
        var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, new BaseColor(0, 0, 0));
        var title = new Paragraph("FURNITURE QUOTATION", titleFont)
        {
            Alignment = Element.ALIGN_CENTER,
            SpacingAfter = 15
        };
        document.Add(title);
    }

    private void AddItemsTable(Document document, FurnitureQuotation quotation)
    {
        var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, new BaseColor(255, 255, 255));
        var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(0, 0, 0));

        var table = new PdfPTable(5) { WidthPercentage = 100 };
        table.SetWidths(new float[] { 3, 4, 1, 2, 2 });

        // Header
        var headers = new[] { "Item", "Description", "Qty", "Unit Price", "Total" };
        foreach (var header in headers)
        {
            var cell = new PdfPCell(new Phrase(header, headerFont))
            {
                BackgroundColor = new BaseColor(64, 64, 64),
                HorizontalAlignment = Element.ALIGN_CENTER,
                Padding = 8
            };
            table.AddCell(cell);
        }

        // Items
        foreach (var item in quotation.Items)
        {
            table.AddCell(new PdfPCell(new Phrase(item.ItemName, normalFont)) { Padding = 5 });
            table.AddCell(new PdfPCell(new Phrase(item.Description, normalFont)) { Padding = 5 });
            table.AddCell(new PdfPCell(new Phrase(item.Quantity.ToString(), normalFont)) { Padding = 5, HorizontalAlignment = Element.ALIGN_CENTER });
            table.AddCell(new PdfPCell(new Phrase($"${item.UnitPrice:N2}", normalFont)) { Padding = 5, HorizontalAlignment = Element.ALIGN_RIGHT });
            table.AddCell(new PdfPCell(new Phrase($"${item.TotalPrice:N2}", normalFont)) { Padding = 5, HorizontalAlignment = Element.ALIGN_RIGHT });
        }

        table.SpacingAfter = 15;
        document.Add(table);
    }

    private void AddTotalsSection(Document document, FurnitureQuotation quotation)
    {
        var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 11, new BaseColor(0, 0, 0));
        var boldFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, new BaseColor(0, 0, 0));

        var table = new PdfPTable(2) { WidthPercentage = 50, HorizontalAlignment = Element.ALIGN_RIGHT };

        // Subtotal
        table.AddCell(new PdfPCell(new Phrase("Subtotal:", normalFont)) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT });
        table.AddCell(new PdfPCell(new Phrase($"${quotation.SubTotal:N2}", normalFont)) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT });

        // Tax
        table.AddCell(new PdfPCell(new Phrase($"Tax ({quotation.TaxRate:P0}):", normalFont)) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT });
        table.AddCell(new PdfPCell(new Phrase($"${quotation.TaxAmount:N2}", normalFont)) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT });

        // Total
        table.AddCell(new PdfPCell(new Phrase("TOTAL:", boldFont)) { Border = Rectangle.TOP_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT, Padding = 5 });
        table.AddCell(new PdfPCell(new Phrase($"${quotation.GrandTotal:N2}", boldFont)) { Border = Rectangle.TOP_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT, Padding = 5 });

        table.SpacingAfter = 20;
        document.Add(table);
    }

    private void AddTermsAndConditions(Document document, FurnitureQuotation quotation)
    {
        var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, new BaseColor(0, 0, 0));
        var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(0, 0, 0));

        if (!string.IsNullOrEmpty(quotation.Notes))
        {
            var notesTitle = new Paragraph("Notes:", titleFont) { SpacingAfter = 5 };
            document.Add(notesTitle);
            
            var notes = new Paragraph(quotation.Notes, normalFont) { SpacingAfter = 15 };
            document.Add(notes);
        }

        if (!string.IsNullOrEmpty(quotation.TermsAndConditions))
        {
            var termsTitle = new Paragraph("Terms and Conditions:", titleFont) { SpacingAfter = 5 };
            document.Add(termsTitle);
            
            var terms = new Paragraph(quotation.TermsAndConditions, normalFont);
            document.Add(terms);
        }
        else
        {
            // Default terms
            var termsTitle = new Paragraph("Terms and Conditions:", titleFont) { SpacingAfter = 5 };
            document.Add(termsTitle);
            
            var defaultTerms = @"1. This quotation is valid for 30 days from the date of issue.
2. Prices are subject to change without notice.
3. Delivery charges may apply and will be confirmed upon order.
4. Payment terms: 50% deposit required, balance due upon delivery.
5. All sales are final unless otherwise specified.";
            
            var terms = new Paragraph(defaultTerms, normalFont);
            document.Add(terms);
        }
    }

    /// <summary>
    /// Create a sample quotation for testing
    /// </summary>
    /// <returns>Sample quotation data</returns>
    public FurnitureQuotation CreateSampleQuotation()
    {
        return new FurnitureQuotation
        {
            CustomerName = "Kinfey Lo",
            CustomerAddress = "123 Main Street\nAnytown, State 12345",
            QuotationNumber = $"FQ-{DateTime.Now:yyyyMMdd}-001",
            QuotationDate = DateTime.Now,
            ValidUntil = DateTime.Now.AddDays(30),
            Items = new List<QuotationItem>
            {
                new QuotationItem { ItemName = "Modern Gray Sofa", Description = "3-seater sectional sofa with premium fabric", Quantity = 1, UnitPrice = 899.00m },
                new QuotationItem { ItemName = "Coffee Table", Description = "Oval wood coffee table with metal legs", Quantity = 1, UnitPrice = 299.00m },
                new QuotationItem { ItemName = "TV Console", Description = "Modern wooden media console with storage", Quantity = 1, UnitPrice = 549.00m },
                new QuotationItem { ItemName = "Accent Chair", Description = "Navy blue upholstered accent chair", Quantity = 1, UnitPrice = 399.00m },
                new QuotationItem { ItemName = "Floor Lamp", Description = "Modern tripod floor lamp with globe lights", Quantity = 1, UnitPrice = 199.00m }
            },
            TaxRate = 0.10m,
            Notes = "Professional consultation included. Free setup and arrangement service provided.",
            TermsAndConditions = @"1. This quotation is valid for 30 days from the date of issue.
2. Prices include basic delivery within city limits.
3. Assembly service available for additional $100.
4. Payment terms: 50% deposit required, balance due upon delivery.
5. All furniture comes with manufacturer warranty."
        };
    }
}
