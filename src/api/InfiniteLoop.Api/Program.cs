using InfiniteLoop.Api;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiServices();

var app = builder.Build();
app.UseApiPipeline();
app.MapApi();
app.Run();

public partial class Program;
