using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using ResumeAnalyzer;
using Xunit;

public class AnalyzerTests
{
    [Fact]
    public void MatchesAliasesAndCountsEachSkillOnce()
    {
        var review = SkillMatcher.Compare("ASP.NET Core, C#, APIM, APIM",
            ".NET, C#, API Management, Azure Service Bus and Service Bus");
        Assert.Equal(new[] { "C#", ".NET", "API Management" }, review.Mentioned);
        Assert.Equal(new[] { "Service Bus" }, review.Unmentioned);
        Assert.Equal(4, review.RequiredCount);
    }

    [Fact]
    public void AvoidsMatchesInsideOtherWords()
    {
        var review = SkillMatcher.Compare("storage, reactively, forests, internet", "RAG, React, REST, .NET");
        Assert.Empty(review.Mentioned);
        Assert.Equal(4, review.RequiredCount);
    }

    [Fact]
    public void EmptyVocabularyHasNoScore()
    {
        Assert.Equal(0, SkillMatcher.Compare("Python", "Strong communication").RequiredCount);
    }

    [Theory]
    [InlineData("http://demo.openai.azure.com")]
    [InlineData("https://demo.openai.azure.com.example.org/")]
    [InlineData("https://demo.openai.azure.com/unexpected-path")]
    public void RejectsWrongEndpoints(string endpoint)
    {
        Assert.False(Settings(endpoint).IsConfigured);
    }

    [Fact]
    public async Task SendsOnlyCanonicalSkillLabelsAndReadsTheMockResponse()
    {
        var handler = new FakeAzure();
        using var client = new HttpClient(handler);
        var coach = new AzureCoach(client, Settings("https://demo.openai.azure.com/"));
        var review = SkillMatcher.Compare("Person Example, private@example.org, C#.", "Example Corp, C# and RAG");
        var response = await coach.SuggestAsync(review, CancellationToken.None);
        Assert.Equal("Try a retrieval exercise.", response);
        Assert.Equal("""{"mentioned":["C#"],"absentFromText":["RAG"]}""", handler.UserMessage);
    }

    private static AzureSettings Settings(string endpoint) => AzureSettings.From(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AZURE_OPENAI_ENDPOINT"] = endpoint,
            ["AZURE_OPENAI_API_KEY"] = "fake-test-key",
            ["AZURE_OPENAI_DEPLOYMENT"] = "test-deployment"
        }).Build());

    private sealed class FakeAzure : HttpMessageHandler
    {
        public string? UserMessage { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://demo.openai.azure.com/openai/v1/chat/completions", request.RequestUri?.AbsoluteUri);
            Assert.Equal("fake-test-key", request.Headers.GetValues("api-key").Single());
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            Assert.Equal("test-deployment", json.RootElement.GetProperty("model").GetString());
            UserMessage = json.RootElement.GetProperty("messages")[1].GetProperty("content").GetString();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    choices = new[] { new { message = new { content = "Try a retrieval exercise." } } }
                })
            };
        }
    }
}
