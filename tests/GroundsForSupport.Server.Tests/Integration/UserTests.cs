using GroundsForSupport.Server.Data;
using GroundsForSupport.Server.Tests.Integration.Infra;
using GroundsForSupport.Server.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GroundsForSupport.Server.Tests.Integration;

public sealed class UserTests(TestApi api) : IClassFixture<TestApi>
{
  private readonly TestApi _api = api;

  [Fact]
  public async Task AddUser_WhenUserIsValid_ItShouldPersistToDatabase()
  {
    await using var scope = _api.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<Context>();
    var githubId = Guid.NewGuid().ToString();

    var user = new User
    {
      GitHubId = githubId,
      GitHubUsername = "testuser",
      Role = "User",
      CreatedAtUnix = 1234567890,
    };

    await context.Users.AddAsync(user, TestContext.Current.CancellationToken);
    await context.SaveChangesAsync(TestContext.Current.CancellationToken);

    var persistedUser = await context.Users.FirstOrDefaultAsync(u => u.GitHubId == githubId, TestContext.Current.CancellationToken);

    persistedUser.Should().NotBeNull();
    persistedUser!.GitHubUsername.Should().Be("testuser");
    persistedUser.Role.Should().Be("User");
  }

  [Fact]
  public async Task AddUser_WhenUserIsAdmin_ItShouldPersistWithAdminRole()
  {
    await using var scope = _api.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<Context>();
    var githubId = Guid.NewGuid().ToString();

    var user = new User
    {
      GitHubId = githubId,
      GitHubUsername = "adminuser",
      Role = "Admin",
      CreatedAtUnix = 1234567890,
    };

    await context.Users.AddAsync(user, TestContext.Current.CancellationToken);
    await context.SaveChangesAsync(TestContext.Current.CancellationToken);

    var persistedUser = await context.Users.FirstOrDefaultAsync(u => u.GitHubId == githubId, TestContext.Current.CancellationToken);

    persistedUser.Should().NotBeNull();
    persistedUser!.Role.Should().Be("Admin");
  }

  [Fact]
  public async Task UpdateUser_WhenUserExists_ItShouldUpdateUsername()
  {
    await using var scope = _api.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<Context>();
    var githubId = Guid.NewGuid().ToString();

    var user = new User
    {
      GitHubId = githubId,
      GitHubUsername = "oldname",
      Role = "User",
      CreatedAtUnix = 1234567890,
    };

    await context.Users.AddAsync(user, TestContext.Current.CancellationToken);
    await context.SaveChangesAsync(TestContext.Current.CancellationToken);

    var persistedUser = await context.Users.FirstAsync(u => u.GitHubId == githubId, TestContext.Current.CancellationToken);
    context.Entry(persistedUser).Property(u => u.GitHubUsername).CurrentValue = "newname";
    await context.SaveChangesAsync(TestContext.Current.CancellationToken);

    var updatedUser = await context.Users.FirstAsync(u => u.GitHubId == githubId, TestContext.Current.CancellationToken);

    updatedUser.GitHubUsername.Should().Be("newname");
  }

  [Fact]
  public async Task AddUser_WhenDuplicateGitHubId_ItShouldThrowDbUpdateException()
  {
    await using var scope = _api.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<Context>();
    var githubId = Guid.NewGuid().ToString();

    await context.Users.AddAsync(
      new User
      {
        GitHubId = githubId,
        GitHubUsername = "firstuser",
        Role = "User",
        CreatedAtUnix = 1234567890,
      },
      TestContext.Current.CancellationToken
    );
    await context.SaveChangesAsync(TestContext.Current.CancellationToken);

    await context.Users.AddAsync(
      new User
      {
        GitHubId = githubId,
        GitHubUsername = "duplicateuser",
        Role = "User",
        CreatedAtUnix = 1234567891,
      },
      TestContext.Current.CancellationToken
    );

    var act = async () => await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    await act.Should().ThrowAsync<DbUpdateException>();
  }
}