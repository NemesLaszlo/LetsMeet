using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using LetsMeet.Tests.Infrastructure;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LetsMeet.Tests.Comments;

[Parallelizable(ParallelScope.All)]
public sealed class CommentsHubTests
{
    private const string Negotiate = "/hubs/comments/negotiate?negotiateVersion=1";

    [Test]
    public async Task The_hub_needs_a_login()
    {
        await using var app = new TestApp { AddServices = TestLogin.Add };
        Assert.That((await app.CreateClient().PostAsync(Negotiate, null)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase("", "WebSockets,ServerSentEvents,LongPolling")]
    [TestCase("LongPolling", "WebSockets,ServerSentEvents")]
    [TestCase("ServerSentEvents,LongPolling", "WebSockets")]
    [TestCase("WebSockets", "ServerSentEvents,LongPolling")]
    public async Task The_hub_and_the_frontend_know_which_transports_are_on(string off, string on)
    {
        await using var app = new TestApp([.. off.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => ($"CommentSettings:Transports:{t}", "false"))])
        {
            AddServices = TestLogin.Add
        };
        var client = TestLogin.SignIn(app.CreateClient(), Guid.NewGuid());
        var offer = await (await client.PostAsync(Negotiate, null)).Content.ReadFromJsonAsync<JsonObject>();
        // The server of the tests has no WebSockets, and then the hub does not offer them.
        Assert.That(offer!["availableTransports"]!.AsArray().Select(t => (string)t!["transport"]!), Is.SubsetOf(on.Split(',')).And.SupersetOf(
            on.Split(',').Except(["WebSockets"])));
        var info = await client.GetFromJsonAsync<JsonObject>("/api/app");
        Assert.That(info!["comments"]!["transports"]!.AsArray().Select(t => (string)t!), Is.EqualTo(on.Split(',')));
    }

    [Test]
    public async Task Servers_that_share_a_Redis_send_through_it()
    {
        await using var app = new TestApp(("CacheSettings:Type", "redis"), ("CacheSettings:RedisCacheSettings:Configuration", "127.0.0.1:1,connectTimeout=100"),
            ("CacheSettings:RedisCacheSettings:InstanceName", "ours:"));
        var redis = app.Services.GetRequiredService<IOptions<RedisOptions>>().Value.Configuration;
        Assert.That(redis.ChannelPrefix.ToString(), Is.EqualTo("ours:signalr"));
        Assert.That(redis.AbortOnConnectFail, Is.False, "a server that starts while Redis is away finds it later");
    }
}
