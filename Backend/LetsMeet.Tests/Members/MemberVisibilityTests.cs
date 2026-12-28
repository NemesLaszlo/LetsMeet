using LetsMeet.Common.Services.Accounts;
using LetsMeet.Common.Services.Members;
using LetsMeet.Database;
using LetsMeet.Services.Members.Models.Members;
using LetsMeet.Tests.Infrastructure;
using LetsMeet.Tests.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Members;

[Parallelizable(ParallelScope.All)]
public sealed class MemberVisibilityTests
{
    private static readonly AccountInfo ada = account("ada", disabled: false);
    private static readonly AccountInfo ben = account("ben", disabled: false);
    private static readonly AccountInfo cleo = account("cleo", disabled: true);

    private readonly TestApp _app = new() { AddServices = TestAccounts.Add };
    private Guid _photo;

    [OneTimeSetUp]
    public async Task Fill()
    {
        await using var scope = _app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        await TestAccounts.CreateTableAsync(db);
        foreach (var account in new[] { ada, ben, cleo })
            await TestAccounts.AddAsync(db, account);
        var photo = TestRows.Photo(ada.Id);
        _photo = photo.Id;
        db.AddRange(photo, new Member { Id = ada.Id, MainPhotoId = photo.Id }, new Member { Id = cleo.Id }, TestRows.Activity(ada.Id), TestRows.Activity(cleo.Id));
        await db.SaveChangesAsync();
    }

    [OneTimeTearDown]
    public ValueTask Stop() => _app.DisposeAsync();

    [Test]
    public async Task A_disabled_account_is_not_visible_and_a_member_without_a_row_is()
    {
        await using var scope = _app.Services.CreateAsyncScope();
        var members = scope.ServiceProvider.GetRequiredService<IMemberVisibility>().VisibleMembers;
        Assert.That(await members.OrderBy(m => m.UserName).Select(m => new { m.Id, m.DisplayName, m.MainPhotoId }).ToArrayAsync(), Is.EqualTo(new[]
        {
            new { ada.Id, ada.DisplayName, MainPhotoId = (Guid?)_photo }, new { ben.Id, ben.DisplayName, MainPhotoId = (Guid?)null }
        }));
    }

    [Test]
    public async Task A_feature_can_join_it_in_its_own_query()
    {
        await using var scope = _app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var members = scope.ServiceProvider.GetRequiredService<IMemberVisibility>().VisibleMembers;
        var hosts = await db.Activities.Join(members, a => a.HostId, m => m.Id, (activity, host) => new { activity.Title, Host = host }).ToArrayAsync();
        Assert.That(hosts.Select(h => (h.Host.UserName, h.Host.MainPhotoId)), Is.EqualTo(new[] { (ada.UserName, (Guid?)_photo) }));
    }

    [Test]
    public async Task Without_accounts_nobody_is_visible()
    {
        await using var app = new TestApp();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        db.Add(new Member { Id = ada.Id });
        await db.SaveChangesAsync();
        Assert.That(await scope.ServiceProvider.GetRequiredService<IMemberVisibility>().VisibleMembers.ToArrayAsync(), Is.Empty);
    }

    private static AccountInfo account(string name, bool disabled) =>
        new() { Id = Guid.CreateVersion7(), UserName = name, DisplayName = name.ToUpperInvariant(), Disabled = disabled };
}
