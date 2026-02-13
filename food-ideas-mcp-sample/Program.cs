using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FoodIdeasMcpSample.Services;


var builder = WebApplication.CreateBuilder(args);

// Configure all logs to go to stderr (stdout is used for the MCP protocol messages).
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

// Register HttpClient for FoodIdeaService
builder.Services.AddHttpClient<FoodIdeaService>();

// Register the FoodIdeaService
builder.Services.AddScoped<FoodIdeaService>();

// Add the MCP services: the transport to use (stdio) and the tools to register.
// builder.Services
//     .AddMcpServer()
//     .WithStdioServerTransport()
//     .WithTools<RandomNumberTools>()
//     .WithTools<FoodIdeaTools>();

// await builder.Build().RunAsync();

builder.Services
       .AddMcpServer()
       .WithHttpTransport()
       .WithTools<FoodIdeaTools>();

//builder.Services.AddHttpClient();

var app = builder.Build();

app.MapMcp();

// Use ASPNETCORE_URLS environment variable (defaults to http://localhost:3000 for local dev)
var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://localhost:3000";
app.Run();
