namespace NotificationService.Models;

/// <summary>Raw outcome of a single call to an external provider.</summary>
public record ProviderResult(bool Success, string? Error);

/// <summary>Outcome for a single recipient, returned to the API caller.</summary>
public record RecipientResult(string RecipientId, bool IsSent, string? Error);

/// <summary>
/// Summary returned by every endpoint. Bulk channels (SMS/Viber) return one
/// provider call's result replicated per recipient; Push returns the real
/// per-recipient outcome, since it dispatches individually.
/// </summary>
public class NotificationResponse
{
    public string NotificationId { get; set; } = string.Empty;
    public int TotalCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<RecipientResult> Results { get; set; } = new();

    public static NotificationResponse From(string notificationId, List<RecipientResult> results) => new()
    {
        NotificationId = notificationId,
        TotalCount = results.Count,
        SuccessCount = results.Count(r => r.IsSent),
        FailureCount = results.Count(r => !r.IsSent),
        Results = results
    };
}
