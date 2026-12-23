using GroundsForSupport.Server.Auth;
using GroundsForSupport.Server.Tests.Integration.Infra;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GroundsForSupport.Server.Tests.Integration;

public sealed class OptionsTests(TestApi api) : IClassFixture<TestApi>
{
  private readonly TestApi _api = api;

  [Fact]
  public void ConfigureGitHubOptions_WhenConfigProvided_ItShouldBindCorrectly()
  {
    var services = _api.Services;
    var githubOptions = services.GetRequiredService<IOptions<GitHubOptions>>().Value;

    githubOptions.Should().NotBeNull();
    githubOptions.ClientId.Should().Be("github-client-id");
    githubOptions.ClientSecret.Should().Be("github-client-secret");
    githubOptions.CallbackPath.Should().Be("/signin-github");
  }

  [Fact]
  public void ConfigureAdminOptions_WhenConfigProvided_ItShouldBindCorrectly()
  {
    var services = _api.Services;
    var adminOptions = services.GetRequiredService<IOptions<AdminOptions>>().Value;

    adminOptions.Should().NotBeNull();
    adminOptions.AdminUsernames.Should().Contain("testadmin");
  }
}