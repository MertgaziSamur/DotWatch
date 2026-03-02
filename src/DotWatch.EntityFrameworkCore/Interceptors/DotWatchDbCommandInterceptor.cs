using System.Data.Common;
using System.Diagnostics;
using DotWatch.Core.Configuration;
using DotWatch.Core.Models;
using DotWatch.EntityFrameworkCore.Monitoring;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DotWatch.EntityFrameworkCore.Interceptors;

public sealed class DotWatchDbCommandInterceptor : DbCommandInterceptor
{
    private readonly QueryTracker _tracker;
    private readonly DatabaseOptions _options;
    private static readonly AsyncLocal<Stopwatch?> CommandStopwatch = new();

    public DotWatchDbCommandInterceptor(QueryTracker tracker, DatabaseOptions? options = null)
    {
        _tracker = tracker;
        _options = options ?? new DatabaseOptions();
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        CommandStopwatch.Value = Stopwatch.StartNew();
        return base.ReaderExecuting(command, eventData, result);
    }

    public override DbDataReader ReaderExecuted(
        DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
    {
        RecordExecution(command);
        return base.ReaderExecuted(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        CommandStopwatch.Value = Stopwatch.StartNew();
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        RecordExecution(command);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        CommandStopwatch.Value = Stopwatch.StartNew();
        return base.NonQueryExecuting(command, eventData, result);
    }

    public override int NonQueryExecuted(
        DbCommand command, CommandExecutedEventData eventData, int result)
    {
        RecordExecution(command);
        return base.NonQueryExecuted(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CommandStopwatch.Value = Stopwatch.StartNew();
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, int result,
        CancellationToken cancellationToken = default)
    {
        RecordExecution(command);
        return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        CommandStopwatch.Value = Stopwatch.StartNew();
        return base.ScalarExecuting(command, eventData, result);
    }

    public override object? ScalarExecuted(
        DbCommand command, CommandExecutedEventData eventData, object? result)
    {
        RecordExecution(command);
        return base.ScalarExecuted(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        CommandStopwatch.Value = Stopwatch.StartNew();
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, object? result,
        CancellationToken cancellationToken = default)
    {
        RecordExecution(command);
        return base.ScalarExecutedAsync(command, eventData, result, cancellationToken);
    }

    private void RecordExecution(DbCommand command)
    {
        var sw = CommandStopwatch.Value;
        if (sw is null) return;

        sw.Stop();
        var duration = sw.Elapsed;

        var commandText = _options.TrackQueryParameters
            ? command.CommandText
            : StripParameters(command.CommandText);

        _tracker.Record(new QueryMetric
        {
            CommandText = commandText,
            Duration = duration,
            ParameterCount = command.Parameters.Count,
            IsSlowQuery = duration >= _options.SlowQueryThreshold,
            ConnectionId = command.Connection?.Database
        });

        CommandStopwatch.Value = null;
    }

    private static string StripParameters(string commandText)
    {
        if (commandText.Length > 200)
            return commandText[..200] + "...";
        return commandText;
    }
}
