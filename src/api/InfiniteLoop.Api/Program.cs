using InfiniteLoop.Api;
using InfiniteLoop.Api.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiServices();

var app = builder.Build();

// One-shot command for the compose stack and CI: dotnet InfiniteLoop.Api.dll migrate [--seed]
if (args.Contains("migrate"))
{
    await app.Services.MigrateDatabaseAsync(seed: args.Contains("--seed"));
    return;
}

app.UseApiPipeline();
app.MapApi();
app.Run();

public partial class Program;
