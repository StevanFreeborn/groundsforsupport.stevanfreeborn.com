using System.Net;
using System.Net.Http.Json;

using GroundsForSupport.Server.Tests.Integration.Infra;

using Microsoft.AspNetCore.Mvc.Testing;

namespace GroundsForSupport.Server.Tests.Integration;

public sealed class AuthEndpointTests(TestApi api) : IClassFixture<TestApi>
{
  private readonly TestApi _api = api;

  [Fact]
  public async Task GetMe_WhenNotAuthenticated_ReturnsUnauthorized()
  {
    var client = _api.CreateClient();

    var response = await client.GetAsync("/auth/me", TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
  }

  [Fact]
  public async Task GetMe_WhenAuthenticatedAsAdmin_ReturnsAdminUser()
  {
    using var factory = _api.WithAuthenticatedUser(42, "testadmin", "Admin");
    var client = factory.CreateClient();

    var response = await client.GetAsync("/auth/me", TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.OK);
    var payload = await response.Content.ReadFromJsonAsync<MeResponse>(TestContext.Current.CancellationToken);
    payload.Should().NotBeNull();
    payload!.UserId.Should().Be(42);
    payload.Username.Should().Be("testadmin");
    payload.Role.Should().Be("Admin");
    payload.IsAdmin.Should().BeTrue();
  }

  [Fact]
  public async Task GetMe_WhenAuthenticatedAsUser_ReturnsNonAdminUser()
  {
    using var factory = _api.WithAuthenticatedUser(7, "regularuser", "User");
    var client = factory.CreateClient();

    var response = await client.GetAsync("/auth/me", TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.OK);
    var payload = await response.Content.ReadFromJsonAsync<MeResponse>(TestContext.Current.CancellationToken);
    payload.Should().NotBeNull();
    payload!.UserId.Should().Be(7);
    payload.Username.Should().Be("regularuser");
    payload.Role.Should().Be("User");
    payload.IsAdmin.Should().BeFalse();
  }

  [Fact]
  public async Task PostLogout_ReturnsOk()
  {
    var client = _api.CreateClient();

    var response = await client.PostAsync("/auth/logout", null, TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.OK);
    var payload = await response.Content.ReadFromJsonAsync<LogoutResponse>(TestContext.Current.CancellationToken);
    payload.Should().NotBeNull();
    payload!.Message.Should().Be("Logged out successfully");
  }

  [Fact]
  public async Task GetLogin_RedirectsToGitHubOAuth()
  {
    var client = _api.CreateClient(new WebApplicationFactoryClientOptions
    {
      AllowAutoRedirect = false,
    });

    var response = await client.GetAsync("/auth/login", TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.Found);
    response.Headers.Location.Should().NotBeNull();
    response.Headers.Location!.ToString().Should().StartWith("https://github.com/login/oauth/authorize");
  }

  private sealed record MeResponse(int UserId, string Username, string Role, bool IsAdmin);
  private sealed record LogoutResponse(string Message);
}