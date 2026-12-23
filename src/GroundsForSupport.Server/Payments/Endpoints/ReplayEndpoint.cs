using GroundsForSupport.Server.Data;
using GroundsForSupport.Server.TextToSpeech;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroundsForSupport.Server.Payments.Endpoints;

public static class ReplayEndpoint
{
  public static IEndpointConventionBuilder MapReplayEndpoint(this WebApplication app)
  {
    return app.MapPost("/payments/{id}/replay", ReplayHandler)
      .RequireAuthorization("Admin");
  }

  private static async Task<IResult> ReplayHandler(
    string id,
    [FromServices] Context dbContext,
    [FromServices] IStreamerBotService streamerBotService,
    [FromServices] ILogger<Program> logger,
    CancellationToken ct
  )
  {
    var payment = await dbContext.Payments.FirstOrDefaultAsync(p => p.Id == id, ct);

    if (payment is null)
    {
      return Results.NotFound(new { error = "Payment not found" });
    }

    try
    {
      await streamerBotService.TriggerTextToSpeechAsync(
        payment.Name,
        payment.Amount,
        payment.Message ?? string.Empty,
        ct
      );

      return Results.NoContent();
    }
    catch (Exception ex)
    {
      logger.LogError(ex, "Failed to replay TTS for payment {PaymentId}", id);
      return Results.Problem("Failed to replay message");
    }
  }
}