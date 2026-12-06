using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Xunit;

namespace PantryPal.Tests.IntegrationTests;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PANTRYPAL_TEST_CONNECTION")))
            Skip = "Set PANTRYPAL_TEST_CONNECTION to a dedicated database ending in _tests, or run scripts/test.sh.";
    }
}

public sealed class KitchenFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = Environment.GetEnvironmentVariable("PANTRYPAL_TEST_CONNECTION")!;
        if (!new NpgsqlConnectionStringBuilder(connection).Database!.EndsWith("_tests", StringComparison.Ordinal))
            throw new InvalidOperationException("Integration tests must use a separate database ending in _tests.");
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Kitchen"] = connection, ["Database:AutoMigrate"] = "true", ["AI:Provider"] = "Disabled"
        }));
    }
}

public sealed class KitchenApiTests : IClassFixture<KitchenFactory>
{
    private readonly KitchenFactory factory;
    public KitchenApiTests(KitchenFactory factory) => this.factory = factory;
    private static async Task Csrf(HttpClient client)
    {
        var response = await client.GetAsync("/api/auth/csrf");
        response.EnsureSuccessStatusCode();
        var cookie = response.Headers.GetValues("Set-Cookie").First(value => value.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", Uri.UnescapeDataString(cookie.Split(';')[0]["XSRF-TOKEN=".Length..]));
    }
    private async Task<HttpClient> User(bool seed = true)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://localhost"), HandleCookies = true });
        await Csrf(client);
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email = $"test-{Guid.NewGuid():N}@example.test", password = "KitchenTest123!", displayName = "Test cook" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        await Csrf(client);
        if (seed) (await client.PostAsJsonAsync("/api/users/sample-data", new { })).EnsureSuccessStatusCode();
        return client;
    }
    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, text);
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    [PostgreSqlFact]
    public async Task Unauthenticated_inventory_is_rejected()
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/pantry/items")).StatusCode);
    }
    [PostgreSqlFact]
    public async Task Mutation_without_csrf_is_rejected()
    {
        using var client = await User(false);
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/shopping-lists", new { name = "No CSRF" })).StatusCode);
    }
    [PostgreSqlFact]
    public async Task Users_cannot_read_edit_or_consume_other_users_batches()
    {
        using var owner = await User();
        using var other = await User(false);
        var inventory = await Json(await owner.GetAsync("/api/pantry/items"));
        var item = inventory.GetProperty("items")[0];
        var id = item.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/pantry/items/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/pantry/items/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"/api/pantry/items/{id}/consume", new { quantity = 1, unit = "g" })).StatusCode);
        var othersInventory = await Json(await other.GetAsync("/api/pantry/items"));
        Assert.Equal(0, othersInventory.GetProperty("total").GetInt32());
    }
    [PostgreSqlFact]
    public async Task Cross_user_ingredient_reference_is_rejected()
    {
        using var owner = await User();
        using var other = await User(false);
        var ingredient = (await Json(await owner.GetAsync("/api/ingredients")))[0].GetProperty("id").GetString();
        var location = (await Json(await other.GetAsync("/api/locations")))[0].GetProperty("id").GetString();
        var response = await other.PostAsJsonAsync("/api/pantry/items", new { ingredientId = ingredient, storageLocationId = location,
            quantity = 1, unit = "g", purchaseDate = "2026-12-01", expirationDate = (string?)null });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
    [PostgreSqlFact]
    public async Task Concurrent_consumption_cannot_make_inventory_negative()
    {
        using var client = await User();
        var inventory = await Json(await client.GetAsync("/api/pantry/items"));
        var item = inventory.GetProperty("items").EnumerateArray().First(item => item.GetProperty("name").GetString() == "Baby spinach");
        var path = $"/api/pantry/items/{item.GetProperty("id").GetString()}/consume";
        var responses = await Task.WhenAll(client.PostAsJsonAsync(path, new { quantity = 150, unit = "g" }), client.PostAsJsonAsync(path, new { quantity = 150, unit = "g" }));
        Assert.Single(responses, response => response.IsSuccessStatusCode);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.BadRequest);
        var updated = await Json(await client.GetAsync($"/api/pantry/items/{item.GetProperty("id").GetString()}"));
        Assert.Equal(50, updated.GetProperty("quantity").GetDecimal());
        var history = await Json(await client.GetAsync("/api/pantry/transactions"));
        Assert.Single(history.GetProperty("items").EnumerateArray(), entry => entry.GetProperty("type").GetString() == "Consumed");
    }
    [PostgreSqlFact]
    public async Task Repeated_purchase_creates_only_one_batch()
    {
        using var client = await User();
        var list = (await Json(await client.GetAsync("/api/shopping-lists")))[0];
        var item = list.GetProperty("items").EnumerateArray().First(item => item.GetProperty("ingredientId").ValueKind == JsonValueKind.String);
        var location = (await Json(await client.GetAsync("/api/locations")))[0].GetProperty("id").GetString();
        var path = $"/api/shopping-lists/{list.GetProperty("id").GetString()}/items/{item.GetProperty("id").GetString()}/purchase";
        var input = new { addToPantry = true, storageLocationId = location, expirationDate = (string?)null };
        (await client.PostAsJsonAsync(path, input)).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync(path, input)).EnsureSuccessStatusCode();
        var pantry = await Json(await client.GetAsync("/api/pantry/items"));
        Assert.Equal(13, pantry.GetProperty("total").GetInt32());
    }
    [PostgreSqlFact]
    public async Task Stale_batch_edits_are_conflicts()
    {
        using var client = await User();
        var batch = (await Json(await client.GetAsync("/api/pantry/items"))).GetProperty("items")[0];
        var path = $"/api/pantry/items/{batch.GetProperty("id").GetString()}";
        (await client.PutAsJsonAsync(path, batch)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync(path, batch)).StatusCode);
    }
    [PostgreSqlFact]
    public async Task Tokens_are_read_only_and_revocable()
    {
        using var owner = await User();
        var token = await Json(await owner.PostAsJsonAsync("/api/auth/tokens", new { name = "Test MCP" }));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token.GetProperty("token").GetString());
        (await client.GetAsync("/api/pantry/items")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/shopping-lists", new { name = "Forbidden" })).StatusCode);
        (await owner.DeleteAsync($"/api/auth/tokens/{token.GetProperty("id").GetString()}")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/pantry/items")).StatusCode);
    }
    [PostgreSqlFact]
    public async Task Disabled_ai_does_not_affect_core_features()
    {
        using var client = await User();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.PostAsJsonAsync("/api/ai/chat", new { message = "What's in my pantry?" })).StatusCode);
        (await client.GetAsync("/api/recipes/matches")).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/shopping-lists", new { name = "Still works" })).EnsureSuccessStatusCode();
    }
    [PostgreSqlFact]
    public async Task Delete_retains_inventory_audit_history()
    {
        using var client = await User();
        var batch = (await Json(await client.GetAsync("/api/pantry/items"))).GetProperty("items")[0];
        (await client.DeleteAsync($"/api/pantry/items/{batch.GetProperty("id").GetString()}")).EnsureSuccessStatusCode();
        var history = await Json(await client.GetAsync("/api/pantry/transactions"));
        Assert.Contains(history.GetProperty("items").EnumerateArray(), entry => entry.GetProperty("type").GetString() == "Removed");
    }

    [PostgreSqlFact]
    public async Task Null_recipe_lines_are_validation_errors()
    {
        using var client = await User(false);
        var response = await client.PostAsJsonAsync("/api/recipes", new { name = "Invalid recipe", description = "", category = "Dinner",
            servings = 2, preparationTimeMinutes = 15, instructions = "Cook.", ingredients = new object?[] { null } });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await Json(await client.GetAsync("/api/recipes"))).EnumerateArray());
    }

    [PostgreSqlFact]
    public async Task Null_meals_are_validation_errors()
    {
        using var client = await User(false);
        var response = await client.PostAsJsonAsync("/api/meal-plans", new { name = "Invalid plan", startDate = "2026-12-07",
            endDate = "2026-12-13", items = new object?[] { null } });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await Json(await client.GetAsync("/api/meal-plans"))).EnumerateArray());
    }

    [PostgreSqlFact]
    public async Task Tiny_scaled_shortages_generate_positive_purchasable_quantities()
    {
        using var client = await User(false);
        var ingredient = await Json(await client.PostAsJsonAsync("/api/ingredients", new { name = "Spice", category = "Other", defaultUnit = "g" }));
        var recipe = await Json(await client.PostAsJsonAsync("/api/recipes", new { name = "Small serving", description = "", category = "Dinner",
            servings = 100, preparationTimeMinutes = 5, instructions = "Mix.", ingredients = new[] {
                new { ingredientId = ingredient.GetProperty("id").GetGuid(), quantity = 0.000001m, unit = "g" } } }));
        var list = await Json(await client.PostAsJsonAsync("/api/shopping-lists/generate", new {
            recipeId = recipe.GetProperty("id").GetGuid(), servings = 1, name = "Small shortage" }));
        var item = Assert.Single(list.GetProperty("items").EnumerateArray());
        Assert.Equal(0.000001m, item.GetProperty("quantity").GetDecimal());
        var location = (await Json(await client.GetAsync("/api/locations")))[0].GetProperty("id").GetGuid();
        var purchase = await client.PostAsJsonAsync($"/api/shopping-lists/{list.GetProperty("id").GetGuid()}/items/{item.GetProperty("id").GetGuid()}/purchase",
            new { addToPantry = true, storageLocationId = location });
        purchase.EnsureSuccessStatusCode();
    }

    [PostgreSqlFact]
    public async Task Recipes_plans_and_lists_cannot_be_modified_by_another_user()
    {
        using var owner = await User();
        using var other = await User(false);
        foreach (var resource in new[] { "recipes", "meal-plans", "shopping-lists" })
        {
            var item = (await Json(await owner.GetAsync($"/api/{resource}")))[0];
            var path = $"/api/{resource}/{item.GetProperty("id").GetGuid()}";
            Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync(path)).StatusCode);
            Assert.Empty((await Json(await other.GetAsync($"/api/{resource}"))).EnumerateArray());
        }
    }
}
