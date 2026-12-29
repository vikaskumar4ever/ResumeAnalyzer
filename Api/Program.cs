using ResumeAnalyzer;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 256 * 1024);
var azure = AzureSettings.From(builder.Configuration);
builder.Services.AddSingleton(azure);
builder.Services.AddHttpClient<AzureCoach>(client => client.Timeout = TimeSpan.FromSeconds(35))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/status", () => new { azureReady = azure.IsConfigured });
app.MapPost("/api/analyze", AnalyzeAsync);
app.Run();

static async Task<IResult> AnalyzeAsync(ReviewRequest request, AzureCoach coach,
    AzureSettings settings, CancellationToken cancellationToken)
{
    if (string.IsNullOrWhiteSpace(request.Resume) || string.IsNullOrWhiteSpace(request.JobDescription)
        || request.Resume.Length > 12000 || request.JobDescription.Length > 12000)
        return Results.BadRequest(new { error = "Enter between 1 and 12,000 characters in each field." });

    var review = SkillMatcher.Compare(request.Resume, request.JobDescription);
    string? feedback = null;
    string? warning = null;
    if (request.UseAzure && review.RequiredCount > 0)
    {
        if (!settings.IsConfigured)
            warning = "Azure is not configured. Showing your local comparison.";
        else
        {
            try
            {
                feedback = await coach.SuggestAsync(review, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException
                or InvalidDataException || ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
            {
                warning = "Azure feedback is unavailable. Check the deployment, credentials and quota. Your local results are still available.";
            }
        }
    }
    return Results.Ok(new { review, feedback, warning });
}

public sealed record ReviewRequest(string? Resume, string? JobDescription, bool UseAzure = false);
