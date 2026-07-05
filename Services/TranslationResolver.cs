using NotificationService.Models;

namespace NotificationService.Services;

/// <summary>
/// Picks the translation matching a recipient's preferred language. If no
/// exact match exists, falls back to the first translation in the request
/// and logs it, rather than failing the whole recipient outright.
/// </summary>
public static class TranslationResolver
{
    public static Translation Resolve(
        List<Translation> translations, Recipient recipient, ILogger logger)
    {
        var match = translations.FirstOrDefault(t =>
            string.Equals(t.Language, recipient.PreferredLanguage, StringComparison.OrdinalIgnoreCase));

        if (match is not null)
        {
            return match;
        }

        logger.LogWarning(
            "No translation found for preferred language {Language} (user {UserId}); falling back to {FallbackLanguage}",
            recipient.PreferredLanguage, recipient.UserId, translations[0].Language);

        return translations[0];
    }
}
