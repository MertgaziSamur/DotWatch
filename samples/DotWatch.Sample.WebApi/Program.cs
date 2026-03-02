using DotWatch.AspNetCore;
using DotWatch.Core.Configuration;
using DotWatch.EntityFrameworkCore;
using DotWatch.EntityFrameworkCore.Interceptors;
using DotWatch.Exporter.Prometheus;
using DotWatch.Storage.Relational;
using DotWatch.Sample.WebApi.Data;
using DotWatch.Sample.WebApi.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});

// DotWatch configuration
builder.Services.AddDotWatch(options =>
{
    options.CollectionInterval = TimeSpan.FromSeconds(3);
    options.EnableDeadlockDetection = true;
    options.EnableContentionMonitoring = true;
    options.EnableProcessRuntimeCollector = true;
    options.EnableNetworkIOCollector = true;
    options.EnableExceptionTracking = true;
    options.EnableLockContentionAnalysis = true;
    options.EnableAsyncDiagnostics = true;
    options.CpuThreshold = new CpuAlertThreshold { WarningPercent = 70, CriticalPercent = 90 };
    options.MemoryThreshold = new MemoryAlertThreshold { WarningMegabytes = 256, CriticalMegabytes = 512 };
    options.Reporter.EnableConsoleReporter = true;
});

builder.Services.AddDotWatchEntityFramework(options =>
{
    options.SlowQueryThreshold = TimeSpan.FromMilliseconds(200);
    options.EnableNPlusOneDetection = true;
    options.NPlusOneThreshold = 3;
});

// DotWatch relational storage (SqlServer for sample)
builder.Services.AddDotWatchRelationalStorage(options =>
{
    options.DatabaseType = DatabaseType.SqlServer;
    options.ConnectionString = "Data Source=***;Initial Catalog=***;User Id=***;Password=***;Connect Timeout=30;Encrypt=False;TrustServerCertificate=True;ApplicationIntent=ReadWrite;MultiSubnetFailover=False;";
    options.RetentionDays = 7;
    options.BatchSize = 50;
    options.FlushInterval = TimeSpan.FromSeconds(5);
});

// DotWatch Prometheus exporter (Grafana integration)
builder.Services.AddDotWatchPrometheus();

// EF Core with DotWatch interceptor
builder.Services.AddDbContext<SampleDbContext>((sp, options) =>
{
    options.UseSqlServer("Data Source=***;Initial Catalog=***;User Id=***;Password=***;Connect Timeout=30;Encrypt=False;TrustServerCertificate=True;ApplicationIntent=ReadWrite;MultiSubnetFailover=False;");
    options.AddInterceptors(sp.GetRequiredService<DotWatchDbCommandInterceptor>());
});

var app = builder.Build();

// Ensure databases are created
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
    db.Database.EnsureCreated();
}
await app.Services.EnsureDotWatchDatabaseAsync();

app.UseDotWatch();

// --- Product CRUD Endpoints ---

app.MapGet("/api/products", async (SampleDbContext db) =>
    await db.Products.Include(p => p.Category).ToListAsync());

app.MapGet("/api/products/{id:int}", async (int id, SampleDbContext db) =>
    await db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id)
        is { } product ? Results.Ok(product) : Results.NotFound());

app.MapPost("/api/products", async (SampleDbContext db, Product product) =>
{
    db.Products.Add(product);
    await db.SaveChangesAsync();
    return Results.Created($"/api/products/{product.Id}", product);
});

// --- Stress Test Endpoints ---

app.MapGet("/api/stress/cpu", () =>
{
    double result = 0;
    for (int i = 0; i < 50_000_000; i++)
        result += Math.Sqrt(i) * Math.Sin(i);
    return Results.Ok(new { Result = result, Message = "CPU stress test completed" });
});

app.MapGet("/api/stress/memory", () =>
{
    var lists = new List<byte[]>();
    for (int i = 0; i < 100; i++)
        lists.Add(new byte[1024 * 1024]);
    GC.Collect();
    return Results.Ok(new { AllocatedMB = lists.Count, Message = "Memory stress test completed" });
});

app.MapGet("/api/stress/deadlock", () =>
{
    var lock1 = new object();
    var lock2 = new object();
    var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

    var tasks = new List<Task>();
    for (int i = 0; i < 10; i++)
    {
        tasks.Add(Task.Run(() =>
        {
            while (!cts.Token.IsCancellationRequested)
            {
                lock (lock1) { lock (lock2) { Thread.SpinWait(1000); } }
            }
        }));
        tasks.Add(Task.Run(() =>
        {
            while (!cts.Token.IsCancellationRequested)
            {
                lock (lock2) { lock (lock1) { Thread.SpinWait(1000); } }
            }
        }));
    }

    try { Task.WhenAll(tasks).Wait(TimeSpan.FromSeconds(6)); } catch { /* expected */ }

    return Results.Ok(new { Message = "Deadlock/contention stress test completed" });
});

app.MapGet("/api/stress/n-plus-one", async (SampleDbContext db) =>
{
    var categories = await db.Categories.ToListAsync();
    var results = new List<object>();
    foreach (var category in categories)
    {
        var products = await db.Products.Where(p => p.CategoryId == category.Id).ToListAsync();
        results.Add(new { Category = category.Name, ProductCount = products.Count });
    }
    return Results.Ok(results);
});

app.MapGet("/api/stress/slow-query", async (SampleDbContext db) =>
{
    await Task.Delay(300);
    var products = await db.Products.Include(p => p.Category).ToListAsync();
    await Task.Delay(300);
    return Results.Ok(new { Products = products, Message = "Slow query simulation completed" });
});

app.MapGet("/api/stress/network", async () =>
{
    using var client = new HttpClient();
    var tasks = Enumerable.Range(0, 5).Select(async _ =>
    {
        try { await client.GetStringAsync("https://httpbin.org/get"); }
        catch { /* swallow for stress test */ }
    });
    await Task.WhenAll(tasks);
    return Results.Ok(new { Message = "Network stress test completed - 5 HTTP requests made" });
});

app.MapGet("/api/stress/exceptions", () =>
{
    int count = 0;
    for (int i = 0; i < 100; i++)
    {
        try { throw new InvalidOperationException($"Stress test exception #{i}"); }
        catch { count++; }
    }
    return Results.Ok(new { ExceptionsThrown = count, Message = "Exception stress test completed" });
});

app.MapGet("/api/stress/threadpool", async () =>
{
    var tasks = Enumerable.Range(0, 200).Select(_ => Task.Run(() =>
    {
        Thread.Sleep(500);
    }));
    await Task.WhenAll(tasks);
    return Results.Ok(new { Message = "ThreadPool stress test completed - 200 blocking tasks executed" });
});

// DotWatch endpoints
app.MapDotWatch();

// Prometheus metrics endpoint
app.MapDotWatchPrometheus("/metrics");

app.Run();
