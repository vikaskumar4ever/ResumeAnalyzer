# Resume Analyzer

Compare a short résumé with a job description in a .NET 10 web app. See skills mentioned in both texts, then optionally ask Azure OpenAI for a writing prompt and a practice exercise. The example uses a fictional railway booking project.

## Run on your Mac

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) if needed. Open Terminal in the extracted project folder and run

```bash
dotnet --version
dotnet run --project Api
```

Open [localhost on port 5055](http://localhost:5055) and select **Compare skills**. The built-in example should show **4 of 6**. C#, .NET, Azure Functions and Service Bus appear in both texts. Azure OpenAI and RAG appear only in the job description. Try adding a sentence about a RAG exercise to the sample résumé and compare again. Press Control+C in Terminal to stop the app.

Run the seven xUnit test cases from the same directory with `dotnet test Tests`. The first test run restores packages from NuGet. The tests use a simulated Azure HTTP response and require no cloud credentials.

## How the request works

```mermaid
flowchart TD
    A[Browser] -->|Two text fields| B[ASP.NET Core API]
    B --> C[Local skill matcher]
    C --> D{Feedback enabled and configured?}
    D -->|Yes, with detected skills| E[Send skill labels to Azure OpenAI]
    E --> F[Comparison with feedback or warning]
    D -->|No| G[Local comparison]
```

- `Api/Program.cs` wires up the API, checks input lengths and handles unavailable feedback.
- `Api/SkillMatcher.cs` contains a small dictionary of aliases and regular expressions. Each label counts once. Add more aliases here and test them in `Tests/AnalyzerTests.cs`.
- `Api/AzureCoach.cs` sends the two lists of canonical skill names as model input. The raw job description and résumé stay on the local server. The app does not store either text in a database.
- `Api/wwwroot/index.html` provides the form and renders results without a frontend build step.

The matcher can miss synonyms and does not understand negation, proficiency or whether a listed skill is optional. Treat each result as a prompt to review your wording. Only describe experience you actually have.

## Try the API

With the app running, use a second terminal.

```bash
curl -s http://localhost:5055/api/analyze \
  -H 'Content-Type: application/json' \
  -d '{"resume":"Built C# APIs on .NET","jobDescription":"C#, ASP.NET Core and RAG","useAzure":false}'
```

Expected response

```json
{
  "review": {
    "mentioned": ["C#", ".NET"],
    "unmentioned": ["RAG"],
    "requiredCount": 3
  },
  "feedback": null,
  "warning": null
}
```

Both fields accept 1 to 12,000 characters and must contain non-whitespace text. A field that fails these checks produces HTTP 400. The server also enforces a 256 KiB request limit.

## Optional Azure OpenAI feedback

Use an existing Azure OpenAI resource that allows key authentication and a deployment compatible with the [v1 chat completions endpoint](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/latest). Cloud calls can incur charges. Stop the app, then run the following in macOS zsh, replacing the two example values. Enter your key only at the hidden terminal prompt.

```zsh
export AZURE_OPENAI_ENDPOINT='https://YOUR-RESOURCE.openai.azure.com/'
export AZURE_OPENAI_DEPLOYMENT='YOUR-DEPLOYMENT-NAME'
read -rs 'AZURE_OPENAI_API_KEY?Azure OpenAI key: '
echo
export AZURE_OPENAI_API_KEY
dotnet run --project Api
```

Refresh the page, check **Include Azure OpenAI feedback** and compare. The app checks configuration at startup. It calls Azure only when you opt in and at least one skill is detected in the job description. If Azure cannot respond, the local comparison remains available. Stop the app and run `unset AZURE_OPENAI_API_KEY AZURE_OPENAI_ENDPOINT AZURE_OPENAI_DEPLOYMENT` to clear the shell settings.

Keep this demo on localhost. It has no user authentication or public usage controls. Never commit real résumés, keys or credentials.

## Interview practice

**Why separate matching from the model?** Local matching makes the detected labels reproducible. The optional model call generates writing advice and can fail independently.

**How do you test the Azure integration without spending money?** Inject an HTTP handler that captures the outgoing request, verifies its endpoint and payload, then returns a sample response.

**What would you improve next?** Add a test for negation such as “no Docker experience” and decide how to show ambiguous results to the user.
