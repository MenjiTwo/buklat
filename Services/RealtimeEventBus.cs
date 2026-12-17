using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;

namespace Buklat.Services;

public record RealtimeEvent(string Entity, string Action, int? RecordId, DateTime TimestampUtc);

public class RealtimeEventBus
{
    private readonly ConcurrentDictionary<Guid, Channel<string>> _subscribers = new();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public (Guid SubscriptionId, ChannelReader<string> Reader) Subscribe()
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(64)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

        _subscribers[id] = channel;
        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid subscriptionId)
    {
        if (_subscribers.TryRemove(subscriptionId, out var channel))
        {
            channel.Writer.TryComplete();
        }
    }

    public void Publish(string entity, string action, int? recordId = null)
    {
        var payload = JsonSerializer.Serialize(
            new RealtimeEvent(entity, action, recordId, DateTime.UtcNow),
            JsonOptions);

        foreach (var (_, channel) in _subscribers)
        {
            channel.Writer.TryWrite(payload);
        }
    }
}
