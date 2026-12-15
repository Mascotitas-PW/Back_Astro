using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace back.Services.Auth;

public sealed class ResendEmailSender(HttpClient http, IConfiguration configuration) : IEmailSender
{
    public async Task EnviarAsync(
        string destinatario,
        string asunto,
        string html,
        CancellationToken cancellationToken = default)
    {
        var apiKey = configuration["Email:ResendApiKey"];
        var from = configuration["Email:From"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("Falta configurar Email:ResendApiKey o Email:From.");

        using var request = new HttpRequestMessage(HttpMethod.Post, "emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(new
        {
            from,
            to = new[] { destinatario },
            subject = asunto,
            html
        });

        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Resend rechazó el correo ({(int)response.StatusCode}): {details}");
        }
    }
}
