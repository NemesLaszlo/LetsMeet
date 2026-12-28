using LetsMeet.Common.Settings;
using LetsMeet.Services.Activities.Services;
using LetsMeet.Services.Members.Services.Photos;
using LetsMeet.Tests.Activities;
using LetsMeet.Tests.Comments;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Photos;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Accounts;

/// <summary>What happens when an account is deleted while a request of it is on its way.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class AccountRaceTests(InternalDbType type)
{
    private readonly TempFolder _files = new();
    private TwoServers _servers = null!;

    [OneTimeSetUp]
    public async Task Start() => _servers = await PhotoCalls.StartAsync(type, _files);

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (_servers != null) // null when this engine is left out
            await _servers.DisposeAsync();
        _files.Dispose();
    }

    // The request holds a row and waits for the account, and the deletion holds the account and wants that row.
    [TestCase("joining", true)]
    [TestCase("joining", false)]
    [TestCase("a comment", true)]
    [TestCase("a comment", false)]
    [TestCase("a photo", true)]
    [TestCase("a photo", false)]
    public async Task A_request_and_the_deletion_of_its_account_wait_for_each_other(string what, bool isDeleted)
    {
        if (type == InternalDbType.Sqlite)
            Assert.Ignore("Only one transaction writes at a time, so none can wait for another in a circle.");

        var ada = await _servers.SignUpAsync();
        await ada.SendAsync("PUT", "/api/members/me", new { bio = "", notifyByEmail = true }); // now there is a row of the member
        var activity = await _servers.AddActivityAsync();
        await using var db = _servers.Open();
        await using var deletion = await TestEngineDatabase.BeginWinnerAsync(db);
        await TestAccounts.LockAsync(db, ada.Id);

        var request = Task.Run(() => what switch
        {
            "joining" => ada.JoinAsync(activity),
            "a comment" => ada.WriteAsync(activity, "Hello"),
            _ => ada.UploadAsync()
        });
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        Assert.That(request.IsCompleted, Is.False, "it did not wait for the account");

        await db.LockActivityAsync(activity, CancellationToken.None);
        await db.LockPhotosAsync(ada.Id, CancellationToken.None);
        if (isDeleted)
        {
            await db.Members.Where(m => m.Id == ada.Id).ExecuteDeleteAsync();
            await TestAccounts.DeleteAsync(db, ada.Id);
            await deletion.CommitAsync();
        }
        else
            await deletion.RollbackAsync();

        Assert.That(await request, isDeleted ? Is.EqualTo("401 LoginRequired") : Does.StartWith("20"));
        Assert.That(_files.FilesOf(ada.Id), Has.Length.EqualTo(what == "a photo" && !isDeleted ? 2 : 0));
    }
}
