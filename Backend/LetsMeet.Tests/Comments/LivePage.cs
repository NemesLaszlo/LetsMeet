using System.Collections.Concurrent;
using LetsMeet.Services.Comments.Hubs;
using LetsMeet.Services.Comments.Models.DTOs;
using LetsMeet.Tests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace LetsMeet.Tests.Comments;

/// <summary>An open page of an activity: a connection to the hub, and what it has heard.</summary>
internal sealed class LivePage : IAsyncDisposable
{
    private static readonly TimeSpan patience = TimeSpan.FromSeconds(20);

    private readonly HubConnection _connection;
    private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private LivePage(HubConnection connection)
    {
        _connection = connection;
        connection.On<CommentDTO>(nameof(ICommentsClient.CommentAdded), Added.Enqueue);
        connection.On<CommentRemovedDTO>(nameof(ICommentsClient.CommentRemoved), Removed.Enqueue);
        connection.Closed += _ =>
        {
            _closed.TrySetResult();
            return Task.CompletedTask;
        };
    }

    public ConcurrentQueue<CommentDTO> Added { get; } = new();

    public ConcurrentQueue<CommentRemovedDTO> Removed { get; } = new();

    /// <summary>Completes when the server or the browser has closed the connection.</summary>
    public Task Closed => _closed.Task.WaitAsync(patience);

    /// <summary>Connects to the server of the browser. With WebSockets it skips the negotiation, as the page does when nothing else is on.</summary>
    public static async Task<LivePage> OpenAsync(Browser browser, HttpTransportType transport, Guid? activityId = null)
    {
        var (server, user) = (browser.Server.Server, browser.Client.DefaultRequestHeaders);
        var page = new LivePage(new HubConnectionBuilder().WithUrl(new Uri(server.BaseAddress, CommentsHub.Path), transport, options =>
        {
            options.HttpMessageHandlerFactory = _ => server.CreateHandler();
            foreach (var (name, values) in user)
                options.Headers[name] = string.Join(' ', values);
            options.SkipNegotiation = transport == HttpTransportType.WebSockets;
            options.WebSocketFactory = async (context, cancelToken) =>
            {
                var client = server.CreateWebSocketClient();
                client.ConfigureRequest = request =>
                {
                    foreach (var (name, values) in user)
                        request.Headers[name] = string.Join(' ', values);
                };
                return await client.ConnectAsync(context.Uri, cancelToken);
            };
        }).Build());
        await page._connection.StartAsync().WaitAsync(patience);
        if (activityId is { } id)
            await page.JoinAsync(id);
        return page;
    }

    public Task JoinAsync(Guid activityId) => CallAsync(nameof(CommentsHub.JoinActivity), activityId);

    public Task CallAsync(string method, object argument) => _connection.InvokeAsync(method, argument).WaitAsync(patience);

    /// <summary>Waits until the page has heard about as many new comments, and gives their texts.</summary>
    public async Task<string[]> HeardAsync(int count)
    {
        for (var waited = TimeSpan.Zero; Added.Count < count && waited < patience; waited += TimeSpan.FromMilliseconds(20))
            await Task.Delay(20);
        return [.. Added.Select(c => c.Body)];
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
