namespace NotificationService.Models;

/// <summary>
/// A single notification recipient. Every recipient always has a UserId
/// (used for persistence and, for Push, for the provider call itself) and a
/// PreferredLanguage (used to pick which translation to send). Phone is only
/// required for channels that actually need it (SMS/Viber).
/// </summary>
public class Recipient
{
    public Guid UserId { get; set; }
    public string? Phone { get; set; }
    public string PreferredLanguage { get; set; } = string.Empty;
}
