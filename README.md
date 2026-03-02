# DotWatch

**.NET Runtime Monitoring & Diagnostics Library for ASP.NET Core**

DotWatch is a lightweight, extensible runtime monitoring library that provides real-time visibility into your .NET application's health. It collects CPU, memory, GC, thread pool, network, HTTP, and database metrics, detects anomalies like deadlocks, exception storms, N+1 queries, and thread pool starvation, and exports data to Prometheus, OpenTelemetry, and Elasticsearch.

---

## Features

- **50+ Runtime Metrics** -- CPU, memory, GC, thread pool, process, network I/O, HTTP request, and database metrics collected automatically
- **Diagnostic Detectors** -- Deadlock detection, exception storm tracking, lock contention analysis, async diagnostics, thread pool starvation, N+1 query detection, slow query analysis
- **Multiple Storage Backends** -- In-memory ring buffer (default), SQL Server, PostgreSQL, SQLite, JSON file
- **Export Integrations** -- Prometheus (Grafana), OpenTelemetry (OTLP), Elasticsearch (Kibana)
- **Console Dashboard** -- Beautiful real-time terminal dashboard via Spectre.Console
- **EF Core Integration** -- Automatic slow query detection and N+1 query analysis via `DbCommandInterceptor`
- **Minimal Configuration** -- Works out of the box with sensible defaults

---

## Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
- **SQL Server** -- The sample app uses SQL Server for both application data and DotWatch metrics storage. You can use [SQL Server Express](https://www.microsoft.com/en-us/sql-server/sql-server-downloads), LocalDB, or any SQL Server instance.

---

## Getting Started

### 1. Clone the Repository

```bash
git clone https://github.com/YOUR_USERNAME/DotWatch.git
cd DotWatch
```

### 2. Configure the Connection String

Open `samples/DotWatch.Sample.WebApi/Program.cs` and update the two connection strings to match your SQL Server instance:

```csharp
// DotWatch metrics database
builder.Services.AddDotWatchRelationalStorage(options =>
{
    options.DatabaseType = DatabaseType.SqlServer;
    options.ConnectionString = "Data Source=YOUR_SERVER;Initial Catalog=DotWatchMetricsDb;User Id=sa;Password=YOUR_PASSWORD;...";
});

// Sample application database
builder.Services.AddDbContext<SampleDbContext>((sp, options) =>
{
    options.UseSqlServer("Data Source=YOUR_SERVER;Initial Catalog=SampleDb;User Id=sa;Password=YOUR_PASSWORD;...");
});
```

> **Note:** The databases are created automatically on startup via `EnsureCreated()`. No manual migration is needed.

### 3. Build and Run

```bash
dotnet build DotWatch.slnx
dotnet run --project samples/DotWatch.Sample.WebApi
```

The app starts on **http://localhost:5250** and the console dashboard begins updating every 3 seconds.

### 4. Try the Endpoints

```bash
# Product CRUD
curl http://localhost:5250/api/products

# DotWatch metrics (JSON)
curl http://localhost:5250/dotwatch/metrics

# Diagnostic events
curl http://localhost:5250/dotwatch/events

# Prometheus format
curl http://localhost:5250/metrics

# Stress tests
curl http://localhost:5250/api/stress/cpu
curl http://localhost:5250/api/stress/memory
curl http://localhost:5250/api/stress/exceptions
curl http://localhost:5250/api/stress/deadlock
curl http://localhost:5250/api/stress/n-plus-one
curl http://localhost:5250/api/stress/slow-query
curl http://localhost:5250/api/stress/network
curl http://localhost:5250/api/stress/threadpool
```

---

## Using DotWatch in Your Own Project

Reference the DotWatch projects from your application:

```xml
<ProjectReference Include="path/to/src/DotWatch.Core/DotWatch.Core.csproj" />
<ProjectReference Include="path/to/src/DotWatch.AspNetCore/DotWatch.AspNetCore.csproj" />
```

Then register and configure in `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDotWatch();

var app = builder.Build();

app.UseDotWatch();
app.MapDotWatch();

app.Run();
```

That's it. DotWatch will start collecting metrics and serving them at `/dotwatch/*`.

---

## Configuration Reference

### Core Options

```csharp
builder.Services.AddDotWatch(options =>
{
    // Collection interval (default: 5s)
    options.CollectionInterval = TimeSpan.FromSeconds(3);

    // Collectors (all enabled by default)
    options.EnableCpuCollector = true;
    options.EnableMemoryCollector = true;
    options.EnableGcCollector = true;
    options.EnableThreadPoolCollector = true;
    options.EnableProcessRuntimeCollector = true;
    options.EnableNetworkIOCollector = true;

    // Diagnostics (all enabled by default)
    options.EnableDeadlockDetection = true;
    options.EnableContentionMonitoring = true;
    options.EnableExceptionTracking = true;
    options.EnableLockContentionAnalysis = true;
    options.EnableAsyncDiagnostics = true;

    // Alert thresholds
    options.CpuThreshold = new CpuAlertThreshold
    {
        WarningPercent = 70,
        CriticalPercent = 90
    };
    options.MemoryThreshold = new MemoryAlertThreshold
    {
        WarningMegabytes = 512,
        CriticalMegabytes = 1024
    };

    // In-memory storage capacity
    options.Storage.RingBufferCapacity = 10_000;
    options.Storage.EventBufferCapacity = 1_000;

    // Reporters
    options.Reporter.EnableConsoleReporter = true;
    options.Reporter.EnableJsonReporter = false;
    options.Reporter.EnableLoggerReporter = false;
    options.Reporter.JsonOutputPath = "metrics.json";
});
```

### EF Core Integration

```csharp
builder.Services.AddDotWatchEntityFramework(options =>
{
    options.SlowQueryThreshold = TimeSpan.FromMilliseconds(500);
    options.EnableNPlusOneDetection = true;
    options.NPlusOneThreshold = 5;
    options.NPlusOneWindowDuration = TimeSpan.FromSeconds(2);
    options.TrackQueryParameters = false;
});

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    options.UseSqlServer("...");
    options.AddInterceptors(sp.GetRequiredService<DotWatchDbCommandInterceptor>());
});
```

### Relational Storage

```csharp
builder.Services.AddDotWatchRelationalStorage(options =>
{
    options.DatabaseType = DatabaseType.SqlServer; // SqlServer, PostgreSql, Sqlite
    options.ConnectionString = "...";
    options.RetentionDays = 7;
    options.BatchSize = 100;
    options.FlushInterval = TimeSpan.FromSeconds(10);
});

await app.Services.EnsureDotWatchDatabaseAsync();
```

### Prometheus Exporter

```csharp
builder.Services.AddDotWatchPrometheus(options =>
{
    options.MetricPrefix = "dotwatch";
});

app.MapDotWatchPrometheus("/metrics");
```

### OpenTelemetry Exporter

```csharp
builder.Services.AddDotWatchOpenTelemetry(options =>
{
    options.Endpoint = "http://localhost:4317";
    options.Protocol = OtlpProtocol.Grpc;
    options.ExportInterval = TimeSpan.FromSeconds(15);
    options.Headers["Authorization"] = "Bearer ...";
});
```

### Elasticsearch Exporter

```csharp
builder.Services.AddDotWatchElasticsearch(options =>
{
    options.NodeUrls = ["http://localhost:9200"];
    options.IndexPrefix = "dotwatch";
    options.EnableMetricIndexing = true;
    options.EnableEventIndexing = true;
    options.ApiKey = "...";
});
```

---

## Collected Metrics

### CPU
| Metric | Unit | Description |
|--------|------|-------------|
| `cpu.usage_percent` | % | Process CPU usage percentage |
| `cpu.total_processor_time_ms` | ms | Total CPU time consumed by the process |

### Memory
| Metric | Unit | Description |
|--------|------|-------------|
| `memory.working_set_mb` | MB | Physical memory used by the process |
| `memory.private_bytes_mb` | MB | Private memory allocated |
| `memory.gc_total_mb` | MB | Total managed memory reported by GC |
| `memory.gc_heap_size_mb` | MB | GC heap size |
| `memory.gc_fragmentation_percent` | % | GC heap fragmentation ratio |

### Garbage Collection
| Metric | Unit | Description |
|--------|------|-------------|
| `gc.gen0_collections` | count | Total Gen0 collections |
| `gc.gen1_collections` | count | Total Gen1 collections |
| `gc.gen2_collections` | count | Total Gen2 collections (full GC) |
| `gc.gen0_delta` | count | Gen0 collections since last check |
| `gc.gen1_delta` | count | Gen1 collections since last check |
| `gc.gen2_delta` | count | Gen2 collections since last check |
| `gc.total_allocated_mb` | MB | Total bytes allocated over process lifetime |
| `gc.pause_time_percent` | % | Time spent in GC pauses |

### Thread Pool
| Metric | Unit | Description |
|--------|------|-------------|
| `threadpool.worker_threads_active` | threads | Currently active worker threads |
| `threadpool.io_threads_active` | threads | Currently active I/O completion threads |
| `threadpool.worker_threads_max` | threads | Maximum worker thread count |
| `threadpool.thread_count` | threads | Total thread pool thread count |
| `threadpool.pending_work_items` | items | Queued work items waiting for execution |
| `threadpool.completed_work_items` | items | Total completed work items |
| `threadpool.worker_utilization_percent` | % | Worker thread utilization ratio |

### Process & Runtime
| Metric | Unit | Description |
|--------|------|-------------|
| `process.handle_count` | handles | OS handles held by the process |
| `process.uptime_seconds` | s | Process uptime |
| `process.thread_count` | threads | Total OS threads |
| `process.virtual_memory_mb` | MB | Virtual memory size |
| `process.paged_memory_mb` | MB | Paged memory size |
| `runtime.assembly_count` | assemblies | Loaded .NET assemblies |
| `runtime.is_server_gc` | bool | Whether Server GC mode is active |
| `runtime.gc_latency_mode` | enum | Current GC latency mode |

### Network I/O
| Metric | Unit | Description |
|--------|------|-------------|
| `net.bytes_sent` | bytes | Total bytes sent via HTTP |
| `net.bytes_received` | bytes | Total bytes received via HTTP |
| `net.active_connections` | connections | Currently open connections |
| `net.dns_lookups_total` | count | Total DNS lookups performed |
| `net.dns_avg_duration_ms` | ms | Average DNS lookup duration |
| `net.http_requests_started` | count | Outbound HTTP requests started |
| `net.http_requests_failed` | count | Outbound HTTP requests failed |

### HTTP (ASP.NET Core)
| Metric | Unit | Description |
|--------|------|-------------|
| `http.requests_total` | count | Total inbound HTTP requests handled |
| `http.requests_delta` | count | Requests since last collection |
| `http.errors_delta` | count | 5xx errors since last collection |
| `http.avg_duration_ms` | ms | Average request duration |
| `http.max_duration_ms` | ms | Maximum request duration |

### Database (EF Core)
| Metric | Unit | Description |
|--------|------|-------------|
| `db.queries_total` | count | Total database queries executed |
| `db.queries_delta` | count | Queries since last collection |
| `db.slow_queries_delta` | count | Slow queries since last collection |
| `db.avg_query_duration_ms` | ms | Average query duration |
| `db.connection_pool.active` | connections | Active database connections |
| `db.connection_pool.idle` | connections | Idle database connections |
| `db.connection_pool.total_opened` | count | Total connections opened |
| `db.connection_pool.total_closed` | count | Total connections closed |

---

## Diagnostic Detectors

| Detector | What It Detects | Severity |
|----------|-----------------|----------|
| **DeadlockDetector** | Threads stuck waiting while `Monitor.LockContentionCount` is actively growing | Critical |
| **ContentionMonitor** | Lock contention events via `System.Runtime` EventSource | Info |
| **ExceptionTracker** | Exception counts and storm detection (burst exceeding threshold) | Info / Critical |
| **LockContentionAnalyzer** | Lock contention percentiles, hotspots, and lock convoy patterns | Info / Warning |
| **AsyncDiagnosticAnalyzer** | Thread pool starvation and sync-over-async patterns | Warning / Critical |
| **ThreadAnalyzer** | Thread count spikes (+50 sudden) and excessive counts (200+ / 500+) | Warning / Critical |
| **SlowQueryAnalyzer** | EF Core queries exceeding `SlowQueryThreshold` | Warning |
| **QueryFrequencyAnalyzer** | N+1 query pattern detection (same query repeated N times in short window) | Warning |

---

## Sample Application

The `samples/DotWatch.Sample.WebApi` project demonstrates full DotWatch integration:

| Endpoint | What It Tests |
|----------|---------------|
| `GET /api/products` | Product CRUD with EF Core |
| `GET /api/stress/cpu` | Heavy computation -- triggers CPU threshold alerts |
| `GET /api/stress/memory` | Allocates 100MB -- triggers memory alerts and GC activity |
| `GET /api/stress/deadlock` | Lock contention -- triggers DeadlockDetector |
| `GET /api/stress/exceptions` | Throws 100 exceptions -- triggers ExceptionTracker storm |
| `GET /api/stress/n-plus-one` | Queries in a loop -- triggers N+1 detection |
| `GET /api/stress/slow-query` | Artificial delay -- triggers SlowQueryAnalyzer |
| `GET /api/stress/network` | 5 outbound HTTP requests -- shows network I/O metrics |
| `GET /api/stress/threadpool` | 200 blocking tasks -- triggers ThreadAnalyzer spike |

| DotWatch Endpoint | Description |
|-------------------|-------------|
| `GET /dotwatch/metrics` | All collected metrics (JSON) |
| `GET /dotwatch/metrics/{name}` | Specific metric history |
| `GET /dotwatch/events` | Diagnostic events |
| `GET /dotwatch/live` | On-demand snapshot |
| `GET /metrics` | Prometheus scrape endpoint |

---

## Architecture

```
+-------------------------------------------------------------+
|                      ASP.NET Core App                       |
+-------------------------------------------------------------+
|  DotWatchMiddleware           (HTTP request tracking)       |
|  DotWatchDbCommandInterceptor (EF Core query tracking)      |
+-------------------------------------------------------------+
|                  DotWatchHostedService                       |
|         (runs every CollectionInterval seconds)             |
|                                                             |
|  +--------------+  +------------------+  +---------------+  |
|  |  Collectors   |  |    Detectors     |  |   Reporters   |  |
|  |              |  |                  |  |               |  |
|  | CPU          |  | DeadlockDetector |  | Console       |  |
|  | Memory       |  | ContentionMon.   |  | JSON          |  |
|  | GC           |  | ExceptionTracker |  | Logger        |  |
|  | ThreadPool   |  | LockContention   |  | Prometheus    |  |
|  | Process      |  | AsyncDiagnostic  |  | OpenTelemetry |  |
|  | Network      |  | ThreadAnalyzer   |  | Elasticsearch |  |
|  | HTTP         |  | SlowQuery        |  |               |  |
|  | DB Query     |  | N+1 Query        |  |               |  |
|  +------+-------+  +--------+---------+  +-------+-------+  |
|         |                    |                    |          |
|         +----------+---------+                    |          |
|                    v                              |          |
|           +----------------+                      |          |
|           |    Storage     |----------------------+          |
|           |                |                                 |
|           | InMemory Ring  |                                 |
|           | SQL Server     |                                 |
|           | PostgreSQL     |                                 |
|           | SQLite         |                                 |
|           +----------------+                                 |
+-------------------------------------------------------------+
|                     HTTP Endpoints                           |
|  /dotwatch/metrics    /dotwatch/events    /dotwatch/live     |
|  /metrics (Prometheus)                                       |
+-------------------------------------------------------------+
```

---

## Project Structure

```
DotWatch/
|-- src/
|   |-- DotWatch.Core/                    # Collectors, detectors, storage, reporters
|   |-- DotWatch.AspNetCore/              # Middleware, hosted service, endpoints
|   |-- DotWatch.EntityFrameworkCore/     # EF Core interceptor, slow query & N+1
|   |-- DotWatch.Storage.Relational/      # SQL Server / PostgreSQL / SQLite storage
|   |-- DotWatch.Exporter.Prometheus/     # Prometheus metrics exporter
|   |-- DotWatch.Exporter.OpenTelemetry/  # OTLP exporter (gRPC / HTTP)
|   |-- DotWatch.Exporter.Elasticsearch/  # Elasticsearch indexing
|-- samples/
|   |-- DotWatch.Sample.WebApi/           # Full demo application
|-- tests/
|   |-- DotWatch.Core.Tests/
|   |-- DotWatch.AspNetCore.Tests/
|   |-- DotWatch.Storage.Relational.Tests/
|   |-- DotWatch.Exporters.Tests/
|-- DotWatch.slnx
```

---

## Running Tests

```bash
dotnet test DotWatch.slnx
```

---

## License

MIT
