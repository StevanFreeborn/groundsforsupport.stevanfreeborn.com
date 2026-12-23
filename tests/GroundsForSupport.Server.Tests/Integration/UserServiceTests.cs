using GroundsForSupport.Server.Auth;
using GroundsForSupport.Server.Data;
using GroundsForSupport.Server.Tests.Integration.Infra;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GroundsForSupport.Server.Tests.Integration;

public sealed class UserServiceTests : IClassFixture<TestApi>
{
  private readonly TestApi _api;
  private readonly IServiceProvider _services;

  public UserServiceTests(TestApi api)
  {
    _api = api;
    _services = _api.Services;
  }

  [Fact]
  public async Task GetOrCreateUserAsync_WhenUserDoesNotExist_ItShouldCreateNewUser()
  {
    using var scope = _services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<Context>();
    var adminOptions = scope.ServiceProvider.GetRequiredService<IOptions<AdminOptions>>();
    var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();

    var userService = new UserService(adminOptions, context, timeProvider);
    var githubId = Guid.NewGuid().ToString();

    var user = await userService.GetOrCreateUserAsync(githubId, "testuser", TestContext.Current.CancellationToken);

    user.Should().NotBeNull();
    user!.GitHubId.Should().Be(githubId);
    user.GitHubUsername.Should().Be("testuser");
    user.Role.Should().Be("User");
  }

  [Fact]
  public async Task GetOrCreateUserAsync_WhenUserInAdminList_ItShouldCreateUserWithAdminRole()
  {
    using var scope = _services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<Context>();
    var adminOptions = scope.ServiceProvider.GetRequiredService<IOptions<AdminOptions>>();
    var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();

    var userService = new UserService(adminOptions, context, timeProvider);
    var githubId = Guid.NewGuid().ToString();

    var user = await userService.GetOrCreateUserAsync(githubId, "testadmin", TestContext.Current.CancellationToken);

    user.Should().NotBeNull();
    user!.Role.Should().Be("Admin");
  }

  [Fact]
  public async Task GetOrCreateUserAsync_WhenUsernameIsCaseInsensitiveMatch_ItShouldAssignAdminRole()
  {
    using var scope = _services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<Context>();
    var adminOptions = scope.ServiceProvider.GetRequiredService<IOptions<AdminOptions>>();
    var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();

    var userService = new UserService(adminOptions, context, timeProvider);
    var githubId = Guid.NewGuid().ToString();

    var user = await userService.GetOrCreateUserAsync(githubId, "TESTADMIN", TestContext.Current.CancellationToken);

    user.Should().NotBeNull();
    user!.Role.Should().Be("Admin");
  }

  [Fact]
  public async Task GetOrCreateUserAsync_WhenUserExists_ItShouldReturnExistingUser()
  {
    using var scope = _services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<Context>();
    var adminOptions = scope.ServiceProvider.GetRequiredService<IOptions<AdminOptions>>();
    var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();

    var userService = new UserService(adminOptions, context, timeProvider);
    var githubId = Guid.NewGuid().ToString();

    var firstCall = await userService.GetOrCreateUserAsync(githubId, "firstname", TestContext.Current.CancellationToken);
    var secondCall = await userService.GetOrCreateUserAsync(githubId, "secondname", TestContext.Current.CancellationToken);

    secondCall.Should().NotBeNull();
    secondCall!.Id.Should().Be(firstCall!.Id);
    secondCall.GitHubUsername.Should().Be("secondname");
  }

  [Fact]
  public async Task GetOrCreateUserAsync_WhenExistingUserRoleChangesInConfig_ItShouldSyncRole()
  {
    using var scope = _services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<Context>();
    var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();
    var githubId = Guid.NewGuid().ToString();

    var nonAdminService = new UserService(
      Options.Create(new AdminOptions { AdminUsernames = [] }),
      context,
      timeProvider
    );
    var created = await nonAdminService.GetOrCreateUserAsync(githubId, "promoteduser", TestContext.Current.CancellationToken);
    created!.Role.Should().Be("User");

    var adminService = new UserService(
      Options.Create(new AdminOptions { AdminUsernames = ["promoteduser"] }),
      context,
      timeProvider
    );
    var promoted = await adminService.GetOrCreateUserAsync(githubId, "promoteduser", TestContext.Current.CancellationToken);
    promoted!.Role.Should().Be("Admin");

    var demoted = await nonAdminService.GetOrCreateUserAsync(githubId, "promoteduser", TestContext.Current.CancellationToken);
    demoted!.Role.Should().Be("User");
  }
}