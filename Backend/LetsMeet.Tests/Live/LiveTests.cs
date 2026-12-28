using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Comments.Hubs;
using LetsMeet.Services.Comments.Models.DTOs;
using LetsMeet.Services.Email.Services;
using LetsMeet.Services.FileStorage.Services;
using LetsMeet.Tests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Live;

/// <summary>Tests on real servers. compose.yaml in this folder starts them and tells how to run these tests.</summary>
[Category("Live")]
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class LiveTests
{
    private readonly string _name = $"test_{Guid.NewGuid():N}";

    [OneTimeSetUp]
    public static void NeedServers() => LiveServers.Need();

    [TestCase(InternalDbType.Postgres, null)]
    [TestCase(InternalDbType.Postgres, "app")]
    [TestCase(InternalDbType.MsSql, null)]
    [TestCase(InternalDbType.MsSql, "app")]
    [TestCase(InternalDbType.MySql, null)]
    public async Task Servers_that_start_together_share_a_database(InternalDbType type, string? schema)
    {
        await using var database = new TestEngineDatabase(type, schema);
        await using var one = new TestApp(database.Settings);
        await using var two = new TestApp(database.Settings);
        var answers = await Task.WhenAll(new[] { one, two }.Select(app => Task.Run(() => app.CreateClient().GetAsync("/health/ready"))));
        Assert.That(answers.Select(a => a.StatusCode), Has.All.EqualTo(HttpStatusCode.OK));
        await DatabaseRules.CheckAsync(database.Connection);
    }

    [Test]
    public async Task Redis_is_the_cache_of_all_servers()
    {
        await using var one = new TestApp(LiveServers.Redis);
        await using var two = new TestApp(LiveServers.Redis);
        Assert.That((await one.CreateClient().GetAsync("/health/ready")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await one.Services.GetRequiredService<CommonLibraries.ICache>().SetAsync(_name, ["value"], new() { SlidingExpiration = TimeSpan.FromMinutes(1) });
        Assert.That(await two.Services.GetRequiredService<CommonLibraries.ICache>().GetArrayAsync<string>(_name), Is.EqualTo(new[] { "value" }));
    }

    [Test]
    public async Task Redis_carries_the_messages_of_the_hub_to_the_other_servers()
    {
        await using var one = new TestApp(LiveServers.Redis) { AddServices = TestLogin.Add };
        await using var two = new TestApp(LiveServers.Redis) { AddServices = TestLogin.Add };
        await using var page = new HubConnectionBuilder().WithUrl(new Uri(two.Server.BaseAddress, CommentsHub.Path), HttpTransportType.LongPolling, options =>
        {
            options.HttpMessageHandlerFactory = _ => two.Server.CreateHandler();
            foreach (var (name, values) in TestLogin.SignIn(two.CreateClient(), Guid.NewGuid()).DefaultRequestHeaders)
                options.Headers[name] = string.Join(' ', values);
        }).Build();
        var received = new TaskCompletionSource<CommentRemovedDTO>(TaskCreationOptions.RunContinuationsAsynchronously);
        page.On<CommentRemovedDTO>(nameof(ICommentsClient.CommentRemoved), received.SetResult);
        await page.StartAsync();
        var sent = new CommentRemovedDTO { ActivityId = Guid.NewGuid(), CommentId = Guid.NewGuid(), Sequence = 7 };
        await one.Services.GetRequiredService<IHubContext<CommentsHub, ICommentsClient>>().Clients.All.CommentRemoved(sent);
        var message = await received.Task.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.That((message.ActivityId, message.CommentId, message.Sequence), Is.EqualTo((sent.ActivityId, sent.CommentId, sent.Sequence)));
    }

    [Test]
    public async Task Files_go_to_MinIO([Values("", "a/folder")] string folder)
    {
        await using var app = new TestApp(("FileStorage:Type", "Minio"), ("FileStorage:Minio:HostAndPort", "127.0.0.1:33900"),
            ("FileStorage:Minio:UseSSL", "false"), ("FileStorage:Minio:AccessKey", "letsmeet"), ("FileStorage:Minio:SecretKey", "LetsMeet_1"),
            ("FileStorage:Minio:BucketName", _name.Replace('_', '-')), ("FileStorage:Minio:RootPath", folder));
        await checkStoreAsync(app);
    }

    [Test]
    public async Task Files_go_to_Azure([Values("", "a/folder")] string folder)
    {
        // The account and the key are the public ones of the emulator.
        await using var app = new TestApp(("FileStorage:Type", "AzureBlob"), ("FileStorage:AzureBlob:AccountName", "devstoreaccount1"),
            ("FileStorage:AzureBlob:AccountKey", "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw=="),
            ("FileStorage:AzureBlob:Url", "http://127.0.0.1:33100/devstoreaccount1"),
            ("FileStorage:AzureBlob:ContainerName", _name.Replace('_', '-')), ("FileStorage:AzureBlob:RootPath", folder));
        await checkStoreAsync(app);
    }

    [Test]
    public async Task A_store_that_refuses_the_key_is_degraded()
    {
        await using var app = new TestApp(("FileStorage:Type", "Minio"), ("FileStorage:Minio:HostAndPort", "127.0.0.1:33900"),
            ("FileStorage:Minio:UseSSL", "false"), ("FileStorage:Minio:AccessKey", "letsmeet"), ("FileStorage:Minio:SecretKey", "wrong"),
            ("FileStorage:Minio:BucketName", "any"));
        var ready = await app.CreateClient().GetAsync("/health/ready");
        Assert.That(ready.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await ready.Content.ReadAsStringAsync(), Does.Contain("\"files\":\"Degraded\""));
    }

    [Test]
    public async Task A_mail_arrives()
    {
        await using var app = new TestApp(("EmailSettings:SmtpHost", "127.0.0.1"), ("EmailSettings:SmtpPort", "33025"),
            ("EmailSettings:FromEmail", "no-reply@example.com"), ("HttpSettings:PublicUrl", "https://meet.example.com"));
        Assert.That(await app.Services.GetRequiredService<IEmailSender>().SendAsync(new("ada@example.com", _name, "Hello"), CancellationToken.None), Is.True);
        using var inbox = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:33080") };
        Assert.That(async () => (await inbox.GetFromJsonAsync<JsonNode>("/api/messages?pageSize=100"))!["results"]!.AsArray().Select(m => (string?)m!["subject"]),
            Does.Contain(_name).After(5000, 100));
    }

    private static async Task checkStoreAsync(TestApp app)
    {
        var files = app.Services.GetRequiredService<IFileStore>();
        await files.CheckAsync(CancellationToken.None); // also before the first file
        await FileStoreRules.CheckAsync(files);
    }
}
