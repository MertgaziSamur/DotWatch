namespace DotWatch.Exporter.OpenTelemetry;

public sealed class OtlpExporterOptions
{
    public string Endpoint { get; set; } = "http://localhost:4317";
    public OtlpProtocol Protocol { get; set; } = OtlpProtocol.Grpc;
    public Dictionary<string, string> Headers { get; set; } = new();
    public TimeSpan ExportInterval { get; set; } = TimeSpan.FromSeconds(15);
}

public enum OtlpProtocol
{
    Grpc,
    HttpProtobuf
}
