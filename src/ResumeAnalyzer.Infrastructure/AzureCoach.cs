using System.Net.Http.Json;
using System.Text.Json;
using ResumeAnalyzer.Application;
using ResumeAnalyzer.Domain;

namespace ResumeAnalyzer.Infrastructure;

public sealed class AzureCoach(HttpClient http, AzureSettings settings) : IFeedbackProvider
{
    public bool IsConfigured => settings.IsConfigured;

    public async Task<string?> SuggestAsync(SkillReview review, CancellationToken cancellationToken)
    {
        if (!IsConfigured) return null;
        try
        {
            return await RequestFeedbackAsync(review, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient timed out. A caller cancellation must still propagate.
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidDataException)
        {
            // Do not expose the upstream response or credentials to the caller.
            return null;
        }
    }

    private async Task<string> RequestFeedbackAsync(SkillReview review, CancellationToken cancellationToken)
    {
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
