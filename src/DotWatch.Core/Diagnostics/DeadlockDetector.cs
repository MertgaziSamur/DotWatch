using System.Collections.Concurrent;
using System.Diagnostics;
using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;

namespace DotWatch.Core.Diagnostics;

/// <summary>
/// Detects potential deadlocks by correlating Monitor.LockContentionCount with
/// thread state analysis. Thread state alone (ProcessThread.WaitReason) cannot
/// distinguish normal waits (Task.Delay, Sleep, SemaphoreSlim) from actual lock
/// contention, so this detector requires active contention growth as a prerequisite
/// before flagging stuck threads.
/// </summary>
public sealed class DeadlockDetector : IDiagnosticDetector
{
    public string Name => "DeadlockDetector";

    private readonly TimeSpan _deadlockThreshold;
    private readonly int _minimumStuckThreads;
    private readonly ConcurrentDictionary<int, ThreadWaitRecord> _waitingThreads = new();
    private long _previousContentionCount;
    private int _sustainedContentionTicks;

    public DeadlockDetector(TimeSpan? deadlockThreshold = null, int minimumStuckThreads = 4)
    {
        _deadlockThreshold = deadlockThreshold ?? TimeSpan.FromSeconds(30);
        _minimumStuckThreads = minimumStuckThreads;
    }

    public Task<IReadOnlyList<DiagnosticEvent>> AnalyzeAsync(CancellationToken cancellationToken = default)
    {
        var events = new List<DiagnosticEvent>();

        var currentContentionCount = Monitor.LockContentionCount;
        var contentionDelta = currentContentionCount - _previousContentionCount;
        _previousContentionCount = currentContentionCount;

        if (contentionDelta > 0)
            _sustainedContentionTicks++;
        else
            _sustainedContentionTicks = 0;

        // Only scan threads when there's sustained lock contention across multiple checks.
        // Without active contention, threads in Wait state are just doing normal idle waits.
        if (_sustainedContentionTicks < 3)
        {
            _waitingThreads.Clear();
            return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
        }

        var currentProcess = Process.GetCurrentProcess();
        var threads = currentProcess.Threads;
        var stuckThreads = new List<(int Id, TimeSpan WaitTime)>();

        foreach (ProcessThread thread in threads)
        {
            try
            {
                if (thread.ThreadState == System.Diagnostics.ThreadState.Wait &&
                    thread.WaitReason == ThreadWaitReason.UserRequest)
                {
                    if (_waitingThreads.TryGetValue(thread.Id, out var record))
                    {
                        var waitDuration = DateTimeOffset.UtcNow - record.FirstSeen;
                        if (waitDuration >= _deadlockThreshold)
                        {
                            stuckThreads.Add((thread.Id, waitDuration));
                        }
                    }
                    else
                    {
                        _waitingThreads[thread.Id] = new ThreadWaitRecord
                        {
                            ThreadId = thread.Id,
                            FirstSeen = DateTimeOffset.UtcNow
                        };
                    }
                }
                else
                {
                    _waitingThreads.TryRemove(thread.Id, out _);
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
        }

        if (stuckThreads.Count >= _minimumStuckThreads)
        {
            events.Add(new DiagnosticEvent
            {
                DetectorName = Name,
                Message = $"Potential deadlock detected: {stuckThreads.Count} threads stuck waiting for locks for more than {_deadlockThreshold.TotalSeconds}s (contention count: {currentContentionCount})",
                Severity = DiagnosticSeverity.Critical,
                Details = new Dictionary<string, object>
                {
                    ["stuck_thread_count"] = stuckThreads.Count,
                    ["stuck_thread_ids"] = string.Join(", ", stuckThreads.Select(t => t.Id)),
                    ["max_wait_time_seconds"] = stuckThreads.Max(t => t.WaitTime.TotalSeconds),
                    ["threshold_seconds"] = _deadlockThreshold.TotalSeconds,
                    ["contention_count"] = currentContentionCount,
                    ["contention_delta"] = contentionDelta
                }
            });
        }

        // Clean up records for threads no longer in process
        var currentThreadIds = new HashSet<int>();
        foreach (ProcessThread thread in threads)
        {
            try { currentThreadIds.Add(thread.Id); } catch { }
        }

        foreach (var key in _waitingThreads.Keys)
        {
            if (!currentThreadIds.Contains(key))
                _waitingThreads.TryRemove(key, out _);
        }

        return Task.FromResult<IReadOnlyList<DiagnosticEvent>>(events);
    }
}
