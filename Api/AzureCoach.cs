using System.Text.Json;
using System.Net.Http.Json;

namespace ResumeAnalyzer;

public sealed class AzureSettings
{
    public Uri? ChatUrl { get; private init; }
    public string? Deployment { get; private init; }
    public string? Key { get; private init; }
    public bool IsConfigured => ChatUrl != null && !string.IsNullOrWhiteSpace(Deployment)
        && !string.IsNullOrWhiteSpace(Key);

    public static AzureSettings From(IConfiguration config)
    {
        if (!Uri.TryCreate(config["AZURE_OPENAI_ENDPOINT"], UriKind.Absolute, out var resource)
            || resource.Scheme != Uri.UriSchemeHttps || !resource.IsDefaultPort
            || !resource.Host.EndsWith(".openai.azure.com", StringComparison.OrdinalIgnoreCase)
            || resource.UserInfo.Length != 0 || resource.AbsolutePath != "/"
            || resource.Query.Length != 0 || resource.Fragment.Length != 0)
            return new AzureSettings();

        return new AzureSettings
        {
            ChatUrl = new Uri(resource, "/openai/v1/chat/completions"),
            Deployment = config["AZURE_OPENAI_DEPLOYMENT"],
            Key = config["AZURE_OPENAI_API_KEY"]
        };
    }
}

public sealed class AzureCoach(HttpClient http, AzureSettings settings)
{
    public async Task<string> SuggestAsync(SkillReview review, CancellationToken cancellationToken)
    {
        if (!settings.IsConfigured) throw new InvalidOperationException("Azure is not configured.");
        var body = new
        {
            model = settings.Deployment,
            messages = new[]
            {
                new { role = "system", content = """
                    You are a resume writing coach. Use only the supplied skill labels.
                    Return plain text in at most 100 words. Give one question to help the user
                    substantiate a mentioned skill and one small practice exercise for a skill
                    absent from the resume. If a list is empty, skip its item. Never invent
                    experience, qualifications, metrics or conclusions about job suitability.
                    """ },
                new { role = "user", content = JsonSerializer.Serialize(new
                    { mentioned = review.Mentioned, absentFromText = review.Unmentioned }) }
            },
            max_completion_tokens = 600
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, settings.ChatUrl)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("api-key", settings.Key);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Completion>(cancellationToken);
        var answer = result?.Choices?.FirstOrDefault()?.Message?.Content;
        return string.IsNullOrWhiteSpace(answer)
            ? throw new InvalidDataException("No usable feedback was returned.")
            : answer.Trim();
    }

    private sealed record Completion(Choice[]? Choices);
    private sealed record Choice(Message? Message);
    private sealed record Message(string? Content);
}
