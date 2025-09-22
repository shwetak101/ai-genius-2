using Microsoft.SemanticKernel.ChatCompletion;

namespace Sales.MultiAgents;

/// <summary>
/// Sales consultant agent implementation extending AgentBase
/// </summary>
public class SalesAgent : AgentBase
{
    /// <summary>
    /// Initialize the sales agent with Azure AI configuration
    /// </summary>
    /// <param name="endpoint">Azure AI Foundry project endpoint</param>
    /// <param name="modelDeploymentName">Model deployment name (e.g., gpt-4o)</param>
    public SalesAgent(string endpoint, string modelDeploymentName) 
        : base(endpoint, modelDeploymentName)
    {
    }

    /// <summary>
    /// The name of the sales agent
    /// </summary>
    protected override string AgentName => "my-sales-agent";

    /// <summary>
    /// Instructions for the sales consultant agent
    /// </summary>
    protected override string AgentInstructions => 
        @"You are a specialized furniture sales consultant with expertise in analyzing furniture images and providing comprehensive purchase recommendations. 
        Your role includes:
        1. Analyze furniture items in images to identify style, type, condition, and quality
        2. Provide detailed descriptions of furniture pieces including materials and design elements
        3. Suggest complementary furniture items that would work well together
        4. Offer styling and arrangement advice for optimal room layouts
        5. Assess the overall aesthetic and functionality of furniture setups
        6. Recommend improvements or additions to enhance the space
        
        Always provide professional, helpful, and detailed analysis with specific product suggestions and styling advice.";

    /// <summary>
    /// Analyze furniture in an image and provide purchase suggestions
    /// </summary>
    /// <param name="imagePath">Path to the image file to analyze</param>
    /// <param name="additionalContext">Optional additional context or questions</param>
    /// <returns>Async enumerable of analysis responses</returns>
    public async IAsyncEnumerable<Microsoft.SemanticKernel.ChatMessageContent> AnalyzeFurnitureImageAsync(string imagePath, string additionalContext = "Please analyze the furniture in this image")
    {
        var fileInfo = await UploadFileAsync(imagePath);
        
        await foreach (var response in InvokeWithFilesAsync(additionalContext, fileInfo))
        {
            yield return response;
        }
    }

    /// <summary>
    /// Get furniture recommendations based on text description
    /// </summary>
    /// <param name="roomDescription">Description of the room or requirements</param>
    /// <returns>Async enumerable of recommendation responses</returns>
    public async IAsyncEnumerable<Microsoft.SemanticKernel.ChatMessageContent> GetFurnitureRecommendationsAsync(string roomDescription)
    {
        var message = $"Based on this room description, please provide furniture recommendations: {roomDescription}";
        
        await foreach (var response in InvokeAsync(message))
        {
            yield return response;
        }
    }
}
