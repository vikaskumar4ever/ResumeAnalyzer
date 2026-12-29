using ResumeAnalyzer.Domain;

namespace ResumeAnalyzer.Application;

public interface IFeedbackProvider
{
    bool IsConfigured { get; }

    // Receive only canonical skill labels. Null means a temporary failure.
    Task<string?> SuggestAsync(SkillReview review, CancellationToken cancellationToken);
}
