using ResumeAnalyzer.Domain;

namespace ResumeAnalyzer.Application;

public sealed class AnalyzeResume(IFeedbackProvider provider)
{
    public const int MaxCharacters = 12_000;
    public bool FeedbackAvailable => provider.IsConfigured;

    public async Task<AnalysisResult> ExecuteAsync(string? resume, string? jobDescription,
        bool requestFeedback, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(resume) || resume.Length > MaxCharacters ||
            string.IsNullOrWhiteSpace(jobDescription) || jobDescription.Length > MaxCharacters)
            throw new InvalidAnalysisInputException();

        var review = SkillMatcher.Compare(resume, jobDescription);
        if (!requestFeedback || review.RequiredCount == 0)
            return new AnalysisResult(review);

        if (!provider.IsConfigured)
            return new AnalysisResult(review, Warning: "Azure is not configured. Showing your local comparison.");

        var advice = await provider.SuggestAsync(review, cancellationToken);
        return string.IsNullOrWhiteSpace(advice)
            ? new AnalysisResult(review, Warning: "Azure feedback is unavailable. Your local results are still available.")
            : new AnalysisResult(review, advice);
    }
}

public sealed class InvalidAnalysisInputException()
    : Exception("Enter between 1 and 12,000 characters in each field.");
