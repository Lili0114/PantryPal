using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PantryPal.API.Authentication;
using PantryPal.Application;
using PantryPal.Application.AI;
using PantryPal.Application.Common;
using PantryPal.Domain.Entities;
using PantryPal.Domain.Rules;
using PantryPal.Infrastructure.AI;
using PantryPal.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, logger) => logger.ReadFrom.Configuration(context.Configuration).WriteTo.Console());
builder.Services.AddDbContext<KitchenDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("Kitchen")));
builder.Services.AddScoped<IKitchenDatabase>(services => services.GetRequiredService<KitchenDbContext>());
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<KitchenService>();
builder.Services.AddScoped<KitchenAssistantService>();
builder.Services.AddIdentityCore<AppUser>(options =>
{
    options.Password.RequiredLength = 10;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
}).AddEntityFrameworkStores<KitchenDbContext>().AddSignInManager();
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "KitchenAuth";
    options.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
}).AddPolicyScheme("KitchenAuth", "Cookie or read-only token", options => options.ForwardDefaultSelector = context =>
    context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? "ReadToken" : IdentityConstants.ApplicationScheme)
    .AddCookie(IdentityConstants.ApplicationScheme, options =>
    {
        options.Cookie.Name = "PantryPal.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
        options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
    }).AddScheme<AuthenticationSchemeOptions, ReadTokenHandler>("ReadToken", _ => { });
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "PantryPal.Antiforgery";
    options.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
var keyPath = builder.Configuration["DataProtection:Path"] ?? Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "../../.local/keys"));
Directory.CreateDirectory(keyPath);
if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(keyPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyPath)).SetApplicationName("PantryPal");
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(5), QueueLimit = 0 }));
    options.AddPolicy("ai", context => RateLimitPartition.GetFixedWindowLimiter(context.User.Identity?.Name ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddHttpClient<OpenAIProvider>(client => client.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHttpClient<GeminiProvider>(client => client.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddScoped<IAIProvider>(services => builder.Configuration["AI:Provider"] switch
{
    "OpenAI" => services.GetRequiredService<OpenAIProvider>(),
    "Gemini" => services.GetRequiredService<GeminiProvider>(),
    _ => new DisabledAIProvider()
});
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1_048_576);

var app = builder.Build();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "same-origin";
    context.Response.Headers["Cache-Control"] = "no-store";
    try { await next(context); }
    catch (Exception exception)
    {
        var status = exception switch
        {
            DomainException or AntiforgeryValidationException or System.Text.Json.JsonException or BadHttpRequestException => 400,
            UnauthorizedAccessException => 401,
            KeyNotFoundException => 404,
            DbUpdateConcurrencyException => 409,
            AIUnavailableException or HttpRequestException => 503,
            OperationCanceledException => 504,
            _ => 500
        };
        if (status == 500) app.Logger.LogError(exception, "Request failed: {Path}", context.Request.Path);
        var detail = status == 500 ? "Something went wrong. Try again, or check the local API log." : exception.Message;
        if (!context.Response.HasStarted) await Results.Problem(statusCode: status, title: status == 400 ? "Please check your input" : "Request could not be completed", detail: detail).ExecuteAsync(context);
    }
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method) && context.Request.Path.StartsWithSegments("/api"))
    {
        if (context.User.HasClaim("scope", "read")) { context.Response.StatusCode = 403; return; }
        await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context);
    }
    await next(context);
});
app.MapGet("/health", async (KitchenDbContext database) => await database.Database.CanConnectAsync()
    ? Results.Ok(new { Status = "healthy", Database = "connected" }) : Results.StatusCode(503));
app.MapOpenApi("/api/openapi/{documentName}.json");
app.MapGet("/api/auth/csrf", (HttpContext context, IAntiforgery antiforgery) =>
{
    var tokens = antiforgery.GetAndStoreTokens(context);
    context.Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
        { HttpOnly = false, SameSite = SameSiteMode.Strict, Secure = context.Request.IsHttps, Path = "/" });
    return Results.NoContent();
});
app.MapPost("/api/auth/register", async (RegisterInput input, UserManager<AppUser> users, SignInManager<AppUser> signIn, KitchenDbContext database) =>
{
    var email = KitchenService.Text(input.Email, "Email", 254);
    if (!System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email) throw new DomainException("Enter a valid email address.");
    KitchenService.Text(input.Password, "Password", 128);
    await using var transaction = await database.Database.BeginTransactionAsync();
    var user = new AppUser { Id = Guid.NewGuid(), Email = email, UserName = email, DisplayName = KitchenService.Text(input.DisplayName, "Name", 80) };
    var result = await users.CreateAsync(user, input.Password);
    if (!result.Succeeded) throw new DomainException(string.Join(" ", result.Errors.Select(error => error.Description)));
    await SampleKitchen.InitializeUser(database, user.Id);
    await transaction.CommitAsync();
    await signIn.SignInAsync(user, true);
    return Results.Ok(new { user.Id, user.Email, user.DisplayName });
}).RequireRateLimiting("auth");
app.MapPost("/api/auth/login", async (LoginInput input, UserManager<AppUser> users, SignInManager<AppUser> signIn) =>
{
    var email = KitchenService.Text(input.Email, "Email", 254);
    KitchenService.Text(input.Password, "Password", 128);
    var user = await users.FindByEmailAsync(email);
    var result = user == null ? SignInResult.Failed : await signIn.PasswordSignInAsync(user, input.Password, true, true);
    if (!result.Succeeded) return Results.Problem(statusCode: 401, detail: "Incorrect email or password, or the account is temporarily locked.");
    return Results.Ok(new { user!.Id, user.Email, user.DisplayName });
}).RequireRateLimiting("auth");

var api = app.MapGroup("/api").RequireAuthorization();
api.MapPost("/auth/logout", async (HttpContext context) => { await context.SignOutAsync(IdentityConstants.ApplicationScheme); return Results.NoContent(); });
api.MapPost("/auth/refresh", async (UserManager<AppUser> users, SignInManager<AppUser> signIn, ICurrentUser current) =>
{
    await signIn.RefreshSignInAsync(await users.FindByIdAsync(current.Id.ToString()) ?? throw new UnauthorizedAccessException());
    return Results.NoContent();
});
api.MapGet("/users/me", async (UserManager<AppUser> users, ICurrentUser current) =>
{
    var user = await users.FindByIdAsync(current.Id.ToString()) ?? throw new UnauthorizedAccessException();
    return new { user.Id, user.Email, user.DisplayName };
});
api.MapGet("/users/preferences", (KitchenService kitchen) => kitchen.GetPreferences());
api.MapPut("/users/preferences", (PreferencesInput input, KitchenService kitchen) => kitchen.SavePreferences(input));
api.MapPost("/users/sample-data", async (KitchenService kitchen, KitchenDbContext database) => await SampleKitchen.Seed(database, kitchen.UserId, await kitchen.Today()));
api.MapGet("/auth/tokens", (KitchenDbContext database, ICurrentUser current) => database.ApiTokens.AsNoTracking().Where(token => token.UserId == current.Id)
    .Select(token => new { token.Id, token.Name, token.ExpiresAt }).ToListAsync());
api.MapPost("/auth/tokens", async (NamedInput input, KitchenDbContext database, ICurrentUser current) =>
{
    var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    var record = new ApiToken { UserId = current.Id, Name = KitchenService.Text(input.Name, "Token name"), Hash = ReadTokenHandler.Hash(token), ExpiresAt = DateTimeOffset.UtcNow.AddDays(30) };
    database.ApiTokens.Add(record);
    await database.SaveChangesAsync();
    return new { record.Id, record.Name, Token = token, record.ExpiresAt, Scope = "read" };
});
api.MapDelete("/auth/tokens/{id:guid}", async (Guid id, KitchenDbContext database, ICurrentUser current) =>
{
    var token = await database.ApiTokens.FirstOrDefaultAsync(token => token.Id == id && token.UserId == current.Id) ?? throw new KeyNotFoundException("Not found.");
    database.ApiTokens.Remove(token); await database.SaveChangesAsync(); return Results.NoContent();
});
api.MapGet("/ingredients", (KitchenService kitchen) => kitchen.Ingredients());
api.MapPost("/ingredients", (IngredientInput input, KitchenService kitchen) => kitchen.SaveIngredient(input));
api.MapPut("/ingredients/{id:guid}", (Guid id, IngredientInput input, KitchenService kitchen) => kitchen.SaveIngredient(input, id));
api.MapDelete("/ingredients/{id:guid}", (Guid id, KitchenService kitchen) => kitchen.DeleteIngredient(id));
api.MapGet("/locations", (KitchenService kitchen) => kitchen.Locations());
api.MapPost("/locations", (LocationInput input, KitchenService kitchen) => kitchen.SaveLocation(input));
api.MapPut("/locations/{id:guid}", (Guid id, LocationInput input, KitchenService kitchen) => kitchen.SaveLocation(input, id));
api.MapDelete("/locations/{id:guid}", (Guid id, KitchenService kitchen) => kitchen.DeleteLocation(id));
api.MapGet("/pantry/items", (KitchenService kitchen, string? query, string? category, Guid? location, string? status, bool availableOnly = false, int page = 1, int pageSize = 100)
    => kitchen.Pantry(query, category, location, status, availableOnly, page, pageSize));
api.MapGet("/pantry/items/{id:guid}", (Guid id, KitchenService kitchen) => kitchen.GetPantryItem(id));
api.MapPost("/pantry/items", (PantryInput input, KitchenService kitchen) => kitchen.SavePantryItem(input));
api.MapPut("/pantry/items/{id:guid}", (Guid id, PantryInput input, KitchenService kitchen) => kitchen.SavePantryItem(input, id));
api.MapDelete("/pantry/items/{id:guid}", (Guid id, KitchenService kitchen) => kitchen.DeletePantryItem(id));
api.MapPost("/pantry/items/{id:guid}/consume", (Guid id, ConsumeInput input, KitchenService kitchen) => kitchen.ConsumeBatchIngredient(id, input));
api.MapPost("/pantry/ingredients/{id:guid}/consume", (Guid id, ConsumeInput input, KitchenService kitchen) => kitchen.Consume(id, input));
api.MapPost("/pantry/items/{id:guid}/discard", (Guid id, AdjustmentInput input, KitchenService kitchen) => kitchen.Discard(id, input));
api.MapGet("/pantry/expiring", (KitchenService kitchen, int daysAhead = 3) => kitchen.Expiring(daysAhead));
api.MapGet("/pantry/transactions", (KitchenService kitchen, int page = 1, int pageSize = 50) => kitchen.History(page, pageSize));
api.MapGet("/recipes", (KitchenService kitchen) => kitchen.Recipes());
api.MapGet("/recipes/matches", (KitchenService kitchen, int? servings, int? maxTime) => kitchen.Matches(servings, maxTime));
api.MapPost("/recipes/match", (KitchenService kitchen, int? servings, int? maxTime) => kitchen.Matches(servings, maxTime));
api.MapGet("/recipes/{id:guid}", (Guid id, KitchenService kitchen) => kitchen.GetRecipe(id));
api.MapPost("/recipes", (RecipeInput input, KitchenService kitchen) => kitchen.SaveRecipe(input));
api.MapPut("/recipes/{id:guid}", (Guid id, RecipeInput input, KitchenService kitchen) => kitchen.SaveRecipe(input, id));
api.MapDelete("/recipes/{id:guid}", (Guid id, KitchenService kitchen) => kitchen.DeleteRecipe(id));
api.MapPost("/recipes/{id:guid}/favorite", (Guid id, KitchenService kitchen) => kitchen.Favorite(id));
api.MapGet("/meal-plans", (KitchenService kitchen) => kitchen.MealPlans());
api.MapPost("/meal-plans", (MealPlanInput input, KitchenService kitchen) => kitchen.SaveMealPlan(input));
api.MapPut("/meal-plans/{id:guid}", (Guid id, MealPlanInput input, KitchenService kitchen) => kitchen.SaveMealPlan(input, id));
api.MapDelete("/meal-plans/{id:guid}", (Guid id, KitchenService kitchen) => kitchen.DeleteMealPlan(id));
api.MapGet("/shopping-lists", (KitchenService kitchen) => kitchen.ShoppingLists());
api.MapPost("/shopping-lists", (NamedInput input, KitchenService kitchen) => kitchen.CreateShoppingList(input.Name));
api.MapDelete("/shopping-lists/{id:guid}", (Guid id, KitchenService kitchen) => kitchen.DeleteShoppingList(id));
api.MapPost("/shopping-lists/generate", (GenerateShoppingInput input, KitchenService kitchen) => kitchen.GenerateShopping(input));
api.MapPost("/shopping-lists/{id:guid}/items", (Guid id, ShoppingInput input, KitchenService kitchen) => kitchen.SaveShoppingItem(id, input));
api.MapPut("/shopping-lists/{id:guid}/items/{itemId:guid}", (Guid id, Guid itemId, ShoppingInput input, KitchenService kitchen) => kitchen.SaveShoppingItem(id, input, itemId));
api.MapDelete("/shopping-lists/{id:guid}/items/{itemId:guid}", (Guid id, Guid itemId, KitchenService kitchen) => kitchen.DeleteShoppingItem(id, itemId));
api.MapPost("/shopping-lists/{id:guid}/items/{itemId:guid}/purchase", (Guid id, Guid itemId, PurchaseInput input, KitchenService kitchen) => kitchen.Purchase(id, itemId, input));
api.MapGet("/dashboard", (KitchenService kitchen) => kitchen.Dashboard());
api.MapGet("/insights", (KitchenService kitchen) => kitchen.Insights());
api.MapGet("/ai/settings", (KitchenAssistantService assistant) => assistant.Settings());
api.MapPost("/ai/chat", (ChatInput input, KitchenAssistantService assistant, CancellationToken cancellationToken) => assistant.Chat(input.Message, input.ConversationId, cancellationToken)).RequireRateLimiting("ai");
api.MapPost("/recipes/generate", (PromptInput input, KitchenAssistantService assistant, CancellationToken cancellationToken) => assistant.GenerateRecipe(input.Prompt, cancellationToken)).RequireRateLimiting("ai");
api.MapGet("/ai/conversations", (KitchenAssistantService assistant) => assistant.Conversations());
api.MapGet("/ai/conversations/{id:guid}", (Guid id, KitchenAssistantService assistant) => assistant.Conversation(id));
api.MapDelete("/ai/conversations/{id:guid}", (Guid id, KitchenAssistantService assistant) => assistant.DeleteConversation(id));

if (builder.Configuration.GetValue("Database:AutoMigrate", false))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<KitchenDbContext>().Database.MigrateAsync();
}
app.Run();

public record RegisterInput(string Email, string Password, string DisplayName);
public record LoginInput(string Email, string Password);
public record ChatInput(string Message, Guid? ConversationId);
public record PromptInput(string Prompt);
public partial class Program;
