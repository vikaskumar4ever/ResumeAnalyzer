using System.Text.RegularExpressions;

namespace ResumeAnalyzer;

public sealed record SkillReview(string[] Mentioned, string[] Unmentioned)
{
    public int RequiredCount => Mentioned.Length + Unmentioned.Length;
}

public static class SkillMatcher
{
    // Only these canonical labels can be included in an Azure request.
    private static readonly (string Name, Regex Pattern)[] Skills =
    [
        Skill("C#", @"c#|c sharp"),
        Skill(".NET", @"\.net(?: core)?|dotnet|asp\.net(?: core)?"),
        Skill("REST", @"rest(?:ful)?"),
        Skill("SQL Server", @"sql server|mssql"),
        Skill("Azure SQL", @"azure sql"),
        Skill("Azure Functions", @"azure functions?"),
        Skill("Service Bus", @"(?:azure )?service bus"),
        Skill("API Management", @"api management|apim"),
        Skill("Event Grid", @"event grid"),
        Skill("Logic Apps", @"logic apps?"),
        Skill("Key Vault", @"key vault"),
        Skill("Application Insights", @"application insights|app insights"),
        Skill("Cosmos DB", @"cosmos ?db"),
        Skill("Azure AI Search", @"azure (?:ai|cognitive) search"),
        Skill("Azure OpenAI", @"azure open ?ai"),
        Skill("RAG", @"rag|retrieval[ -]augmented generation"),
        Skill("Embeddings", @"embeddings?"),
        Skill("Semantic Kernel", @"semantic kernel"),
        Skill("Docker", @"docker"),
        Skill("Kubernetes", @"kubernetes|k8s"),
        Skill("Azure DevOps", @"azure devops"),
        Skill("GitHub Actions", @"github actions"),
        Skill("xUnit", @"xunit"),
        Skill("Python", @"python"),
        Skill("Angular", @"angular"),
        Skill("React", @"react(?:\.js)?")
    ];

    private static (string, Regex) Skill(string name, string aliases) =>
        (name, new Regex($@"(?<![\p{{L}}\p{{N}}_])(?:{aliases})(?![\p{{L}}\p{{N}}_])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)));

    public static SkillReview Compare(string resume, string jobDescription)
    {
        var mentioned = new List<string>();
        var unmentioned = new List<string>();
        foreach (var (label, pattern) in Skills)
        {
            if (!pattern.IsMatch(jobDescription)) continue;
            var list = pattern.IsMatch(resume) ? mentioned : unmentioned;
            list.Add(label);
        }
        return new SkillReview(mentioned.ToArray(), unmentioned.ToArray());
    }
}
