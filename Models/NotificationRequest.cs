namespace NotificationService.Models;

/// <summary>
/// Incoming request body, shared by all three endpoints. Each recipient
/// carries its own PreferredLanguage, which the service uses to pick the
/// right translation for that recipient. Phone is only required for
/// channels that need it (SMS/Viber) - Push only needs UserId.
/// </summary>
public class NotificationRequest
{
    /// <summary>
    /// Optional caller-supplied id for this notification. If omitted, the
    /// service generates one so all persisted rows for this request share
    /// the same notification_id.
    /// </summary>
    public string? NotificationId { get; set; }

    public List<Recipient> Users { get; set; } = new();

    public List<Translation> Translations { get; set; } = new();

    /// <summary>
    /// Only reasonable validation, per spec: at least one recipient with a
    /// valid userId and preferred language, and non-empty translations.
    /// Whether a recipient also needs a Phone is channel-specific, so that
    /// check happens in the dispatch service, not here.
    /// </summary>
    public bool TryValidate(out string? error)
    {
        if (Users is not { Count: > 0 })
        {
            error = "At least one user is required.";
            return false;
        }

        foreach (var user in Users)
        {
            if (user.UserId == Guid.Empty)
            {
                error = "Each user must have a valid userId.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(user.PreferredLanguage))
            {
                error = "Each user must have a preferredLanguage.";
                return false;
            }
        }

        if (Translations is not { Count: > 0 })
        {
            error = "At least one translation is required.";
            return false;
        }

        foreach (var t in Translations)
        {
            if (string.IsNullOrWhiteSpace(t.Language))
            {
                error = "Each translation must specify a language.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(t.Message))
            {
                error = "Translation message cannot be empty.";
                return false;
            }
        }

        error = null;
        return true;
    }
}
