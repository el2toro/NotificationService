using System.Net.Http.Json;
using NotificationService.Models;

namespace NotificationService.Clients;

/// <summary>
/// Thin wrapper over the external push provider. It only accepts one
/// recipient per call, already resolved to a single translation - the
/// dispatch service picks the right translation per user before calling
/// this.
/// </summary>
public class PushClient(HttpClient httpClient)
{
    public async Task<ProviderResult> SendAsync(Guid userId, Translation translation, CancellationToken ct)
    {
        var payload = new
        {
            userIds = new[] { userId.ToString() },
            translations = new[] { translation }
        };

        var response = await httpClient.PostAsJsonAsync(string.Empty, payload, ct);

        if (response.IsSuccessStatusCode)
        {
            return new ProviderResult(true, null);
        }

        var body = await response.Content.ReadAsStringAsync(ct);
        return new ProviderResult(false, $"Push provider returned {(int)response.StatusCode}: {body}");
    }
}
