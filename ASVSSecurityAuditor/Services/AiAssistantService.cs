using ASVSSecurityAuditor.Services.Interfaces;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ASVSSecurityAuditor.Services;

public class AiAssistantService(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<AiAssistantService> logger) : IAiAssistantService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public async Task<string> ExplainRequirementAsync(string requirementId, string description)
    {
        var prompt = $"""
            You are an OWASP ASVS security expert. Explain the following security requirement in a clear, practical way for a development team.

            Requirement ID: {requirementId}
            Description: {description}

            Provide:
            1. A clear explanation of what this requirement means
            2. Why it is important from a security perspective
            3. Common implementation approaches
            4. Potential consequences if not implemented

            Keep the response concise and actionable.
            """;

        return await CallAiApiAsync(prompt);
    }

    public async Task<string> GetRemediationGuidanceAsync(string requirementId, string description, string? context = null)
    {
        var contextSection = string.IsNullOrEmpty(context) ? "" : $"\nApplication Context: {context}";
        var prompt = $"""
            You are a security consultant providing remediation guidance for an OWASP ASVS requirement that is not compliant.

            Requirement ID: {requirementId}
            Description: {description}{contextSection}

            Provide specific, actionable remediation steps including:
            1. Immediate actions to take
            2. Code examples or configuration changes (if applicable)
            3. Testing and verification steps
            4. References to relevant standards or documentation

            Focus on practical, implementable solutions.
            """;

        return await CallAiApiAsync(prompt);
    }

    public async Task<string> AskQuestionAsync(string question, string? contextRequirementId = null)
    {
        var contextSection = string.IsNullOrEmpty(contextRequirementId) ? "" :
            $"\nContext: The user is reviewing ASVS requirement {contextRequirementId}.";
        var prompt = $"""
            You are an OWASP ASVS security expert and consultant.{contextSection}

            User question: {question}

            Provide a helpful, accurate, and practical answer focused on application security best practices.
            """;

        return await CallAiApiAsync(prompt);
    }

    private async Task<string> CallAiApiAsync(string prompt)
    {
        var apiKey = configuration["AI:ApiKey"];
        var provider = configuration["AI:Provider"] ?? "anthropic";
        var model = configuration["AI:Model"] ?? "claude-3-haiku-20240307";

        if (string.IsNullOrEmpty(apiKey))
            return GenerateFallbackResponse(prompt);

        try
        {
            if (provider.Equals("anthropic", StringComparison.OrdinalIgnoreCase))
                return await CallAnthropicAsync(prompt, apiKey, model);
            else if (provider.Equals("openai", StringComparison.OrdinalIgnoreCase))
                return await CallOpenAiAsync(prompt, apiKey, model);

            return GenerateFallbackResponse(prompt);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "AI API call failed");
            return "The AI assistant is temporarily unavailable. Please consult the OWASP ASVS documentation directly at https://owasp.org/www-project-application-security-verification-standard/";
        }
    }

    private async Task<string> CallAnthropicAsync(string prompt, string apiKey, string model)
    {
        var client = httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Add("x-api-key", apiKey);
        client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var payload = new
        {
            model,
            max_tokens = 1024,
            messages = new[] { new { role = "user", content = prompt } }
        };

        var response = await client.PostAsync(
            "https://api.anthropic.com/v1/messages",
            new StringContent(JsonSerializer.Serialize(payload, JsonOpts), Encoding.UTF8, "application/json"));

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString() ?? string.Empty;
    }

    private async Task<string> CallOpenAiAsync(string prompt, string apiKey, string model)
    {
        var client = httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var payload = new
        {
            model,
            messages = new[] { new { role = "user", content = prompt } },
            max_tokens = 1024
        };

        var response = await client.PostAsync(
            "https://api.openai.com/v1/chat/completions",
            new StringContent(JsonSerializer.Serialize(payload, JsonOpts), Encoding.UTF8, "application/json"));

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
    }

    private static string GenerateFallbackResponse(string prompt)
    {
        if (prompt.Contains("explain", StringComparison.OrdinalIgnoreCase))
            return "To get AI-powered explanations, please configure an AI API key in the application settings (appsettings.json). " +
                   "Supported providers: Anthropic Claude and OpenAI GPT. Once configured, the AI assistant will provide detailed explanations and remediation guidance.";

        return "AI assistant is not configured. Please add your API key to enable this feature. " +
               "Refer to the OWASP ASVS documentation at https://owasp.org/www-project-application-security-verification-standard/ for guidance.";
    }
}
