namespace NotificationService.Models;

/// <summary>Maps 1:1 to a row in the existing sent_notifications table.</summary>
public class SentNotification
{
    public NotificationChannel Channel { get; set; }
    public string NotificationId { get; set; } = string.Empty;

    /// <summary>
    /// The recipient's user id. When the request only supplied a phone
    /// number and no user id mapping exists, the phone number itself is
    /// stored here as the recipient identifier (see project notes).
    /// </summary>
    public string UserId { get; set; } = string.Empty;
    public bool IsSent { get; set; }
    public DateTime Timestamp { get; set; }
}
