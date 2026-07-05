namespace NotificationService.Models;

/// <summary>
/// The payload actually sent to the external SMS/Viber providers. Since
/// recipients can now have different preferred languages, the dispatch
/// service groups same-language recipients together and sends one of these
/// per group - each group's Translations contains just the one translation
/// that whole group needs.
/// </summary>
public class ProviderBulkRequest
{
    public List<string> PhoneNumbers { get; set; } = new();
    public List<string> UserIds { get; set; } = new();
    public List<Translation> Translations { get; set; } = new();
}
