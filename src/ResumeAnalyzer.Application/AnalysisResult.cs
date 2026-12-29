using ResumeAnalyzer.Domain;

namespace ResumeAnalyzer.Application;

public sealed record AnalysisResult(SkillReview Review, string? Feedback = null, string? Warning = null);
