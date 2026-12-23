using Microsoft.Extensions.Options;

namespace GroundsForSupport.Server.Auth;

public sealed class AdminOptionsSetup : IConfigureOptions<AdminOptions>
{
  private const string SectionName = nameof(AdminOptions);
  private readonly IConfiguration _configuration;

  public AdminOptionsSetup(IConfiguration configuration)
  {
    _configuration = configuration;
  }

  public void Configure(AdminOptions options)
  {
    _configuration.GetSection(SectionName).Bind(options);
  }
}