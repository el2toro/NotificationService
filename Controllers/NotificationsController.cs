using Microsoft.AspNetCore.Mvc;
using NotificationService.Models;
using NotificationService.Services;

namespace NotificationService.Controllers;

[ApiController]
[Route("notifications")]
public class NotificationsController(
    NotificationDispatchService dispatchService,
    ILogger<NotificationsController> logger) : ControllerBase
{
    [HttpPost("sms")]
    public Task<IActionResult> SendSms([FromBody] NotificationRequest request, CancellationToken ct) =>
        HandleAsync(NotificationChannel.Sms, request, dispatchService.SendSmsAsync, ct);

    [HttpPost("viber")]
    public Task<IActionResult> SendViber([FromBody] NotificationRequest request, CancellationToken ct) =>
        HandleAsync(NotificationChannel.Viber, request, dispatchService.SendViberAsync, ct);

    [HttpPost("push")]
    public Task<IActionResult> SendPush([FromBody] NotificationRequest request, CancellationToken ct) =>
        HandleAsync(NotificationChannel.Push, request, dispatchService.SendPushAsync, ct);

    private async Task<IActionResult> HandleAsync(
        NotificationChannel channel,
        NotificationRequest request,
        Func<NotificationRequest, CancellationToken, Task<NotificationResponse>> send,
        CancellationToken ct)
    {
        if (!request.TryValidate(out var error))
        {
            return BadRequest(new { error });
        }

        try
        {
            var result = await send(request, ct);

            // All recipients failed at the provider level - still a valid
            // response shape, but worth signalling as an upstream failure.
            if (result.TotalCount > 0 && result.SuccessCount == 0)
            {
                return StatusCode(StatusCodes.Status502BadGateway, result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error while processing {Channel} notification", channel);
            return StatusCode(StatusCodes.Status502BadGateway,
                new { error = $"Failed to send {channel} notification." });
        }
    }
}
