using System.Net.Http.Headers;
using System.Net.Http.Json;
using MediCare.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MediCare.Infrastructure.Services;

public class SendGridEmailService : IEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SendGridEmailService> _logger;

    public SendGridEmailService(HttpClient httpClient, IConfiguration configuration, ILogger<SendGridEmailService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["SendGrid:ApiKey"];
        var fromEmail = _configuration["SendGrid:FromEmail"] ?? "noreply@medicare.local";
        var fromName = _configuration["SendGrid:FromName"] ?? "MediCare Clinic";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogInformation("SendGrid ApiKey not configured. Mock email to {To} | Subject: {Subject}", to, subject);
            return;
        }

        var payload = new
        {
            personalizations = new[] { new { to = new[] { new { email = to } } } },
            from = new { email = fromEmail, name = fromName },
            subject,
            content = new[] { new { type = "text/html", value = body } }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.sendgrid.com/v3/mail/send");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(payload);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("SendGrid error {StatusCode}: {Error}", response.StatusCode, err);
        }
    }
}
