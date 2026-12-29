using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using ResumeAnalyzer.WebApi;
using Xunit;

namespace ResumeAnalyzer.Tests;

// Use an ephemeral loopback port and explicitly clear all real cloud settings.
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly WebApplication app = Program.Build([
        "--urls=http://127.0.0.1:0", "--AZURE_OPENAI_ENDPOINT=", "--AZURE_OPENAI_DEPLOYMENT=",
        "--AZURE_OPENAI_API_KEY=", "--Logging:LogLevel:Default=Error"
    ]);
    public HttpClient Client { get; } = new();

    public async Task InitializeAsync()
    {
        await app.StartAsync();
        Client.BaseAddress = new Uri(app.Urls.Single());
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await app.DisposeAsync();
    }
}

public class ApiTests(ApiFixture server) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task StatusReportsLocalMode()
    {
        var data = await server.Client.GetFromJsonAsync<JsonElement>("/api/status");
        Assert.False(data.GetProperty("azureReady").GetBoolean());
    }

    [Fact]
    public async Task RealPostReturnsThePublishedJsonContract()
    {
        using var res = await server.Client.PostAsJsonAsync("/api/analyze", new
        {
            resume = "C#, ASP.NET Core, Azure Functions and Service Bus",
            jobDescription = "C#, .NET, Azure Functions, Service Bus, Azure OpenAI, RAG",
            useAzure = false
        });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("application/json", res.Content.Headers.ContentType?.MediaType);
        var body = await res.Content.ReadAsStringAsync();
        Console.WriteLine(body);
        var json = JsonSerializer.Deserialize<JsonElement>(body);
        var review = json.GetProperty("review");
        Assert.Equal(6, review.GetProperty("requiredCount").GetInt32());
        Assert.Equal(new[] { "C#", ".NET", "Azure Functions", "Service Bus" },
            review.GetProperty("mentioned").Deserialize<string[]>());
        Assert.Equal(new[] { "Azure OpenAI", "RAG" }, review.GetProperty("unmentioned").Deserialize<string[]>());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("feedback").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("warning").ValueKind);
    }

    [Theory]
    [InlineData(null, "RAG")]
    [InlineData("C#", "  ")]
    public async Task InvalidTextReturns400(string? resume, string jobDescription)
    {
        using var res = await server.Client.PostAsJsonAsync("/api/analyze", new { resume, jobDescription });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("12,000", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task MissingAzureConfigurationReturnsLocalResultWithWarning()
    {
        using var res = await server.Client.PostAsJsonAsync("/api/analyze",
            new { resume = "C#", jobDescription = "C#", useAzure = true });
        res.EnsureSuccessStatusCode();
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("not configured", json.GetProperty("warning").GetString());
        Assert.Equal(1, json.GetProperty("review").GetProperty("requiredCount").GetInt32());
    }
}
