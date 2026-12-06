using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using PantryPal.Application.AI;

namespace PantryPal.Infrastructure.AI;

public sealed class DisabledAIProvider : IAIProvider
{
    public bool IsEnabled => false;
    public string Name => "Disabled";
    public string Model => "";
    public Task<AIResponse> GenerateResponseAsync(AIRequest request, Func<AIToolCall, Task<string>> executeTool, CancellationToken cancellationToken)
        => throw new AIUnavailableException("Cloud AI is disabled. Your kitchen stays local; use pantry matching and meal planning without AI.");
    public Task<JsonElement> GenerateStructuredResponseAsync(string instructions, string message, JsonElement schema, CancellationToken cancellationToken)
        => throw new AIUnavailableException("Cloud AI is disabled.");
}

public abstract class HttpAIProvider(HttpClient client, IConfiguration configuration) : IAIProvider
{
    protected readonly HttpClient Client = client;
    protected string ApiKey => configuration["AI:ApiKey"] ?? "";
    public bool IsEnabled => !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(Model);
    public abstract string Name { get; }
    public string Model => configuration["AI:Model"] ?? "";
    protected async Task<JsonNode> Send(string url, JsonNode payload, CancellationToken cancellationToken)
    {
        if (!IsEnabled) throw new AIUnavailableException("Configure a model and API key on the backend to enable AI.");
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) };
        if (Name == "OpenAI") request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ApiKey);
        else request.Headers.Add("x-goog-api-key", ApiKey);
        using var response = await Client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) throw new AIUnavailableException($"{Name} is unavailable (HTTP {(int)response.StatusCode}). No kitchen data was changed.");
        return await response.Content.ReadFromJsonAsync<JsonNode>(cancellationToken) ?? throw new AIUnavailableException("The provider returned an empty response.");
    }
    protected static JsonNode Node(object value) => JsonSerializer.SerializeToNode(value)!;
    public abstract Task<AIResponse> GenerateResponseAsync(AIRequest request, Func<AIToolCall, Task<string>> executeTool, CancellationToken cancellationToken);
    public abstract Task<JsonElement> GenerateStructuredResponseAsync(string instructions, string message, JsonElement schema, CancellationToken cancellationToken);
}

public sealed class OpenAIProvider(HttpClient client, IConfiguration configuration) : HttpAIProvider(client, configuration)
{
    public override string Name => "OpenAI";
    private const string Endpoint = "https://api.openai.com/v1/responses";
    public override async Task<AIResponse> GenerateResponseAsync(AIRequest request, Func<AIToolCall, Task<string>> executeTool, CancellationToken cancellationToken)
    {
        var input = new JsonArray(Node(new { role = "user", content = request.Message }));
        var tools = request.Tools.Select(tool => new { type = "function", name = tool.Name, description = tool.Description, parameters = tool.Parameters, strict = true }).ToArray();
        var count = 0;
        for (var turn = 0; turn < 5; turn++)
        {
            var response = await Send(Endpoint, Node(new { model = Model, instructions = request.Instructions, input,
                tools, store = false, max_output_tokens = 2000, parallel_tool_calls = false }), cancellationToken);
            var output = response["output"]?.AsArray() ?? throw new AIUnavailableException("Invalid provider response.");
            var text = new List<string>();
            var called = false;
            foreach (var item in output)
            {
                if (item == null) continue;
                input.Add(item.DeepClone());
                if (item["type"]?.GetValue<string>() == "function_call")
                {
                    if (++count > 8) throw new AIUnavailableException("Tool-call limit reached. Please ask a more focused question.");
                    called = true;
                    var result = await executeTool(new(item["name"]!.GetValue<string>(), item["arguments"]!.GetValue<string>()));
                    input.Add(Node(new { type = "function_call_output", call_id = item["call_id"]!.GetValue<string>(), output = result }));
                }
                else if (item["type"]?.GetValue<string>() == "message")
                    foreach (var content in item["content"]!.AsArray())
                        if (content?["type"]?.GetValue<string>() == "output_text") text.Add(content["text"]!.GetValue<string>());
            }
            if (!called) return new(string.Join("\n", text), Name, Model, count);
        }
        throw new AIUnavailableException("Assistant step limit reached. No kitchen data was changed.");
    }
    public override async Task<JsonElement> GenerateStructuredResponseAsync(string instructions, string message, JsonElement schema, CancellationToken cancellationToken)
    {
        var response = await Send(Endpoint, Node(new { model = Model, instructions, input = message, store = false, max_output_tokens = 4000,
            text = new { format = new { type = "json_schema", name = "recipe_proposal", strict = true, schema } } }), cancellationToken);
        var text = response["output"]!.AsArray().Where(item => item?["type"]?.GetValue<string>() == "message")
            .SelectMany(item => item!["content"]!.AsArray()).FirstOrDefault(item => item?["type"]?.GetValue<string>() == "output_text")?["text"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(text)) throw new AIUnavailableException("The provider could not generate a recipe.");
        return JsonSerializer.Deserialize<JsonElement>(text);
    }
}

public sealed class GeminiProvider(HttpClient client, IConfiguration configuration) : HttpAIProvider(client, configuration)
{
    public override string Name => "Gemini";
    private string Endpoint => $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(Model)}:generateContent";
    public override async Task<AIResponse> GenerateResponseAsync(AIRequest request, Func<AIToolCall, Task<string>> executeTool, CancellationToken cancellationToken)
    {
        var contents = new JsonArray(Node(new { role = "user", parts = new[] { new { text = request.Message } } }));
        var declarations = request.Tools.Select(tool => new { name = tool.Name, description = tool.Description, parametersJsonSchema = tool.Parameters }).ToArray();
        var count = 0;
        for (var turn = 0; turn < 5; turn++)
        {
            var response = await Send(Endpoint, Node(new { systemInstruction = new { parts = new[] { new { text = request.Instructions } } },
                contents, tools = new[] { new { functionDeclarations = declarations } }, generationConfig = new { maxOutputTokens = 2000 } }), cancellationToken);
            var content = response["candidates"]?[0]?["content"] ?? throw new AIUnavailableException("The provider returned no content.");
            contents.Add(content.DeepClone());
            var parts = content["parts"]!.AsArray();
            var results = new JsonArray();
            foreach (var part in parts.Where(part => part?["functionCall"] != null))
            {
                if (++count > 8) throw new AIUnavailableException("Tool-call limit reached.");
                var call = part!["functionCall"]!;
                var name = call["name"]!.GetValue<string>();
                var result = await executeTool(new(name, call["args"]?.ToJsonString() ?? "{}"));
                var functionResponse = new JsonObject { ["name"] = name, ["response"] = new JsonObject { ["result"] = JsonNode.Parse(result) } };
                if (call["id"] != null) functionResponse["id"] = call["id"]!.DeepClone();
                results.Add(new JsonObject { ["functionResponse"] = functionResponse });
            }
            if (results.Count == 0) return new(string.Join("\n", parts.Where(part => part?["text"] != null).Select(part => part!["text"]!.GetValue<string>())), Name, Model, count);
            contents.Add(new JsonObject { ["role"] = "user", ["parts"] = results });
        }
        throw new AIUnavailableException("Assistant step limit reached. No kitchen data was changed.");
    }
    public override async Task<JsonElement> GenerateStructuredResponseAsync(string instructions, string message, JsonElement schema, CancellationToken cancellationToken)
    {
        var response = await Send(Endpoint, Node(new { systemInstruction = new { parts = new[] { new { text = instructions } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = message } } } },
            generationConfig = new { maxOutputTokens = 4000, responseMimeType = "application/json", responseJsonSchema = schema } }), cancellationToken);
        var text = response["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(text)) throw new AIUnavailableException("The provider returned no recipe.");
        return JsonSerializer.Deserialize<JsonElement>(text);
    }
}
