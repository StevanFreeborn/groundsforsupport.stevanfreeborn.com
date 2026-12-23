using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace GroundsForSupport.Server.Auth;

public static class AuthEndpoints
{
  public static IEndpointConventionBuilder MapAuthEndpoints(this WebApplication app)
  {
    var group = app.MapGroup("/auth").WithTags("Auth");

    group.MapGet("/login", LoginHandler);
    group.MapGet("/callback", CallbackHandler);
    group.MapPost("/logout", (Delegate)LogoutHandler);
    group.MapGet("/me", MeHandler).RequireAuthorization();

    return group;
  }

  private static IResult LoginHandler()
  {
    return Results.Challenge(
      new AuthenticationProperties
      {
        RedirectUri = "/auth/callback"
      },
      ["GitHub"]
    );
  }

  private static async Task<IResult> CallbackHandler(
    HttpContext context,
    [FromServices] IUserService userService,
    [FromServices] ILogger<Program> logger,
    CancellationToken ct
  )
  {
    var result = await context.AuthenticateAsync("External");

    if (result is null || !result.Succeeded)
    {
      logger.LogError("External authentication failed: {Result}", result);
      return Results.Redirect("/?error=auth_failed");
    }

    var externalUser = result.Principal;
    if (externalUser is null)
    {
      return Results.Redirect("/?error=auth_failed");
    }

    var githubId = externalUser.FindFirstValue(ClaimTypes.NameIdentifier);
    var username = externalUser.FindFirstValue(ClaimTypes.Name)
      ?? externalUser.FindFirstValue("urn:github:login");

    if (string.IsNullOrEmpty(githubId) || string.IsNullOrEmpty(username))
    {
      logger.LogError("GitHub claims missing. GitHubId: {GitHubId}, Username: {Username}", githubId, username);
      return Results.Redirect("/?error=auth_failed");
    }

    var user = await userService.GetOrCreateUserAsync(githubId, username, ct);
    if (user is null)
    {
      logger.LogError("Failed to create or get user for GitHubId: {GitHubId}", githubId);
      return Results.Redirect("/?error=user_creation_failed");
    }

    var claims = new List<Claim>
    {
      new(ClaimTypes.NameIdentifier, user.Id.ToString()),
      new("GitHubId", githubId),
      new(ClaimTypes.Name, username),
      new(ClaimTypes.Role, user.Role),
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await context.SignInAsync(
      CookieAuthenticationDefaults.AuthenticationScheme,
      principal,
      new AuthenticationProperties
      {
        IsPersistent = true,
      }
    );

    await context.SignOutAsync("External");

    return Results.Redirect("/?login=success");
  }

  private static async Task<IResult> LogoutHandler(HttpContext context)
  {
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok(new { message = "Logged out successfully" });
  }

  private static IResult MeHandler(HttpContext context)
  {
    if (context.User.Identity?.IsAuthenticated != true)
    {
      return Results.Unauthorized();
    }

    var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
    var username = context.User.FindFirstValue(ClaimTypes.Name);
    var role = context.User.FindFirstValue(ClaimTypes.Role);

    if (
      !int.TryParse(userId, out var parsedUserId)
      || string.IsNullOrEmpty(username)
      || string.IsNullOrEmpty(role)
    )
    {
      return Results.Unauthorized();
    }

    return Results.Ok(new
    {
      userId = parsedUserId,
      username,
      role,
      isAdmin = role == "Admin",
    });
  }
}