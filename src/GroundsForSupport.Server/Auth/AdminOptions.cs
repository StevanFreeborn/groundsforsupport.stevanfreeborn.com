namespace GroundsForSupport.Server.Auth;

public sealed class AdminOptions
{
  public IReadOnlyCollection<string> AdminUsernames { get; init; } = [];
}