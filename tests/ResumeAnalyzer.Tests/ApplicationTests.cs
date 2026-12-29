using ResumeAnalyzer.Application;
using ResumeAnalyzer.Domain;
using Xunit;

namespace ResumeAnalyzer.Tests;

public class ApplicationTests
{
    [Theory]
    [InlineData("C#", false)]
    [InlineData("communication", true)]
    public async Task SkipsProviderUnlessRequestedAndSkillsFound(string job, bool request)
    {
        var provider = new FakeFeedback();
        var result = await new AnalyzeResume(provider).ExecuteAsync("C#", job, request);
        Assert.Equal(0, provider.Calls);
        Assert.Null(result.Feedback);
        Assert.Null(result.Warning);
    }

    [Fact]
    public async Task ReturnsAdviceWhenProviderSucceeds()
    {
        var provider = new FakeFeedback("Practice RAG");
        var result = await new AnalyzeResume(provider).ExecuteAsync("C#", "C# and RAG", true);
        Assert.Equal(1, provider.Calls);
        Assert.Equal("Practice RAG", result.Feedback);
        Assert.Null(result.Warning);
    }

    [Fact]
    public async Task KeepsMatchesOnUnavailableFeedback()
    {
        var result = await new AnalyzeResume(new FakeFeedback()).ExecuteAsync("C#", "C# and RAG", true);
        Assert.Equal("C#", Assert.Single(result.Review.Mentioned));
        Assert.Equal("RAG", Assert.Single(result.Review.Unmentioned));
        Assert.NotNull(result.Warning);
    }

    [Fact]
    public async Task RejectsOversizedInputBeforeCallingProvider()
    {
        var provider = new FakeFeedback();
        await Assert.ThrowsAsync<InvalidAnalysisInputException>(() =>
            new AnalyzeResume(provider).ExecuteAsync(new string('x', 12001), "C#", true));
        Assert.Equal(0, provider.Calls);
    }

    [Fact]
    public async Task PropagatesCallerCancellation()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new AnalyzeResume(new FakeFeedback()).ExecuteAsync("SQL Server", "RAG", true, new CancellationToken(true)));
    }

    [Fact]
    public void CoreAssembliesOnlyDependInwards()
    {
        var domain = typeof(SkillMatcher).Assembly;
        var application = typeof(AnalyzeResume).Assembly;
        Assert.DoesNotContain(domain.GetReferencedAssemblies(), r => r.Name!.StartsWith("ResumeAnalyzer."));
        Assert.Equal(domain.GetName().Name, Assert.Single(application.GetReferencedAssemblies(),
            r => r.Name!.StartsWith("ResumeAnalyzer.")).Name);
        foreach (var assembly in new[] { domain, application })
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name!.StartsWith("Microsoft.AspNetCore"));
    }

    private sealed class FakeFeedback(string? advice = null) : IFeedbackProvider
    {
        public bool IsConfigured => true;
        public int Calls { get; private set; }
        public Task<string?> SuggestAsync(SkillReview review, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(advice);
        }
    }
}
