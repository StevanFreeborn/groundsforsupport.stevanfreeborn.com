using GroundsForSupport.Server.Users;

namespace GroundsForSupport.Server.Auth;

public interface IUserService
{
  Task<User?> GetOrCreateUserAsync(string githubId, string username, CancellationToken ct = default);
}