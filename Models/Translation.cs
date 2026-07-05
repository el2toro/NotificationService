namespace NotificationService.Models;

/// <summary>
/// A single localized subject/message pair. Providers accept multiple
/// translations per notification so the recipient's client can pick the
/// right language.
/// </summary>
public class Translation
{
    public string Language { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
