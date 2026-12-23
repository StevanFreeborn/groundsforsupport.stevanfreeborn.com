namespace GroundsForSupport.Server.Auth;

public sealed class GitHubOptions
{
  public string ClientId { get; init; } = string.Empty;
  public string ClientSecret { get; init; } = string.Empty;
  public string CallbackPath { get; init; } = "/signin-github";
}