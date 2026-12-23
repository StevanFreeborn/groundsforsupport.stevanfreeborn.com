using System.Text.Json;

using AspNet.Security.OAuth.GitHub;

using GroundsForSupport.Server.Auth;
using GroundsForSupport.Server.Data;
using GroundsForSupport.Server.Logging;
using GroundsForSupport.Server.Payments.Endpoints;
using GroundsForSupport.Server.Payments.Stripe;
using GroundsForSupport.Server.RateLimiting;
using GroundsForSupport.Server.TextToSpeech;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddValidation();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHttpClient();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.Configure<ForwardedHeadersOptions>(
  static options =>
  {
    options.ForwardedHeaders =
      ForwardedHeaders.XForwardedFor
      | ForwardedHeaders.XForwardedProto
      | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
  }
);

builder.Services.AddRateLimingPolicies();

builder.Services.ConfigureOptions<ContextOptionsSetup>();
builder.Services.AddDbContext<Context>();
builder.Services.AddHostedService<MigrationService>();

var configuredContextOptions = builder.Configuration
  .GetSection(nameof(ContextOptions))
  .Get<ContextOptions>();
var dbDirectory = configuredContextOptions is not null && !string.IsNullOrWhiteSpace(configuredContextOptions.DatabaseFilePath)
  ? Path.GetDirectoryName(configuredContextOptions.GetFullyQualifiedDatabasePath()) ?? AppContext.BaseDirectory
  : AppContext.BaseDirectory;
var dataProtectionKeysPath = Path.Combine(dbDirectory, "keys");
Directory.CreateDirectory(dataProtectionKeysPath);
builder.Services.AddDataProtection()
  .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));

builder.Services.ConfigureOptions<StripeOptionsSetup>();
builder.Services.AddSingleton<IStripeService, StripeService>();

builder.Services.ConfigureOptions<StreamerBotOptionsSetup>();
builder.Services.AddSingleton<IStreamerBotService, StreamerBotService>();

builder.Services.ConfigureOptions<GitHubOptionsSetup>();
builder.Services.ConfigureOptions<AdminOptionsSetup>();
builder.Services.AddSingleton<IPostConfigureOptions<GitHubAuthenticationOptions>, GitHubAuthenticationPostConfigureOptions>();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services
  .AddAuthentication(static options =>
  {
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
  })
  .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, static options =>
  {
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Events = new CookieAuthenticationEvents
    {
      OnRedirectToLogin = static context =>
      {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
      },
      OnRedirectToAccessDenied = static context =>
      {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
      },
    };
  })
  .AddCookie("External", static options =>
  {
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
  })
  .AddGitHub("GitHub", static options => options.SignInScheme = "External");

builder.Services.AddAuthorizationBuilder()
  .AddPolicy("Admin", static policy => policy.RequireRole("Admin"));

builder.Services.ConfigureHttpJsonOptions(
  static options => options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase
);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
  app.MapOpenApi();
}

if (app.Environment.IsProduction())
{
  app.UseForwardedHeaders();
  app.UseRateLimiter();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseStatusCodePages();

app.UseHttpsRedirection();
app.UseHsts();

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapCreatePaymentIntentEndpoint();
app.MapGetPaymentsEndpoint();
app.MapEventsEndpoint();
app.MapReplayEndpoint();

app.MapFallbackToFile("index.html");

app.Run();