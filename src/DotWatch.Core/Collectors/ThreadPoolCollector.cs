using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Collectors;

public sealed class ThreadPoolCollector : IMetricCollector
{
    public string Name => "ThreadPool";

    public Task<IReadOnlyList<MetricSnapshot>> CollectAsync(CancellationToken cancellationToken = default)
    {
        ThreadPool.GetAvailableThreads(out int availableWorker, out int availableIo);
        ThreadPool.GetMaxThreads(out int maxWorker, out int maxIo);
        ThreadPool.GetMinThreads(out int minWorker, out int minIo);

        int activeWorkerThreads = maxWorker - availableWorker;
        int activeIoThreads = maxIo - availableIo;
        long pendingWorkItems = ThreadPool.PendingWorkItemCount;
        long completedWorkItems = ThreadPool.CompletedWorkItemCount;
        int threadCount = ThreadPool.ThreadCount;

        var snapshots = new List<MetricSnapshot>
        {
            new()
            {
                Name = "threadpool.worker_threads_active",
                Value = activeWorkerThreads,
                Unit = "threads",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "threadpool.io_threads_active",
                Value = activeIoThreads,
                Unit = "threads",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "threadpool.worker_threads_max",
                Value = maxWorker,
                Unit = "threads",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "threadpool.thread_count",
                Value = threadCount,
                Unit = "threads",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "threadpool.pending_work_items",
                Value = pendingWorkItems,
                Unit = "items",
                Type = MetricType.Gauge
            },
            new()
            {
                Name = "threadpool.completed_work_items",
                Value = completedWorkItems,
                Unit = "items",
                Type = MetricType.Counter
            },
            new()
            {
                Name = "threadpool.worker_utilization_percent",
                Value = maxWorker > 0 ? Math.Round((double)activeWorkerThreads / maxWorker * 100, 2) : 0,
                Unit = "%",
                Type = MetricType.Gauge
            }
        };

        return Task.FromResult<IReadOnlyList<MetricSnapshot>>(snapshots);
    }
}
