using System.Net.Http.Json;
using NotificationService.Models;

namespace NotificationService.Clients;

/// <summary>
/// Thin wrapper over the external Viber provider. Same bulk shape as SMS.
/// </summary>
public class ViberClient(HttpClient httpClient)
{
    public async Task<ProviderResult> SendAsync(ProviderBulkRequest request, CancellationToken ct)
    {
        var response = await httpClient.PostAsJsonAsync(string.Empty, request, ct);

        if (response.IsSuccessStatusCode)
        {
            return new ProviderResult(true, null);
        }

        var body = await response.Content.ReadAsStringAsync(ct);
        return new ProviderResult(false, $"Viber provider returned {(int)response.StatusCode}: {body}");
    }
}
