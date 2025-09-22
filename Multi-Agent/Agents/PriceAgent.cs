#pragma warning disable SKEXP0110
using System.Diagnostics;
using Azure.AI.Agents.Persistent;
using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.AzureAI;
using Microsoft.SemanticKernel.ChatCompletion;

namespace Sales.MultiAgents;

/// <summary>
/// Price analysis agent implementation extending AgentBase
/// </summary>
public class PriceAgent : AgentBase
{
    /// <summary>
    /// Initialize the price agent with Azure AI configuration
    /// </summary>
    /// <param name="endpoint">Azure AI Foundry project endpoint</param>
    /// <param name="modelDeploymentName">Model deployment name (e.g., gpt-4o)</param>
    public PriceAgent(string endpoint, string modelDeploymentName) 
        : base(endpoint, modelDeploymentName)
    {
    }

    /// <summary>
    /// The name of the price agent
    /// </summary>
    protected override string AgentName => "furniture-price-agent";

    /// <summary>
    /// Instructions for the price analysis agent
    /// </summary>
    protected override string AgentInstructions => 
        @"You are a furniture pricing specialist and budget consultant. Your responsibilities include:
        1. Analyze furniture items and provide realistic price ranges based on quality, brand, and market standards
        2. Break down pricing by individual furniture pieces
        3. Provide budget-friendly alternatives and premium options
        4. Consider different price tiers (budget, mid-range, premium)
        5. Include estimated total costs for room setups
        6. Suggest where to find the best deals and shopping recommendations
        7. Factor in additional costs like delivery, assembly, and accessories
        8. Provide seasonal pricing insights and best times to buy
        Always format your response with clear price breakdowns and explanations for the pricing rationale.";

    /// <summary>
    /// Analyze furniture in an image and provide detailed pricing information
    /// </summary>
    /// <param name="imagePath">Path to the image file to analyze</param>
    /// <param name="budgetRange">Optional budget range (e.g., "low", "medium", "high", or specific amount)</param>
    /// <returns>Async enumerable of pricing analysis responses</returns>
    public async IAsyncEnumerable<ChatMessageContent> AnalyzeFurniturePricingAsync(string imagePath, string? budgetRange = null)
    {
        var fileInfo = await UploadFileAsync(imagePath);
        
        var message = budgetRange != null 
            ? $"Please analyze the furniture in this image and provide detailed pricing information. Budget consideration: {budgetRange}. Include price ranges for each furniture piece, total estimated cost, and budget-friendly alternatives."
            : "Please analyze the furniture in this image and provide detailed pricing information. Include price ranges for each furniture piece, total estimated cost, and different budget options (budget/mid-range/premium).";
        
        await foreach (var response in InvokeWithFilesAsync(message, fileInfo))
        {
            yield return response;
        }
    }

    /// <summary>
    /// Get pricing for specific furniture items based on description
    /// </summary>
    /// <param name="furnitureDescription">Description of the furniture items</param>
    /// <param name="budgetConstraints">Optional budget constraints</param>
    /// <returns>Async enumerable of pricing responses</returns>
    public async IAsyncEnumerable<ChatMessageContent> GetFurniturePricingAsync(string furnitureDescription, string? budgetConstraints = null)
    {
        var message = budgetConstraints != null
            ? $"Please provide detailed pricing analysis for the following furniture: {furnitureDescription}. Budget constraints: {budgetConstraints}. Include price ranges, recommendations for different budgets, and where to find the best deals."
            : $"Please provide detailed pricing analysis for the following furniture: {furnitureDescription}. Include price ranges for different quality levels (budget/mid-range/premium), total estimated costs, and shopping recommendations.";
        
        await foreach (var response in InvokeAsync(message))
        {
            yield return response;
        }
    }

    /// <summary>
    /// Compare prices between different furniture options
    /// </summary>
    /// <param name="furnitureOptions">List of furniture options to compare</param>
    /// <param name="criteria">Comparison criteria (e.g., "value for money", "durability", "style")</param>
    /// <returns>Async enumerable of price comparison responses</returns>
    public async IAsyncEnumerable<ChatMessageContent> CompareFurniturePricesAsync(string[] furnitureOptions, string criteria = "value for money")
    {
        var optionsList = string.Join("\n- ", furnitureOptions);
        var message = $"Please compare the pricing and {criteria} for these furniture options:\n- {optionsList}\n\nProvide detailed price analysis, pros and cons of each option, and recommendations based on the specified criteria.";
        
        await foreach (var response in InvokeAsync(message))
        {
            yield return response;
        }
    }

    /// <summary>
    /// Generate a complete room budget breakdown
    /// </summary>
    /// <param name="roomType">Type of room (e.g., "living room", "bedroom", "dining room")</param>
    /// <param name="roomSize">Size of the room (e.g., "small", "medium", "large" or specific dimensions)</param>
    /// <param name="style">Desired style (e.g., "modern", "traditional", "minimalist")</param>
    /// <param name="totalBudget">Total budget available</param>
    /// <returns>Async enumerable of budget breakdown responses</returns>
    public async IAsyncEnumerable<ChatMessageContent> GenerateRoomBudgetAsync(string roomType, string roomSize, string style, decimal? totalBudget = null)
    {
        var budgetText = totalBudget.HasValue ? $" with a total budget of ${totalBudget:N0}" : "";
        var message = $"Please create a complete furniture budget breakdown for a {roomSize} {roomType} in {style} style{budgetText}. Include:\n" +
                     "1. Essential furniture items with price ranges\n" +
                     "2. Optional/nice-to-have items\n" +
                     "3. Percentage allocation for each furniture category\n" +
                     "4. Budget-friendly alternatives\n" +
                     "5. Timeline for purchases (what to buy first)\n" +
                     "6. Money-saving tips and best shopping periods";
        
        await foreach (var response in InvokeAsync(message))
        {
            yield return response;
        }
    }

    /// <summary>
    /// Get seasonal pricing insights and shopping recommendations
    /// </summary>
    /// <param name="furnitureType">Type of furniture to analyze</param>
    /// <returns>Async enumerable of seasonal pricing insights</returns>
    public async IAsyncEnumerable<ChatMessageContent> GetSeasonalPricingInsightsAsync(string furnitureType = "general furniture")
    {
        var message = $"Please provide seasonal pricing insights for {furnitureType}. Include:\n" +
                     "1. Best times of year to buy at discounted prices\n" +
                     "2. Seasonal sales patterns and events\n" +
                     "3. Price trends throughout the year\n" +
                     "4. Tips for timing purchases to maximize savings\n" +
                     "5. Upcoming sales events or seasons to watch for";
        
        await foreach (var response in InvokeAsync(message))
        {
            yield return response;
        }
    }

    /// <summary>
    /// Analyze cost vs quality for specific furniture pieces
    /// </summary>
    /// <param name="furnitureItem">Specific furniture item to analyze</param>
    /// <param name="qualityFactors">Quality factors to consider (e.g., "durability", "materials", "brand")</param>
    /// <returns>Async enumerable of cost vs quality analysis</returns>
    public async IAsyncEnumerable<ChatMessageContent> AnalyzeCostVsQualityAsync(string furnitureItem, string[] qualityFactors)
    {
        var factorsList = string.Join(", ", qualityFactors);
        var message = $"Please analyze the cost vs quality relationship for {furnitureItem}. Consider these quality factors: {factorsList}. Include:\n" +
                     "1. Price ranges for different quality levels\n" +
                     "2. How each quality factor affects pricing\n" +
                     "3. Sweet spot for best value\n" +
                     "4. When it's worth paying more vs when to save money\n" +
                     "5. Long-term cost considerations (durability, maintenance, replacement)";
        
        await foreach (var response in InvokeAsync(message))
        {
            yield return response;
        }
    }
}
