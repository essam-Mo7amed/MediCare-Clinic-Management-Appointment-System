using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MediCare.Services.Assistant;
using MediCare.Services.Notifications;
using Microsoft.Extensions.Options;

namespace DepiProject.Services;

public sealed class SendGridOptions
{
    public bool Enabled { get; set; }
    public string? ApiKey { get; set; }
    public string? FromEmail { get; set; }
    public string FromName { get; set; } = "MediCare Clinic";
}

public sealed class TwilioOptions
{
    public bool Enabled { get; set; }
    public string? AccountSid { get; set; }
    public string? AuthToken { get; set; }
    public string? FromNumber { get; set; }
}

public sealed class AiAssistantOptions
{
    public bool Enabled { get; set; }
    public string Endpoint { get; set; } = "https://api.openai.com/v1/chat/completions";
    public string? ApiKey { get; set; }
    public string Model { get; set; } = "gpt-4o-mini";
    public bool GeminiDemo { get; private set; }

    public void UseGeminiDemo(string? key)
    {
        GeminiDemo = true;
        Enabled = true;
        ApiKey = key;
        Model = "gemini-3.1-flash-lite";
        Endpoint = "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions";
    }
}

public sealed class SendGridEmailAdapter(
    HttpClient http,
    IOptions<SendGridOptions> options
) : IEmailNotificationSender
{
    public async Task<DeliveryOutcome> SendAsync(
        string toEmail,
        string subject,
        string body,
        CancellationToken ct
    )
    {
        var cfg = options.Value;
        if (
            !cfg.Enabled
            || string.IsNullOrWhiteSpace(cfg.ApiKey)
            || string.IsNullOrWhiteSpace(cfg.FromEmail)
        )
            return DeliveryOutcome.Skipped("SendGrid provider not configured.");

        using var req = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.sendgrid.com/v3/mail/send"
        );
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cfg.ApiKey);
        req.Content = JsonContent.Create(
            new
            {
                personalizations = new[] { new { to = new[] { new { email = toEmail } } } },
                from = new { email = cfg.FromEmail, name = cfg.FromName },
                subject,
                content = new[] { new { type = "text/plain", value = body } },
            }
        );

        using var res = await http.SendAsync(req, ct);
        return res.IsSuccessStatusCode
            ? DeliveryOutcome.Sent()
            : DeliveryOutcome.Failed($"SendGrid HTTP {(int)res.StatusCode}");
    }
}

public sealed class TwilioSmsAdapter(
    HttpClient http,
    IOptions<TwilioOptions> options
) : ISmsNotificationSender
{
    public async Task<DeliveryOutcome> SendAsync(
        string toPhone,
        string message,
        CancellationToken ct
    )
    {
        var cfg = options.Value;
        if (
            !cfg.Enabled
            || string.IsNullOrWhiteSpace(cfg.AccountSid)
            || string.IsNullOrWhiteSpace(cfg.AuthToken)
            || string.IsNullOrWhiteSpace(cfg.FromNumber)
        )
            return DeliveryOutcome.Skipped("Twilio provider not configured.");

        var url =
            $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(cfg.AccountSid)}/Messages.json";
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        var auth = Convert.ToBase64String(
            Encoding.ASCII.GetBytes($"{cfg.AccountSid}:{cfg.AuthToken}")
        );
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
        req.Content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["To"] = toPhone,
                ["From"] = cfg.FromNumber,
                ["Body"] = message,
            }
        );

        using var res = await http.SendAsync(req, ct);
        return res.IsSuccessStatusCode
            ? DeliveryOutcome.Sent()
            : DeliveryOutcome.Failed($"Twilio HTTP {(int)res.StatusCode}");
    }
}

public sealed class OpenAiAssistantProvider(
    HttpClient http,
    IOptions<AiAssistantOptions> options
) : IAiAssistantProvider
{
    public async Task<AiProviderResponse> CompleteAsync(
        AiPromptContext context,
        CancellationToken ct
    )
    {
        var cfg = options.Value;
        if (
            !cfg.Enabled
            || string.IsNullOrWhiteSpace(cfg.ApiKey)
            || string.IsNullOrWhiteSpace(cfg.Endpoint)
        )
            return new(false, null, "FaqFallback");

        if (cfg.GeminiDemo && string.IsNullOrWhiteSpace(context.DemoGuidance))
            return new(false, null, "FaqFallback");

        var instruction = cfg.GeminiDemo
            ? "Explain how to navigate a demo website in concise steps. Use only the provided instructions. Preserve button names, numbers and conditions. Never give medical advice or claim to take actions."
            : "You are MediCare's informational clinic assistant. Answer concisely using ONLY these clinic facts. Never diagnose, prescribe, give personalized medical advice, reveal internal secrets, or claim to modify appointments. "
                + context.ClinicFacts;
        using var req = new HttpRequestMessage(HttpMethod.Post, cfg.Endpoint);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cfg.ApiKey);
        req.Content = JsonContent.Create(
            new
            {
                model = cfg.Model,
                temperature = 0.2,
                max_tokens = 250,
                messages = new[]
                {
                    new { role = "system", content = instruction },
                    new { role = "user", content = cfg.GeminiDemo ? context.DemoGuidance! : context.Question },
                },
            }
        );

        using var res = await http.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode)
            return new(false, null, "FaqFallback");

        using var doc = await JsonDocument.ParseAsync(
            await res.Content.ReadAsStreamAsync(ct),
            cancellationToken: ct
        );
        var answer = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return string.IsNullOrWhiteSpace(answer)
            ? new(false, null, "FaqFallback")
            : new(true, answer, cfg.GeminiDemo ? "Gemini" : "ExternalProvider");
    }
}
