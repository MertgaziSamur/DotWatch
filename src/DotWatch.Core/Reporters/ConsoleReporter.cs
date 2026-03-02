using DotWatch.Core.Abstractions;
using DotWatch.Core.Models;
using Spectre.Console;

namespace DotWatch.Core.Reporters;

public sealed class ConsoleReporter : IMetricReporter
{
    public Task ReportAsync(IReadOnlyList<MetricSnapshot> snapshots, IReadOnlyList<DiagnosticEvent> events,
        CancellationToken cancellationToken = default)
    {
        if (snapshots.Count == 0 && events.Count == 0)
            return Task.CompletedTask;

        if (!Console.IsOutputRedirected)
            AnsiConsole.Clear();
        RenderHeader();

        if (snapshots.Count > 0)
            RenderMetrics(snapshots);

        if (events.Count > 0)
            RenderEvents(events);

        return Task.CompletedTask;
    }

    private static void RenderHeader()
    {
        var rule = new Rule("[bold cyan]DotWatch Monitor[/]")
        {
            Justification = Justify.Center
        };
        AnsiConsole.Write(rule);
        AnsiConsole.MarkupLine($"[dim]{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}[/]");
        AnsiConsole.WriteLine();
    }

    private static void RenderMetrics(IReadOnlyList<MetricSnapshot> snapshots)
    {
        var groups = snapshots.GroupBy(s => s.Name.Split('.')[0]);

        foreach (var group in groups)
        {
            var table = new Table()
                .Border(TableBorder.Rounded)
                .Title($"[bold yellow]{group.Key.ToUpperInvariant()}[/]")
                .AddColumn(new TableColumn("[bold]Metric[/]").LeftAligned())
                .AddColumn(new TableColumn("[bold]Value[/]").RightAligned())
                .AddColumn(new TableColumn("[bold]Unit[/]").LeftAligned());

            foreach (var metric in group)
            {
                string valueColor = GetValueColor(metric);
                table.AddRow(
                    $"[white]{metric.Name}[/]",
                    $"[{valueColor}]{metric.Value:N2}[/]",
                    $"[dim]{metric.Unit}[/]");
            }

            AnsiConsole.Write(table);
            AnsiConsole.WriteLine();
        }
    }

    private static void RenderEvents(IReadOnlyList<DiagnosticEvent> events)
    {
        var rule = new Rule("[bold red]Diagnostic Events[/]");
        AnsiConsole.Write(rule);

        foreach (var evt in events)
        {
            string severityColor = evt.Severity switch
            {
                DiagnosticSeverity.Critical => "red bold",
                DiagnosticSeverity.Warning => "yellow",
                _ => "blue"
            };

            string icon = evt.Severity switch
            {
                DiagnosticSeverity.Critical => "!!",
                DiagnosticSeverity.Warning => "!",
                _ => "i"
            };

            AnsiConsole.MarkupLine($"[{severityColor}]{Markup.Escape($"[{icon}]")} {Markup.Escape($"[{evt.DetectorName}]")} {Markup.Escape(evt.Message)}[/]");
        }

        AnsiConsole.WriteLine();
    }

    private static string GetValueColor(MetricSnapshot metric)
    {
        if (metric.Name.Contains("percent") || metric.Name.Contains("utilization"))
        {
            return metric.Value switch
            {
                > 90 => "red bold",
                > 70 => "yellow",
                _ => "green"
            };
        }

        return "white";
    }
}
