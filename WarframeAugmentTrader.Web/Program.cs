using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

// Configure logging for the ASP project
builder.Logging.AddSimpleConsole(options =>
{
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
    options.IncludeScopes = true;
    options.SingleLine = true;
});

var app = builder.Build();

app.MapGet("/health", (ILogger<Program> logger) =>
{
    logger.LogInformation("Health check requested");

    return Results.Ok(new
    {
        status = "ok",
        service = "WarframeAugmentTrader"
    });
});

app.Run();