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
/// Base class for Azure AI Agents providing common functionality for agent creation and interaction
/// </summary>
public abstract class AgentBase : IDisposable
{
    protected readonly string _endpoint;
    protected readonly string _modelDeploymentName;
    protected readonly PersistentAgentsClient _client;
    protected PersistentAgent? _definition;
    protected AzureAIAgent? _agent;
    protected AzureAIAgentThread? _thread;
    private bool _disposed = false;

    /// <summary>
    /// Initialize the agent base with Azure AI configuration
    /// </summary>
    /// <param name="endpoint">Azure AI Foundry project endpoint</param>
    /// <param name="modelDeploymentName">Model deployment name (e.g., gpt-4o)</param>
    protected AgentBase(string endpoint, string modelDeploymentName)
    {
        _endpoint = endpoint;
        _modelDeploymentName = modelDeploymentName;
        
        #pragma warning disable SKEXP0110
        _client = AzureAIAgent.CreateAgentsClient(endpoint, new AzureCliCredential());
        #pragma warning restore SKEXP0110
    }

    /// <summary>
    /// Abstract property to define the agent's name
    /// </summary>
    protected abstract string AgentName { get; }

    /// <summary>
    /// Abstract property to define the agent's instructions
    /// </summary>
    protected abstract string AgentInstructions { get; }

    /// <summary>
    /// Initialize the agent with the specified configuration
    /// </summary>
    /// <returns>Task representing the initialization operation</returns>
    public virtual async Task InitializeAsync()
    {
        _definition = await _client.Administration.CreateAgentAsync(
            model: _modelDeploymentName,
            name: AgentName,
            instructions: AgentInstructions);

        #pragma warning disable SKEXP0110
        _agent = new AzureAIAgent(_definition, _client);
        _thread = new AzureAIAgentThread(_client);
        #pragma warning restore SKEXP0110
    }

    /// <summary>
    /// Upload a file to Azure AI Agents for use in conversations
    /// </summary>
    /// <param name="filePath">Path to the file to upload</param>
    /// <param name="purpose">Purpose of the file (default: Agents)</param>
    /// <returns>FileInfo containing metadata about the uploaded file</returns>
    public async Task<PersistentAgentFileInfo> UploadFileAsync(string filePath, PersistentAgentFilePurpose? purpose = null)
    {
        using var imageStream = File.OpenRead(filePath);
        return await _client.Files.UploadFileAsync(imageStream, purpose ?? PersistentAgentFilePurpose.Agents, filePath);
    }

    /// <summary>
    /// Upload a stream to Azure AI Agents for use in conversations
    /// </summary>
    /// <param name="stream">Stream to upload</param>
    /// <param name="fileName">Name for the file</param>
    /// <param name="purpose">Purpose of the file (default: Agents)</param>
    /// <returns>FileInfo containing metadata about the uploaded file</returns>
    public async Task<PersistentAgentFileInfo> UploadStreamAsync(Stream stream, string fileName, PersistentAgentFilePurpose? purpose = null)
    {
        return await _client.Files.UploadFileAsync(stream, purpose ?? PersistentAgentFilePurpose.Agents, fileName);
    }

    /// <summary>
    /// Send a text message to the agent and get streaming responses
    /// </summary>
    /// <param name="message">Text message to send</param>
    /// <returns>Async enumerable of chat message responses</returns>
    public async IAsyncEnumerable<ChatMessageContent> InvokeAsync(string message)
    {
        if (_agent == null || _thread == null)
            throw new InvalidOperationException("Agent must be initialized before invoking. Call InitializeAsync() first.");

        #pragma warning disable SKEXP0110
        var chatMessage = new ChatMessageContent(AuthorRole.User, message);
        #pragma warning restore SKEXP0110

        await foreach (var response in _agent.InvokeAsync(chatMessage, _thread))
        {
            yield return response;
        }
    }

    /// <summary>
    /// Send a message with file references to the agent and get streaming responses
    /// </summary>
    /// <param name="textMessage">Text portion of the message</param>
    /// <param name="fileInfos">File information objects to include in the message</param>
    /// <returns>Async enumerable of chat message responses</returns>
    public async IAsyncEnumerable<ChatMessageContent> InvokeWithFilesAsync(string textMessage, params PersistentAgentFileInfo[] fileInfos)
    {
        if (_agent == null || _thread == null)
            throw new InvalidOperationException("Agent must be initialized before invoking. Call InitializeAsync() first.");

        var contentItems = new ChatMessageContentItemCollection();
        contentItems.Add(new TextContent(textMessage));

        foreach (var fileInfo in fileInfos)
        {
            #pragma warning disable SKEXP0110
            contentItems.Add(new FileReferenceContent(fileInfo.Id));
            #pragma warning restore SKEXP0110
        }

        #pragma warning disable SKEXP0110
        var chatMessage = new ChatMessageContent(AuthorRole.User, items: contentItems);
        #pragma warning restore SKEXP0110

        await foreach (var response in _agent.InvokeAsync(chatMessage, _thread))
        {
            yield return response;
        }
    }

    /// <summary>
    /// Get the current thread for advanced scenarios
    /// </summary>
    /// <returns>The current AzureAIAgentThread</returns>
    
    #pragma warning disable SKEXP0110
    protected AzureAIAgentThread? GetThread() => _thread;

    /// <summary>
    /// Get the current agent for advanced scenarios
    /// </summary>
    /// <returns>The current AzureAIAgent</returns>
    
    #pragma warning disable SKEXP0110
    protected AzureAIAgent? GetAgent() => _agent;

    /// <summary>
    /// Clean up resources
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Clean up resources
    /// </summary>
    /// <param name="disposing">Whether disposing is in progress</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            // AzureAIAgentThread and AzureAIAgent don't implement IDisposable in this version
            // Just set them to null for cleanup
            _thread = null;
            _agent = null;
            _disposed = true;
        }
    }
}