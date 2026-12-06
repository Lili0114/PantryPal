using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using PantryPal.Application.AI;
using PantryPal.Infrastructure.AI;
using Xunit;

namespace PantryPal.Tests.UnitTests;

public sealed class AIProviderTests
{
    private static IConfiguration Config => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["AI:ApiKey"] = "test-not-a-real-key", ["AI:Model"] = "test-model" }).Build();
    private static AIRequest Request => new("Use only read tools.", "What is in my kitchen?",
        [new AITool("search_inventory", "Read inventory", JsonSerializer.Deserialize<JsonElement>("{\"type\":\"object\",\"properties\":{},\"additionalProperties\":false}"))]);

    [Fact]
    public async Task Openai_executes_a_read_tool_then_returns_the_answer()
    {
        var handler = new FakeHttpHandler(
            """{"output":[{"type":"function_call","name":"search_inventory","arguments":"{}","call_id":"call_1"}]}""",
            """{"output":[{"type":"message","role":"assistant","content":[{"type":"output_text","text":"You have spinach."}]}]}""");
        var provider = new OpenAIProvider(new HttpClient(handler), Config);
        var response = await provider.GenerateResponseAsync(Request, call => Task.FromResult("{\"spinach\":200}"), CancellationToken.None);
        Assert.Equal("You have spinach.", response.Text);
        Assert.Equal(1, response.ToolCalls);
        Assert.Contains("function_call_output", handler.Bodies[1]);
        Assert.Contains("\"store\":false", handler.Bodies[0]);
    }
    [Fact]
    public async Task Gemini_preserves_tool_parts_and_returns_the_answer()
    {
        var handler = new FakeHttpHandler(
            """{"candidates":[{"content":{"role":"model","parts":[{"functionCall":{"name":"search_inventory","args":{},"id":"call1"},"thoughtSignature":"signature"}]}}]}""",
            """{"candidates":[{"content":{"role":"model","parts":[{"text":"You have spinach."}]}}]}""");
        var provider = new GeminiProvider(new HttpClient(handler), Config);
        var response = await provider.GenerateResponseAsync(Request, call => Task.FromResult("{\"spinach\":200}"), CancellationToken.None);
        Assert.Equal("You have spinach.", response.Text);
        Assert.Equal(1, response.ToolCalls);
        Assert.Contains("thoughtSignature", handler.Bodies[1]);
        Assert.Contains("functionResponse", handler.Bodies[1]);
    }
    [Fact]
    public async Task Provider_outage_returns_a_safe_application_error()
    {
        var provider = new OpenAIProvider(new HttpClient(new FakeHttpHandler { Status = HttpStatusCode.TooManyRequests }), Config);
        var exception = await Assert.ThrowsAsync<AIUnavailableException>(() => provider.GenerateResponseAsync(Request, _ => Task.FromResult("{}"), CancellationToken.None));
        Assert.Contains("429", exception.Message);
        Assert.DoesNotContain("test-not-a-real-key", exception.Message);
    }
    [Fact]
    public async Task Repeated_tool_calls_stop_at_a_fixed_limit()
    {
        var body = """{"output":[{"type":"function_call","name":"search_inventory","arguments":"{}","call_id":"call_1"}]}""";
        var handler = new FakeHttpHandler(Enumerable.Repeat(body, 6).ToArray());
        var provider = new OpenAIProvider(new HttpClient(handler), Config);
        await Assert.ThrowsAsync<AIUnavailableException>(() => provider.GenerateResponseAsync(Request, _ => Task.FromResult("{}"), CancellationToken.None));
        Assert.Equal(5, handler.Bodies.Count);
    }
    [Fact]
    public async Task Disabled_provider_never_executes_a_tool()
    {
        var called = false;
        await Assert.ThrowsAsync<AIUnavailableException>(() => new DisabledAIProvider().GenerateResponseAsync(Request,
            _ => { called = true; return Task.FromResult("{}"); }, CancellationToken.None));
        Assert.False(called);
    }
    private sealed class FakeHttpHandler(params string[] responses) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];
        public HttpStatusCode Status { get; init; } = HttpStatusCode.OK;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(Status) { Content = new StringContent(responses.Length > 0 ? responses[Bodies.Count - 1] : "{}", Encoding.UTF8, "application/json") };
        }
    }
}
