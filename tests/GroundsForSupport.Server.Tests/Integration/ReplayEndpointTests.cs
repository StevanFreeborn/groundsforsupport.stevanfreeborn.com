using System.Net;

using GroundsForSupport.Server.Data;
using GroundsForSupport.Server.Payments;
using GroundsForSupport.Server.Tests.Integration.Infra;
using GroundsForSupport.Server.TextToSpeech;

using Microsoft.Extensions.DependencyInjection;

using Moq;

namespace GroundsForSupport.Server.Tests.Integration;

public sealed class ReplayEndpointTests(TestApi api) : IClassFixture<TestApi>
{
  private readonly TestApi _api = api;

  [Fact]
  public async Task PostReplay_WhenNotAuthenticated_ReturnsUnauthorized()
  {
    var client = _api.CreateClient();

    var response = await client.PostAsync("/payments/nonexistent-id/replay", null, TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
  }

  [Fact]
  public async Task PostReplay_WhenAuthenticatedAsNonAdmin_ReturnsForbidden()
  {
    using var factory = _api.WithAuthenticatedUser(2, "regularuser", "User");
    var client = factory.CreateClient();

    var response = await client.PostAsync("/payments/nonexistent-id/replay", null, TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
  }

  [Fact]
  public async Task PostReplay_WhenAdminAndPaymentNotFound_ReturnsNotFound()
  {
    using var factory = _api.WithAuthenticatedUser(1, "testadmin", "Admin");
    var client = factory.CreateClient();

    var response = await client.PostAsync($"/payments/missing-{Guid.NewGuid()}/replay", null, TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.NotFound);
  }

  [Fact]
  public async Task PostReplay_WhenAdminAndPaymentExists_TriggersTtsAndReturnsNoContent()
  {
    var paymentId = $"pi_replay_{Guid.NewGuid()}";
    await using (var scope = _api.Services.CreateAsyncScope())
    {
      var context = scope.ServiceProvider.GetRequiredService<Context>();
      await context.Payments.AddAsync(
        new Payment
        {
          Id = paymentId,
          Name = "Test Donor",
          Amount = 500,
          Message = "Replay this message!",
          CreatedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        },
        TestContext.Current.CancellationToken
      );
      await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    var mockStreamerBot = new Mock<IStreamerBotService>();
    mockStreamerBot
      .Setup(s => s.TriggerTextToSpeechAsync("Test Donor", 500, "Replay this message!", It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    using var factory = _api.WithAuthenticatedUser(
      1,
      "testadmin",
      "Admin",
      services => services.AddSingleton(mockStreamerBot.Object)
    );
    var client = factory.CreateClient();

    var response = await client.PostAsync($"/payments/{paymentId}/replay", null, TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    mockStreamerBot.Verify(
      s => s.TriggerTextToSpeechAsync("Test Donor", 500, "Replay this message!", It.IsAny<CancellationToken>()),
      Times.Once
    );
  }

  [Fact]
  public async Task PostReplay_WhenStreamerBotFails_ReturnsInternalServerError()
  {
    var paymentId = $"pi_replay_err_{Guid.NewGuid()}";
    await using (var scope = _api.Services.CreateAsyncScope())
    {
      var context = scope.ServiceProvider.GetRequiredService<Context>();
      await context.Payments.AddAsync(
        new Payment
        {
          Id = paymentId,
          Name = "Test Donor",
          Amount = 1000,
          Message = "Trigger failure",
          CreatedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        },
        TestContext.Current.CancellationToken
      );
      await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    var mockStreamerBot = new Mock<IStreamerBotService>();
    mockStreamerBot
      .Setup(s => s.TriggerTextToSpeechAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ThrowsAsync(new InvalidOperationException("Streamer.bot unavailable"));

    using var factory = _api.WithAuthenticatedUser(
      1,
      "testadmin",
      "Admin",
      services => services.AddSingleton(mockStreamerBot.Object)
    );
    var client = factory.CreateClient();

    var response = await client.PostAsync($"/payments/{paymentId}/replay", null, TestContext.Current.CancellationToken);

    response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
  }
}