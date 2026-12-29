namespace ResumeAnalyzer.WebApi;

public sealed class AnalysisRequest
{
    public string? Resume { get; init; }
    public string? JobDescription { get; init; }
    public bool UseAzure { get; init; }
}

public sealed record StatusResponse(bool AzureReady);
public sealed record InputError(string Error);
