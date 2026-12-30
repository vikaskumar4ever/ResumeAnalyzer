# Resume Analyzer

A .NET 10 Web API that compares a résumé with a job description. Skill matching runs locally. Optional Azure OpenAI feedback uses only the names of matched and missing skills. There is no database, and the API does not save the submitted text.

## API response

The [local sample request](ResumeAnalyzer.http) to `POST /api/analyze` returned **200 OK**. Four of six skills appeared in the résumé. With `useAzure` set to `false`, the API skipped cloud feedback.

![Resume Analyzer returns 200 OK with C#, .NET, Azure Functions and Service Bus matched. Azure OpenAI and RAG are missing.](docs/api-response.png)

## Run locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run these commands from the repository root.

```bash
dotnet restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
dotnet run --project src/ResumeAnalyzer.WebApi
```

Open [localhost:5055](http://localhost:5055) for a browser demo. Select **Compare skills** to run the fictional railway booking example. You can also send requests directly from [ResumeAnalyzer.http](ResumeAnalyzer.http) or use the curl command below. Neither option requires Azure credentials. Stop the API with Control+C.

## Clean Architecture

| Project | Responsibility | Project references |
| --- | --- | --- |
| [Domain](src/ResumeAnalyzer.Domain) | Recognise skills, resolve aliases and count each requirement once. | None |
| [Application](src/ResumeAnalyzer.Application) | Validate the input, run the comparison and decide when to ask for feedback through `IFeedbackProvider`. | Domain |
| [Infrastructure](src/ResumeAnalyzer.Infrastructure) | Validate Azure settings, call Azure OpenAI and handle service failures. | Application, Domain |
| [WebApi](src/ResumeAnalyzer.WebApi) | Bind HTTP requests, map responses, register dependencies and serve the optional demo. | Application, Infrastructure |
| [Tests](tests/ResumeAnalyzer.Tests) | Run xUnit tests for the core rules, dependency direction, HTTP contracts and simulated Azure responses. | All four projects |

```mermaid
flowchart TD
    W["WebApi · Program.cs"] -->|registers AzureCoach| I["Infrastructure"]
    W --> C["AnalysisController"]
    C --> A["Application · AnalyzeResume"]
    I -->|implements IFeedbackProvider| A
    A --> D["Domain · SkillMatcher"]
    I -->|uses SkillReview| D
```

The controller calls a single use case. The application owns the feedback interface. Only the composition root in `Program.cs` selects the Azure implementation. Domain and Application have no ASP.NET Core dependencies.

## API examples

`GET /api/status` returns `{"azureReady":false}` without Azure settings. This flag checks configuration only.

### POST /api/analyze

```bash
curl -sS http://localhost:5055/api/analyze \
  -H 'Content-Type: application/json' \
  -d '{"resume":"C#, ASP.NET Core, Azure Functions and Service Bus","jobDescription":"C#, .NET, Azure Functions, Service Bus, Azure OpenAI, RAG","useAzure":false}'
```

**200 OK** · Four of the six required skills appear in the résumé.

```json
{
  "review": {
    "mentioned": ["C#", ".NET", "Azure Functions", "Service Bus"],
    "unmentioned": ["Azure OpenAI", "RAG"],
    "requiredCount": 6
  },
  "feedback": null,
  "warning": null
}
```

**400 Bad Request** · Both text fields must contain non-whitespace text and be at most 12,000 characters long. The server also limits the entire request body to 256 KiB.

```json
{"error":"Enter between 1 and 12,000 characters in each field."}
```

If `useAzure` is true and feedback cannot be obtained, the API returns the local comparison with a warning. With zero recognised requirements it skips the cloud request. The matcher uses a fixed dictionary. It cannot determine proficiency, negation, or hiring suitability.

## Optional Azure OpenAI feedback

Use an existing Azure OpenAI resource that allows key authentication and a deployment compatible with the [v1 chat completions endpoint](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/latest). Cloud calls can incur charges. Stop the app, then run the following in macOS zsh, replacing the two example values. Enter your key only at the hidden terminal prompt.

```zsh
export AZURE_OPENAI_ENDPOINT='https://YOUR-RESOURCE.openai.azure.com/'
export AZURE_OPENAI_DEPLOYMENT='YOUR-DEPLOYMENT-NAME'
read -rs 'AZURE_OPENAI_API_KEY?Azure OpenAI key: '
echo
export AZURE_OPENAI_API_KEY
dotnet run --project src/ResumeAnalyzer.WebApi
```

Refresh the page, check **Include Azure OpenAI feedback** and compare. The app checks configuration at startup. It calls Azure only when you opt in and at least one skill is detected in the job description. If Azure cannot respond, the local comparison remains available. Stop the app and run `unset AZURE_OPENAI_API_KEY AZURE_OPENAI_ENDPOINT AZURE_OPENAI_DEPLOYMENT` to clear the shell settings.

Keep this demo on localhost. It has no user authentication or public usage controls. Never commit real résumés, keys or credentials.

## Swagger UI

Run `ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/ResumeAnalyzer.WebApi --urls http://localhost:5055` and open http://localhost:5055/swagger. Swagger is enabled only in Development. Try `POST /api/analyze` using the fictional example above with `useAzure: false`; no Azure credentials are required. The existing browser demo remains available at `/`.
