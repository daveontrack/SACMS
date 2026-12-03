using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SCMS.Application.Interfaces;

namespace SCMS.Infrastructure.Services;

public class ResendEmailService : IEmailService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<ResendEmailService> _logger;
    private readonly string? _apiKey;

    public ResendEmailService(HttpClient http, IConfiguration config, ILogger<ResendEmailService> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
        _apiKey = Environment.GetEnvironmentVariable("RESEND_API_KEY") ?? config["Email:ResendApiKey"];
        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            _http.BaseAddress = new Uri("https://api.resend.com/");
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        }
    }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogWarning("RESEND_API_KEY not configured; email to {To} not sent. Subject: {Subject}", to, subject);
            return;
        }
        var from = Environment.GetEnvironmentVariable("EMAIL_FROM") ?? _config["Email:From"] ?? "SCMS <onboarding@resend.dev>";
        var payload = new { from, to = new[] { to }, subject, html = htmlBody };
        var resp = await _http.PostAsJsonAsync("emails", payload, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            _logger.LogError("Resend email failed: {Status} {Body}", resp.StatusCode, body);
            throw new InvalidOperationException("Failed to send email");
        }
    }
}
