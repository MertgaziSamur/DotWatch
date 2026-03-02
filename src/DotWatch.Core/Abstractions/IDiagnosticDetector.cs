using DotWatch.Core.Models;

namespace DotWatch.Core.Abstractions;

public interface IDiagnosticDetector
{
    string Name { get; }
    Task<IReadOnlyList<DiagnosticEvent>> AnalyzeAsync(CancellationToken cancellationToken = default);
}
