using System.Net;
using System.Net.Sockets;

namespace LetsMeet.Tests.Infrastructure;

/// <summary>
/// Stands between the application and Redis, so that a test can take Redis away and bring it back while others use it. Closed, it still
/// takes connections but never answers, which is worse for an application than a refused connection.
/// </summary>
internal sealed class RedisGate : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly List<TcpClient> _connections = [];
    private readonly string _prefix = $"test_{Guid.NewGuid():N}";
    private readonly Task _accepting;
    private volatile bool _isOpen;

    public RedisGate(bool isOpen)
    {
        _isOpen = isOpen;
        _listener.Start();
        _accepting = acceptAsync();
    }

    /// <summary>What a server needs to use Redis through the gate. The prefix keeps tests apart that run at the same time.</summary>
    public (string, string)[] Settings =>
    [
        ("CacheSettings:Type", "Redis"), ("CacheSettings:RedisCacheSettings:Configuration", $"127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}"),
        ("CacheSettings:RedisCacheSettings:InstanceName", $"{_prefix}:")
    ];

    public void Open()
    {
        _isOpen = true;
        dropAll(); // the silent ones: the application connects again
    }

    public void Close()
    {
        _isOpen = false;
        dropAll();
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        dropAll();
        await _accepting;
        _stop.Dispose();
    }

    private async Task acceptAsync()
    {
        try
        {
            while (true)
            {
                var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                keep(client);
                if (_isOpen)
                    _ = forwardAsync(client);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            // The test is over.
        }
    }

    private async Task forwardAsync(TcpClient client)
    {
        try
        {
            var redis = new TcpClient();
            keep(redis);
            await redis.ConnectAsync(IPAddress.Loopback, LiveServers.RedisPort, _stop.Token);
            await Task.WhenAny(client.GetStream().CopyToAsync(redis.GetStream(), _stop.Token), redis.GetStream().CopyToAsync(client.GetStream(), _stop.Token));
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            // The gate was closed, or one of the two has hung up.
        }
    }

    private void keep(TcpClient connection)
    {
        lock (_connections)
            _connections.Add(connection);
    }

    private void dropAll()
    {
        lock (_connections)
        {
            foreach (var connection in _connections)
                connection.Dispose();
            _connections.Clear();
        }
    }
}
