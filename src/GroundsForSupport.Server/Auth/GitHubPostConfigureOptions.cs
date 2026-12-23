using AspNet.Security.OAuth.GitHub;

using Microsoft.Extensions.Options;

namespace GroundsForSupport.Server.Auth;

public sealed class GitHubAuthenticationPostConfigureOptions : IPostConfigureOptions<GitHubAuthenticationOptions>
{
  private readonly GitHubOptions _gitHubOptions;

  public GitHubAuthenticationPostConfigureOptions(IOptions<GitHubOptions> gitHubOptions)
  {
    _gitHubOptions = gitHubOptions.Value;
  }

  public void PostConfigure(string? name, GitHubAuthenticationOptions options)
  {
    options.ClientId = _gitHubOptions.ClientId;
    options.ClientSecret = _gitHubOptions.ClientSecret;
    options.CallbackPath = _gitHubOptions.CallbackPath;
  }
}