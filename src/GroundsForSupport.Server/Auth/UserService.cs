using GroundsForSupport.Server.Data;
using GroundsForSupport.Server.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GroundsForSupport.Server.Auth;

internal sealed class UserService(
  IOptions<AdminOptions> adminOptions,
  Context context,
  TimeProvider timeProvider
) : IUserService
{
  public async Task<User?> GetOrCreateUserAsync(string githubId, string username, CancellationToken ct = default)
  {
    var isAdmin = adminOptions.Value.AdminUsernames.Contains(
      username,
      StringComparer.OrdinalIgnoreCase
    );

    var role = isAdmin ? "Admin" : "User";

    var existingUser = await context.Users.FirstOrDefaultAsync(u => u.GitHubId == githubId, ct);

    if (existingUser is not null)
    {
      var hasChanges = false;

      if (existingUser.GitHubUsername != username)
      {
        context.Entry(existingUser).Property(u => u.GitHubUsername).CurrentValue = username;
        hasChanges = true;
      }

      if (existingUser.Role != role)
      {
        context.Entry(existingUser).Property(u => u.Role).CurrentValue = role;
        hasChanges = true;
      }

      if (hasChanges)
      {
        await context.SaveChangesAsync(ct);
      }

      return existingUser;
    }

    var newUser = new User
    {
      GitHubId = githubId,
      GitHubUsername = username,
      Role = role,
      CreatedAtUnix = timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),
    };

    await context.Users.AddAsync(newUser, ct);
    await context.SaveChangesAsync(ct);

    return newUser;
  }
}