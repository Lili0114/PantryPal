using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PantryPal.Application.Common;
using PantryPal.Infrastructure.Persistence;

namespace PantryPal.API.Authentication;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid Id => Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new UnauthorizedAccessException("Sign in to continue.");
}

public sealed class ReadTokenHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder, KitchenDbContext database) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return AuthenticateResult.NoResult();
        var token = header[7..];
        if (token.Length is < 32 or > 200) return AuthenticateResult.Fail("Invalid token.");
        var hash = Hash(token);
        var record = await database.ApiTokens.AsNoTracking().FirstOrDefaultAsync(token => token.Hash == hash && token.ExpiresAt > DateTimeOffset.UtcNow);
        if (record == null) return AuthenticateResult.Fail("Invalid or expired token.");
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, record.UserId.ToString()), new Claim("scope", "read") }, Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }
}
