namespace GroundsForSupport.Server.Users;

public sealed class User
{
  public int Id { get; init; }
  public required string GitHubId { get; init; }
  public required string GitHubUsername { get; init; }
  public required string Role { get; init; }
  public long CreatedAtUnix { get; init; }
}