namespace DotWatch.Core.Configuration;

public sealed class StorageOptions
{
    public int RingBufferCapacity { get; set; } = 10_000;
    public int EventBufferCapacity { get; set; } = 1_000;
}
