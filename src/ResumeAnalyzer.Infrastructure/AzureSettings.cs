namespace ResumeAnalyzer.Infrastructure;

public sealed class AzureSettings
{
    public Uri? ChatUrl { get; private init; }
    public string? Deployment { get; private init; }
    public string? Key { get; private init; }
    public bool IsConfigured => ChatUrl != null && !string.IsNullOrWhiteSpace(Deployment)
        && !string.IsNullOrWhiteSpace(Key);

    public static AzureSettings From(string? endpoint, string? deployment, string? key)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var resource)
            || resource.Scheme != Uri.UriSchemeHttps || !resource.IsDefaultPort
            || !resource.Host.EndsWith(".openai.azure.com", StringComparison.OrdinalIgnoreCase)
            || resource.UserInfo.Length != 0 || resource.AbsolutePath != "/"
            || resource.Query.Length != 0 || resource.Fragment.Length != 0)
            return new AzureSettings();

        return new AzureSettings
        {
            ChatUrl = new Uri(resource, "/openai/v1/chat/completions"),
            Deployment = deployment,
            Key = key
        };
    }
}
