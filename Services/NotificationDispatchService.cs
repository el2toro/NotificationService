using NotificationService.Clients;
using NotificationService.Data;
using NotificationService.Models;

namespace NotificationService.Services;

/// <summary>
/// Orchestrates sending + persisting results for each channel. Each channel
/// gets its own explicit method rather than a generic "send" abstraction,
/// because SMS/Viber (bulk) and Push (per-recipient) genuinely behave
/// differently - forcing them through one shared code path would be the
/// kind of unnecessary abstraction the project intentionally avoids.
///
/// Every recipient carries a PreferredLanguage. For Push (already
/// per-recipient) that's a direct lookup. For SMS/Viber (bulk), recipients
/// are grouped by their resolved translation language so each provider call
/// still only needs one language's translation, while recipients with
/// different languages get sent in separate calls.
/// </summary>
public class NotificationDispatchService(
    SmsClient smsClient,
    ViberClient viberClient,
    PushClient pushClient,
    SentNotificationsStore store,
    ILogger<NotificationDispatchService> logger)
{
    public Task<NotificationResponse> SendSmsAsync(NotificationRequest request, CancellationToken ct) =>
        SendBulkAsync(NotificationChannel.Sms, request, smsClient.SendAsync, ct);

    public Task<NotificationResponse> SendViberAsync(NotificationRequest request, CancellationToken ct) =>
        SendBulkAsync(NotificationChannel.Viber, request, viberClient.SendAsync, ct);

    private async Task<NotificationResponse> SendBulkAsync(
        NotificationChannel channel,
        NotificationRequest request,
        Func<ProviderBulkRequest, CancellationToken, Task<ProviderResult>> send,
        CancellationToken ct)
    {
        var notificationId = ResolveNotificationId(request);
        var results = new List<RecipientResult>();
        var records = new List<SentNotification>();

        // Recipients without a phone number can't be reached on this channel
        // at all - fail them locally without ever calling the provider.
        var withPhone = request.Users.Where(u => !string.IsNullOrWhiteSpace(u.Phone)).ToList();
        var withoutPhone = request.Users.Except(withPhone).ToList();

        foreach (var user in withoutPhone)
        {
            logger.LogWarning(
                "{Channel} notification {NotificationId}: user {UserId} has no phone number, skipping",
                channel, notificationId, user.UserId);

            results.Add(new RecipientResult(user.UserId.ToString(), false, "No phone number available."));
            records.Add(BuildRecord(channel, notificationId, user.UserId, isSent: false));
        }

        // Group same-language recipients so each provider call only needs to
        // carry the one translation that group actually needs.
        var groups = withPhone
            .Select(user => (User: user, Translation: TranslationResolver.Resolve(request.Translations, user, logger)))
            .GroupBy(x => x.Translation.Language);

        logger.LogInformation(
            "Sending {Channel} notification {NotificationId} to {Count} recipients across {GroupCount} language group(s)",
            channel, notificationId, withPhone.Count, groups.Count());

        foreach (var group in groups)
        {
            var groupUsers = group.Select(x => x.User).ToList();
            var providerRequest = new ProviderBulkRequest
            {
                PhoneNumbers = groupUsers.Select(u => u.Phone!).ToList(),
                UserIds = groupUsers.Select(u => u.UserId.ToString()).ToList(),
                Translations = [group.First().Translation]
            };

            var providerResult = await send(providerRequest, ct);

            if (!providerResult.Success)
            {
                logger.LogWarning(
                    "{Channel} provider call failed for notification {NotificationId} (language {Language}): {Error}",
                    channel, notificationId, group.Key, providerResult.Error);
            }

            foreach (var user in groupUsers)
            {
                results.Add(new RecipientResult(user.UserId.ToString(), providerResult.Success, providerResult.Error));
                records.Add(BuildRecord(channel, notificationId, user.UserId, providerResult.Success));
            }
        }

        await store.InsertManyAsync(records, ct);

        logger.LogInformation("{Channel} notification {NotificationId} finished: {Success}/{Total} succeeded",
            channel, notificationId, results.Count(r => r.IsSent), results.Count);

        return NotificationResponse.From(notificationId, results);
    }

    public async Task<NotificationResponse> SendPushAsync(NotificationRequest request, CancellationToken ct)
    {
        var notificationId = ResolveNotificationId(request);

        logger.LogInformation("Sending push notification {NotificationId} to {Count} recipients individually",
            notificationId, request.Users.Count);

        // Push must be sent one recipient at a time. We fire them concurrently,
        // let each one fail independently, and persist its result as soon as
        // it completes - one failure must never block the rest.
        var tasks = request.Users.Select(user => SendSinglePushAsync(notificationId, user, request.Translations, ct));
        var results = (await Task.WhenAll(tasks)).ToList();

        logger.LogInformation("Push notification {NotificationId} finished: {Success}/{Total} succeeded",
            notificationId, results.Count(r => r.IsSent), results.Count);

        return NotificationResponse.From(notificationId, results);
    }

    private async Task<RecipientResult> SendSinglePushAsync(
        string notificationId, Recipient user, List<Translation> translations, CancellationToken ct)
    {
        bool isSent;
        string? error;

        try
        {
            var translation = TranslationResolver.Resolve(translations, user, logger);
            var providerResult = await pushClient.SendAsync(user.UserId, translation, ct);
            isSent = providerResult.Success;
            error = providerResult.Error;

            if (!isSent)
            {
                logger.LogWarning(
                    "Push send failed for notification {NotificationId}, recipient {UserId}: {Error}",
                    notificationId, user.UserId, error);
            }
        }
        catch (Exception ex)
        {
            isSent = false;
            error = ex.Message;
            logger.LogError(ex,
                "Push send threw an exception for notification {NotificationId}, recipient {UserId}",
                notificationId, user.UserId);
        }

        await store.InsertAsync(BuildRecord(NotificationChannel.Push, notificationId, user.UserId, isSent), ct);

        return new RecipientResult(user.UserId.ToString(), isSent, error);
    }

    private static SentNotification BuildRecord(NotificationChannel channel, string notificationId, Guid userId, bool isSent) => new()
    {
        Channel = channel,
        NotificationId = notificationId,
        UserId = userId.ToString(),
        IsSent = isSent,
        Timestamp = DateTime.UtcNow
    };

    private static string ResolveNotificationId(NotificationRequest request) =>
        string.IsNullOrWhiteSpace(request.NotificationId) ? Guid.NewGuid().ToString() : request.NotificationId;
}
