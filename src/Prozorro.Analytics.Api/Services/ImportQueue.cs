using System.Threading.Channels;

namespace Prozorro.Analytics.Api.Services;

public sealed class ImportQueue
{
    private readonly Channel<ImportQueueItem> _channel = Channel.CreateUnbounded<ImportQueueItem>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask EnqueueAsync(ImportQueueItem item, CancellationToken cancellationToken)
    {
        return _channel.Writer.WriteAsync(item, cancellationToken);
    }

    public IAsyncEnumerable<ImportQueueItem> ReadAllAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }
}

public sealed record ImportQueueItem(long ImportRunId, int MaxPages, int MaxDetails, string? Offset);
