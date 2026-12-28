using System.Threading.Channels;
using LetsMeet.Common.Settings;
using LetsMeet.Database;
using LetsMeet.Services.Email.Models;
using LetsMeet.Services.Email.Services;
using LetsMeet.Services.Email.Settings;
using LetsMeet.Tests.Activities;
using LetsMeet.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Email;

/// <summary>What happens to a mail while a server sends it.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
[Parallelizable(ParallelScope.Self)]
public sealed class OutboxRaceTests(DbType type) : IAsyncDisposable
{
    private static readonly TimeSpan patience = TimeSpan.FromSeconds(60);

    private readonly SlowSender _sender = new();
    private TwoServers _servers = null!;

    [SetUp]
    public async Task Start() =>
        _servers = await TwoServers.StartAsync(type, addServices: services => services.AddSingleton<IEmailSender>(_sender));

    public async ValueTask DisposeAsync()
    {
        if (_servers != null)
            await _servers.DisposeAsync();
    }

    [Test]
    public async Task A_change_during_the_sending_loses_no_mail()
    {
        var host = await _servers.SignUpAsync();
        var guest = _servers.BrowserOf((await _servers.AddAccountAsync("ben")).Id);
        var id = (await host.CreateAsync()).Id;
        await guest.JoinAsync(id);
        await host.CancelAsync(id);
        var first = _servers.SendMailsAsync(0);
        var canceled = await _sender.NextAsync();
        Assert.That(await host.ReactivateAsync(id), Is.EqualTo("200"), "it does not wait for the mail server");
        canceled.End();
        // The same run finds the new one.
        (await _sender.NextAsync()).End();
        await first.WaitAsync(patience);
        Assert.That(_sender.Subjects, Is.EqualTo(new[] { "Canceled: Coffee by the river", "Takes place after all: Coffee by the river" }));
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty);
    }

    [TestCase(false, 1)]
    [TestCase(true, 2)] // nobody can know that it was sent
    public async Task Another_server_takes_over_from_one_that_ended(bool wasSent, int arrived)
    {
        await _servers.AddMailsAsync(MailCalls.Row((await _servers.AddAccountAsync("ada")).Id));
        using var end = new CancellationTokenSource();
        var ended = _servers.SendMailsAsync(0, end.Token);
        await _sender.NextAsync();
        await end.CancelAsync();
        Assert.That(() => ended.WaitAsync(patience), Throws.InstanceOf<OperationCanceledException>());

        _servers.Clock.Now += OutboxLimits.ClaimTime - TimeSpan.FromSeconds(1);
        await _servers.SendMailsAsync(1).WaitAsync(patience);
        Assert.That(_sender.Subjects, Has.Count.EqualTo(1), "it could still be sending");
        _servers.Clock.Now += TimeSpan.FromSeconds(1);
        var second = _servers.SendMailsAsync(1);
        (await _sender.NextAsync()).End();
        await second.WaitAsync(patience);
        Assert.That(_sender.Subjects.Count - (wasSent ? 0 : 1), Is.EqualTo(arrived));
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty);
    }

    [Test]
    public async Task A_mail_that_ends_its_server_each_time_is_dropped()
    {
        await _servers.AddMailsAsync(MailCalls.Row((await _servers.AddAccountAsync("ada")).Id));
        for (var i = 0; i < OutboxLimits.MaxAttempts; i++)
        {
            using var end = new CancellationTokenSource();
            var ended = _servers.SendMailsAsync(i % 2, end.Token);
            await _sender.NextAsync();
            await end.CancelAsync();
            Assert.That(() => ended.WaitAsync(patience), Throws.InstanceOf<OperationCanceledException>());
            _servers.Clock.Now += OutboxLimits.ClaimTime;
        }
        await _servers.SendMailsAsync(0).WaitAsync(patience);
        Assert.That(_sender.Subjects, Has.Count.EqualTo(OutboxLimits.MaxAttempts));
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty);
    }

    [Test]
    public async Task A_server_that_is_late_does_not_touch_the_claim_of_another()
    {
        await _servers.AddMailsAsync(MailCalls.Row((await _servers.AddAccountAsync("ada")).Id));
        var late = _servers.SendMailsAsync(0);
        var first = await _sender.NextAsync();
        _servers.Clock.Now += OutboxLimits.ClaimTime;
        var other = _servers.SendMailsAsync(1);
        var second = await _sender.NextAsync();
        first.Fail(new IOException("The connection is gone."));
        await late.WaitAsync(patience);
        var row = (await _servers.WaitingMailsAsync()).Single();
        Assert.That((row.Attempts, row.NextAttemptAt), Is.EqualTo((2, _servers.Clock.Now.UtcDateTime + OutboxLimits.ClaimTime)));
        second.End();
        await other.WaitAsync(patience);
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty);
    }

    [Test]
    public async Task Hosts_and_the_job_do_not_disturb_each_other()
    {
        _sender.IsFast = true;
        var hosts = await _servers.SignUpAsync(6);
        var guests = await Task.WhenAll(Enumerable.Range(0, 5).Select(async i => _servers.BrowserOf((await _servers.AddAccountAsync($"guest{i}")).Id)));
        var activities = await Task.WhenAll(hosts.Select(h => h.CreateAsync()));
        Assert.That(await Task.WhenAll(guests.SelectMany(g => activities.Select(a => g.JoinAsync(a.Id)))), Is.All.EqualTo("204"));

        for (var time = 0; time < MailLimits.MaxRounds / 2; time++)
        {
            // Both servers send while the hosts change their activities.
            var canceled = Task.WhenAll(hosts.Zip(activities, (host, activity) => host.CancelAsync(activity.Id)));
            await sendUntilAsync(canceled);
            Assert.That(await canceled, Is.All.EqualTo("200"));

            var reactivated = Task.WhenAll(hosts.Zip(activities, (host, activity) => host.ReactivateAsync(activity.Id)));
            await sendUntilAsync(reactivated);
            Assert.That(await reactivated, Is.All.EqualTo("200"));
        }

        await _servers.SendMailsAsync(0);
        Assert.That(await _servers.WaitingMailsAsync(), Is.Empty);
        // A round can replace the one before it, but nobody misses the last one.
        Assert.That(_sender.Subjects.Count(s => s.StartsWith("Takes place", StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(6 * 5));
    }

    private async Task sendUntilAsync(Task change)
    {
        while (!change.IsCompleted)
        {
            await Task.WhenAll(_servers.SendMailsAsync(0), _servers.SendMailsAsync(1)).WaitAsync(patience);
            // Without a pause, those who read keep SQLite from saving anything.
            await Task.Delay(10);
        }
    }

    /// <summary>A mail server that takes a mail when the test says so.</summary>
    private sealed class SlowSender : IEmailSender
    {
        private readonly Channel<Call> _calls = Channel.CreateUnbounded<Call>();
        private readonly List<string> _subjects = [];

        public bool IsEnabled => true;

        /// <summary>It takes every mail at once.</summary>
        public bool IsFast { get; set; }

        public IReadOnlyList<string> Subjects
        {
            get
            {
                lock (_subjects)
                    return [.. _subjects];
            }
        }

        public async Task<bool> SendAsync(EmailMessage message, CancellationToken cancelToken)
        {
            lock (_subjects)
                _subjects.Add(message.Subject);
            if (IsFast)
                return true;
            var call = new Call();
            await _calls.Writer.WriteAsync(call, cancelToken);
            await call.Done.Task.WaitAsync(cancelToken);
            return true;
        }

        public Task<Call> NextAsync() => _calls.Reader.ReadAsync().AsTask().WaitAsync(patience);
    }

    private sealed class Call
    {
        public TaskCompletionSource Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void End() => Done.SetResult();

        public void Fail(Exception reason) => Done.SetException(reason);
    }
}
