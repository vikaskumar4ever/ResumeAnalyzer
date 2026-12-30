using ResumeAnalyzer.Application;
using ResumeAnalyzer.Infrastructure;

namespace ResumeAnalyzer.WebApi;

public static class Program
{
    public static Task Main(string[] args) => Build(args).RunAsync();

    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ApplicationName = typeof(Program).Assembly.GetName().Name
        });
        builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 256 * 1024);
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddProblemDetails();
        builder.Services.AddScoped<AnalyzeResume>();
        var config = builder.Configuration;
        builder.Services.AddSingleton(AzureSettings.From(config["AZURE_OPENAI_ENDPOINT"],
            config["AZURE_OPENAI_DEPLOYMENT"], config["AZURE_OPENAI_API_KEY"]));
        builder.Services.AddHttpClient<IFeedbackProvider, AzureCoach>(client =>
            client.Timeout = TimeSpan.FromSeconds(35))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        var app = builder.Build();
        app.UseExceptionHandler();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.MapControllers();
        return app;
    }
}
