using System.Text;
using System.Text.Json;

using GroundsForSupport.Server.Auth;
using GroundsForSupport.Server.Data;
using GroundsForSupport.Server.Payments.Stripe;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GroundsForSupport.Server.Tests.Integration.Infra;

public sealed class TestApi : WebApplicationFactory<Program>
{
  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    var contextOptions = new ContextOptions()
    {
      DatabaseFilePath = "GroundsForSupport.Test.db",
    };

    var stripeOptions = new StripeOptions()
    {
      ApiKey = "sk_test_12345",
      EventsWebhookSecret = "whsec_test_secret",
    };

    var gitHubOptions = new GitHubOptions()
    {
      ClientId = "github-client-id",
      ClientSecret = "github-client-secret",
      CallbackPath = "/signin-github",
    };

    var adminOptions = new AdminOptions()
    {
      AdminUsernames = ["testadmin"],
    };

    var contextOptionsJson = JsonSerializer.Serialize(contextOptions);
    var stripeOptionsJson = JsonSerializer.Serialize(stripeOptions);
    var gitHubOptionsJson = JsonSerializer.Serialize(gitHubOptions);
    var adminOptionsJson = JsonSerializer.Serialize(adminOptions);

    var configJson = $@"{{
      ""{nameof(ContextOptions)}"": {contextOptionsJson},
      ""{nameof(StripeOptions)}"": {stripeOptionsJson},
      ""{nameof(GitHubOptions)}"": {gitHubOptionsJson},
      ""{nameof(AdminOptions)}"": {adminOptionsJson}
    }}";

    var config = new ConfigurationBuilder()
      .AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(configJson)))
      .Build();

    builder.UseConfiguration(config);
  }

  public WebApplicationFactory<Program> WithAuthenticatedUser(
    int userId,
    string username,
    string role,
    Action<IServiceCollection>? configureServices = null
  )
  {
    return WithWebHostBuilder(builder =>
      builder.ConfigureTestServices(services =>
      {
        services
          .AddAuthentication(static options =>
          {
            options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
            options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            options.DefaultForbidScheme = TestAuthHandler.SchemeName;
          })
          .AddScheme<TestAuthOptions, TestAuthHandler>(TestAuthHandler.SchemeName, options =>
          {
            options.IsAuthenticated = true;
            options.UserId = userId;
            options.Username = username;
            options.Role = role;
          });

        configureServices?.Invoke(services);
      })
    );
  }
}