using System.Text.Json;

namespace PantryPal.Application.AI;

public record AITool(string Name, string Description, JsonElement Parameters);
public record AIToolCall(string Name, string Arguments);
public record AIRequest(string Instructions, string Message, IReadOnlyList<AITool> Tools);
public record AIResponse(string Text, string Provider, string Model, int ToolCalls);

public interface IAIProvider
{
    bool IsEnabled { get; }
    string Name { get; }
    string Model { get; }
    Task<AIResponse> GenerateResponseAsync(AIRequest request, Func<AIToolCall, Task<string>> executeTool, CancellationToken cancellationToken);
    Task<JsonElement> GenerateStructuredResponseAsync(string instructions, string message, JsonElement schema, CancellationToken cancellationToken);
}

public sealed class AIUnavailableException(string message) : Exception(message);
