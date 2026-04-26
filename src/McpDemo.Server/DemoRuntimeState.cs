using System.Collections.Concurrent;
using ModelContextProtocol.Protocol;

namespace McpDemo.Server;

public sealed class DemoRuntimeState
{
    private int _resourceVersion = 1;

    public ConcurrentDictionary<string, byte> Subscriptions { get; } = new(StringComparer.OrdinalIgnoreCase);

    public LoggingLevel CurrentLoggingLevel { get; private set; } = LoggingLevel.Info;

    public int ResourceVersion => _resourceVersion;

    public void SetLoggingLevel(LoggingLevel level) => CurrentLoggingLevel = level;

    public bool Subscribe(string uri) => Subscriptions.TryAdd(uri, 0);

    public bool Unsubscribe(string uri) => Subscriptions.TryRemove(uri, out _);

    public int BumpResourceVersion() => Interlocked.Increment(ref _resourceVersion);
}
