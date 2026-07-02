using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Prozorro.Analytics.Api.Data;
using Prozorro.Analytics.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres")
    .AddCheck<ProzorroApiHealthCheck>("prozorro-api");

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("api", limiter =>
    {
        limiter.PermitLimit = builder.Configuration.GetValue("RateLimiting:PermitLimit", 120);
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 20;
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
});

var postgresConnectionString = builder.Configuration["PROZORRO_POSTGRES"]
    ?? builder.Configuration["Database:ConnectionString"]
    ?? "Host=127.0.0.1;Port=55432;Database=prozorro_analytics;Username=prozorro;Password=prozorro";

builder.Services.AddDbContext<ProzorroDbContext>(options =>
    options.UseNpgsql(postgresConnectionString));

builder.Services.AddHttpClient<ProzorroApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Prozorro:BaseUrl"] ?? "https://public-api.prozorro.gov.ua/api/2.5/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient("prozorro-health", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Prozorro:BaseUrl"] ?? "https://public-api.prozorro.gov.ua/api/2.5/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddSingleton<ProzorroApiThrottle>();
builder.Services.AddSingleton<ImportQueue>();
builder.Services.AddScoped<ProzorroImportService>();
builder.Services.AddScoped<ImportRunService>();
builder.Services.AddScoped<AnalyticsService>();
builder.Services.AddHostedService<QueuedImportWorker>();
builder.Services.AddHostedService<ScheduledImportWorker>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProzorroDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .WithName("Health");

app.MapHealthChecks("/health/ready");

app.MapPost("/api/import", async (
        int? maxPages,
        int? maxDetails,
        string? offset,
        ProzorroImportService importService,
        CancellationToken cancellationToken) =>
    {
        var result = await importService.RunAsync(
            maxPages.GetValueOrDefault(1),
            maxDetails.GetValueOrDefault(50),
            offset,
            cancellationToken);

        return Results.Ok(result);
    })
    .RequireRateLimiting("api")
    .WithName("ImportTenders")
    .WithOpenApi();

app.MapPost("/api/import/jobs", async (
        int? maxPages,
        int? maxDetails,
        string? offset,
        ImportRunService runService,
        ImportQueue queue,
        CancellationToken cancellationToken) =>
    {
        var run = await runService.CreateQueuedRunAsync(cancellationToken);
        await queue.EnqueueAsync(
            new ImportQueueItem(
                run.Id,
                maxPages.GetValueOrDefault(1),
                maxDetails.GetValueOrDefault(50),
                offset),
            cancellationToken);

        return Results.Accepted($"/api/import/runs/{run.Id}", new
        {
            importRunId = run.Id,
            statusUrl = $"/api/import/runs/{run.Id}"
        });
    })
    .RequireRateLimiting("api")
    .WithName("QueueImport")
    .WithOpenApi();

app.MapGet("/api/import/runs/latest", async (
        ImportRunService runService,
        CancellationToken cancellationToken) =>
    {
        var result = await runService.GetLatestAsync(cancellationToken);
        return result is null ? Results.NotFound() : Results.Ok(result);
    })
    .WithName("GetLatestImportRun")
    .WithOpenApi();

app.MapGet("/api/import/runs/{id:long}", async (
        long id,
        ImportRunService runService,
        CancellationToken cancellationToken) =>
    {
        var result = await runService.GetAsync(id, cancellationToken);
        return result is null ? Results.NotFound() : Results.Ok(result);
    })
    .WithName("GetImportRun")
    .WithOpenApi();

app.MapGet("/api/analytics/savings", async (
        AnalyticsService analytics,
        CancellationToken cancellationToken) =>
    {
        var result = await analytics.GetTotalSavingsAsync(cancellationToken);
        return Results.Ok(result);
    })
    .RequireRateLimiting("api")
    .WithName("GetSavings")
    .WithOpenApi();

app.MapGet("/api/analytics/top-procurers", async (
        int? limit,
        AnalyticsService analytics,
        CancellationToken cancellationToken) =>
    {
        var result = await analytics.GetTopProcurersAsync(limit.GetValueOrDefault(5), cancellationToken);
        return Results.Ok(result);
    })
    .RequireRateLimiting("api")
    .WithName("GetTopProcurers")
    .WithOpenApi();

app.MapGet("/api/analytics/top-suppliers", async (
        int? limit,
        AnalyticsService analytics,
        CancellationToken cancellationToken) =>
    {
        var result = await analytics.GetTopSuppliersAsync(limit.GetValueOrDefault(5), cancellationToken);
        return Results.Ok(result);
    })
    .RequireRateLimiting("api")
    .WithName("GetTopSuppliers")
    .WithOpenApi();

app.Run();
