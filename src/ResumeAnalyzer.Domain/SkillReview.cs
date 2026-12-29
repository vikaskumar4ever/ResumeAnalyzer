namespace ResumeAnalyzer.Domain;

public sealed record SkillReview(string[] Mentioned, string[] Unmentioned)
{
    public int RequiredCount => Mentioned.Length + Unmentioned.Length;
}
