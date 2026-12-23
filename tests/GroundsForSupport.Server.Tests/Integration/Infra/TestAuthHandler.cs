using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GroundsForSupport.Server.Tests.Integration.Infra;

public sealed class TestAuthOptions : AuthenticationSchemeOptions
{
  public bool IsAuthenticated { get; set; }
  public int UserId { get; set; } = 1;
  public string Username { get; set; } = "testuser";
  public string Role { get; set; } = "User";
}

public sealed class TestAuthHandler(
  IOptionsMonitor<TestAuthOptions> options,
  ILoggerFactory logger,
  UrlEncoder encoder
) : AuthenticationHandler<TestAuthOptions>(options, logger, encoder)
{
  public const string SchemeName = "Test";

  protected override Task<AuthenticateResult> HandleAuthenticateAsync()
  {
    if (!Options.IsAuthenticated)
    {
      return Task.FromResult(AuthenticateResult.NoResult());
    }

    var claims = new List<Claim>
    {
      new(ClaimTypes.NameIdentifier, Options.UserId.ToString()),
      new(ClaimTypes.Name, Options.Username),
      new(ClaimTypes.Role, Options.Role),
    };

    var identity = new ClaimsIdentity(claims, SchemeName);
    var principal = new ClaimsPrincipal(identity);
    var ticket = new AuthenticationTicket(principal, SchemeName);

    return Task.FromResult(AuthenticateResult.Success(ticket));
  }
}