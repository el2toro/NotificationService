using System.Net.Http.Json;
using NotificationService.Models;

namespace NotificationService.Clients;

/// <summary>
/// Thin wrapper over the external SMS provider. It accepts bulk requests,
/// so we just forward one group's payload in one call.
/// </summary>
public class SmsClient(HttpClient httpClient)
{
    public async Task<ProviderResult> SendAsync(ProviderBulkRequest request, CancellationToken ct)
    {
        var response = await httpClient.PostAsJsonAsync(string.Empty, request, ct);

        if (response.IsSuccessStatusCode)
        {
            return new ProviderResult(true, null);
        }

        var body = await response.Content.ReadAsStringAsync(ct);
        return new ProviderResult(false, $"SMS provider returned {(int)response.StatusCode}: {body}");
    }
}
