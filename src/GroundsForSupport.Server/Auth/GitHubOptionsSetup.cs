using Microsoft.Extensions.Options;

namespace GroundsForSupport.Server.Auth;

public sealed class GitHubOptionsSetup : IConfigureOptions<GitHubOptions>
{
  private const string SectionName = nameof(GitHubOptions);
  private readonly IConfiguration _configuration;

  public GitHubOptionsSetup(IConfiguration configuration)
  {
    _configuration = configuration;
  }

  public void Configure(GitHubOptions options)
  {
    _configuration.GetSection(SectionName).Bind(options);
  }
}