using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;

using GroundsForSupport.Server.Data;
using GroundsForSupport.Server.Payments;
using GroundsForSupport.Server.Payments.Stripe;
using GroundsForSupport.Server.Tests.Integration.Infra;
using GroundsForSupport.Server.TextToSpeech;
using GroundsForSupport.Server.Users;

using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using Stripe;

[assembly: CaptureConsole]

namespace GroundsForSupport.API.Tests.Integration;

public sealed class PaymentTests(TestApi api) : IClassFixture<TestApi>
{
  private readonly TestApi _api = api;

  [Fact]
  public async Task CreatePaymentIntent_WhenGivenInvalidAmount_ItShouldReturnBadRequest()
  {
    var client = _api.CreateClient();

    var request = new
    {
      amount = 0,
      email = string.Empty,
    };

    var response = await client.PostAsJsonAsync("/payments/create-intent", request, TestContext.Current.CancellationToken);

    Console.WriteLine(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

    response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
  }

  [Fact]
  public async Task CreatePaymentIntent_WhenGivenInvalidEmail_ItShouldReturnBadRequest()
  {
    var client = _api.CreateClient();

    var request = new
    {
      amount = 5000,
      email = "invalid-email",
    };

    var response = await client.PostAsJsonAsync("/payments/create-intent", request, TestContext.Current.CancellationToken);

    Console.WriteLine(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

    response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
  }

  [Fact]
  public async Task CreatePaymentIntent_WhenGivenValidRequest_ItShouldReturnCreated()
  {
    var mockStripeService = new Mock<IStripeService>();

    mockStripeService
      .Setup(s => s.CreatePaymentIntentAsync(
          "Test User",
          5000,
          It.IsAny<string?>(),
          "test@test.com",
          null,
          It.IsAny<CancellationToken>()
        )
      )
      .ReturnsAsync((true, new Intent("pi_12345_secret_67890")));

    var api = _api.WithWebHostBuilder(
      b => b.ConfigureTestServices(
        s => s.AddSingleton(mockStripeService.Object)
      )
    );

    var client = api.CreateClient();

    var request = new
    {
      name = "Test User",
      amount = 5000,
      email = "test@test.com",
    };

    var response = await client.PostAsJsonAsync("/payments/create-intent", request, TestContext.Current.CancellationToken);

    Console.WriteLine(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

    response.StatusCode.Should().Be(HttpStatusCode.OK);
    mockStripeService.Verify(
      s => s.CreatePaymentIntentAsync("Test User", 5000, It.IsAny<string?>(), "test@test.com", null, It.IsAny<CancellationToken>()),
      Times.Once
    );
  }

  [Fact]
  public async Task CreatePaymentIntent_WhenAuthenticated_ItShouldUseGitHubPersonaAndUserId()
  {
    var mockStripeService = new Mock<IStripeService>();

    mockStripeService
      .Setup(s => s.CreatePaymentIntentAsync(
          "octocat",
          15,
          "Keep up the great work!",
          null,
          42,
          It.IsAny<CancellationToken>()
        )
      )
      .ReturnsAsync((true, new Intent("pi_auth_secret")));

    using var api = _api.WithAuthenticatedUser(
      42,
      "octocat",
      "User",
      s => s.AddSingleton(mockStripeService.Object)
    );

    var client = api.CreateClient();

    var request = new
    {
      name = "Spoofed Name",
      amount = 15,
      message = "Keep up the great work!",
    };

    var response = await client.PostAsJsonAsync("/payments/create-intent", request, TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.OK);
    mockStripeService.Verify(
      s => s.CreatePaymentIntentAsync("octocat", 15, "Keep up the great work!", null, 42, It.IsAny<CancellationToken>()),
      Times.Once
    );
  }

  [Fact]
  public async Task GetPayments_WhenPaymentIsLinkedToUser_ItShouldReturnGitHubUsername()
  {
    var githubId = Guid.NewGuid().ToString();
    var linkedPaymentId = $"pi_linked_{Guid.NewGuid()}";
    var guestPaymentId = $"pi_guest_{Guid.NewGuid()}";

    await using (var scope = _api.Services.CreateAsyncScope())
    {
      var context = scope.ServiceProvider.GetRequiredService<Context>();

      var user = new User
      {
        GitHubId = githubId,
        GitHubUsername = "linkeddonor",
        Role = "User",
        CreatedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
      };
      await context.Users.AddAsync(user, TestContext.Current.CancellationToken);
      await context.SaveChangesAsync(TestContext.Current.CancellationToken);

      var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
      await context.Payments.AddRangeAsync(
        [
          new Payment
          {
            Id = linkedPaymentId,
            Name = "linkeddonor",
            Amount = 500,
            Message = "Linked!",
            CreatedAtUnix = now + 2,
            UserId = user.Id,
          },
          new Payment
          {
            Id = guestPaymentId,
            Name = "Guest Donor",
            Amount = 300,
            Message = "Guest!",
            CreatedAtUnix = now + 1,
          },
        ],
        TestContext.Current.CancellationToken
      );
      await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    var client = _api.CreateClient();
    var response = await client.GetAsync("/payments?pageSize=100", TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.OK);
    var page = await response.Content.ReadFromJsonAsync<PaymentsPageResponse>(TestContext.Current.CancellationToken);
    page.Should().NotBeNull();

    var linked = page!.Payments.Single(p => p.Id == linkedPaymentId);
    linked.GitHubUsername.Should().Be("linkeddonor");

    var guest = page.Payments.Single(p => p.Id == guestPaymentId);
    guest.GitHubUsername.Should().BeNull();
  }

  [Fact]
  public async Task EventsWebhook_WhenUserIdMetadataIsValid_ItShouldPersistLinkedPayment()
  {
    var githubId = Guid.NewGuid().ToString();
    int userId;

    await using (var scope = _api.Services.CreateAsyncScope())
    {
      var context = scope.ServiceProvider.GetRequiredService<Context>();
      var user = new User
      {
        GitHubId = githubId,
        GitHubUsername = "webhookdonor",
        Role = "User",
        CreatedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
      };
      await context.Users.AddAsync(user, TestContext.Current.CancellationToken);
      await context.SaveChangesAsync(TestContext.Current.CancellationToken);
      userId = user.Id;
    }

    var mockStreamerBot = new Mock<IStreamerBotService>();
    using var api = _api.WithWebHostBuilder(b =>
      b.ConfigureTestServices(s => s.AddSingleton(mockStreamerBot.Object))
    );
    var client = api.CreateClient();

    var paymentId = $"pi_wh_linked_{Guid.NewGuid()}";
    var payload = CreatePaymentIntentSucceededPayload(paymentId, "webhookdonor", 700, "From webhook", userId.ToString());
    using var request = CreateSignedWebhookRequest(payload, "whsec_test_secret");

    var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.OK);

    await using (var scope = _api.Services.CreateAsyncScope())
    {
      var context = scope.ServiceProvider.GetRequiredService<Context>();
      var saved = await context.Payments.FirstOrDefaultAsync(p => p.Id == paymentId, TestContext.Current.CancellationToken);
      saved.Should().NotBeNull();
      saved!.UserId.Should().Be(userId);
    }
  }

  [Fact]
  public async Task EventsWebhook_WhenUserIdMetadataDoesNotExist_ItShouldPersistWithNullUserId()
  {
    var mockStreamerBot = new Mock<IStreamerBotService>();
    using var api = _api.WithWebHostBuilder(b =>
      b.ConfigureTestServices(s => s.AddSingleton(mockStreamerBot.Object))
    );
    var client = api.CreateClient();

    var paymentId = $"pi_wh_missing_user_{Guid.NewGuid()}";
    var payload = CreatePaymentIntentSucceededPayload(paymentId, "Ghost", 400, "No user row", "9999999");
    using var request = CreateSignedWebhookRequest(payload, "whsec_test_secret");

    var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.OK);

    await using (var scope = _api.Services.CreateAsyncScope())
    {
      var context = scope.ServiceProvider.GetRequiredService<Context>();
      var saved = await context.Payments.FirstOrDefaultAsync(p => p.Id == paymentId, TestContext.Current.CancellationToken);
      saved.Should().NotBeNull();
      saved!.UserId.Should().BeNull();
    }
  }

  private static string CreatePaymentIntentSucceededPayload(
    string paymentIntentId,
    string name,
    long amountReceived,
    string message,
    string? userId
  )
  {
    var metadata = new Dictionary<string, string>
    {
      ["Name"] = name,
      ["Message"] = message,
    };

    if (userId is not null)
    {
      metadata["UserId"] = userId;
    }

    var evt = new Event
    {
      Id = $"evt_{Guid.NewGuid():N}",
      Object = "event",
      ApiVersion = StripeConfiguration.ApiVersion,
      Created = DateTime.UtcNow,
      Type = EventTypes.PaymentIntentSucceeded,
      Data = new EventData
      {
        Object = new PaymentIntent
        {
          Id = paymentIntentId,
          Object = "payment_intent",
          AmountReceived = amountReceived,
          Metadata = metadata,
        },
      },
    };

    return evt.ToJson();
  }

  private static HttpRequestMessage CreateSignedWebhookRequest(string payload, string secret)
  {
    var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    var signedPayload = $"{timestamp}.{payload}";
    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
    var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
    var signature = Convert.ToHexStringLower(hash);

    var request = new HttpRequestMessage(HttpMethod.Post, "/payments/events")
    {
      Content = new StringContent(payload, Encoding.UTF8, "application/json"),
    };
    request.Headers.Add("Stripe-Signature", $"t={timestamp},v1={signature}");
    return request;
  }

  private sealed record PaymentsPageResponse(List<PaymentRecordResponse> Payments);

  private sealed record PaymentRecordResponse(
    string Id,
    string Name,
    long Amount,
    string? Message,
    long CreatedAtUnix,
    string? GitHubUsername
  );
}