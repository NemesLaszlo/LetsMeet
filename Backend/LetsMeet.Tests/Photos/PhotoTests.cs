using System.Net;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Members.Models.Members;
using LetsMeet.Services.Members.Models.Members.DTOs;
using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace LetsMeet.Tests.Photos;

[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class PhotoTests(InternalDbType type)
{
    private readonly TempFolder _files = new();
    private TwoServers _servers = null!;

    [OneTimeSetUp]
    public async Task Start() => _servers = await PhotoCalls.StartAsync(type, _files, null, ("PhotoSettings:MaxUploadSize", "500kb"));

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (_servers != null) // null when this engine is left out
            await _servers.DisposeAsync();
        _files.Dispose();
    }

    [Test]
    public async Task The_first_photo_becomes_the_main_one()
    {
        var ada = await _servers.SignUpAsync();
        var first = await ada.AddPhotoAsync(TestPictures.Draw(1000, 800));
        Assert.That((first.IsMain, first.Width, first.Height, first.CreatedAt), Is.EqualTo((true, 640, 640, TwoServers.Start.UtcDateTime)));
        var second = await ada.AddPhotoAsync();
        Assert.That((second.IsMain, second.Width), Is.EqualTo((false, 300)));
        Assert.That(await ada.PhotosAsync(), Is.EqualTo(new[] { (first.Id, true), (second.Id, false) }));
        Assert.That((await ada.GetAsync<OwnMemberDTO>("/api/members/me")).MainPhotoId, Is.EqualTo(first.Id));
    }

    [Test]
    public async Task What_a_member_wrote_stays_when_the_first_photo_comes()
    {
        var ada = await _servers.SignUpAsync();
        await ada.SendAsync("PUT", "/api/members/me", new { bio = "I like tea.", notifyByEmail = false });
        await ada.AddPhotoAsync();
        var page = await ada.GetAsync<OwnMemberDTO>("/api/members/me");
        Assert.That((page.Bio, page.NotifyByEmail, page.Photos.Count), Is.EqualTo(("I like tea.", false, 1)));
    }

    [Test]
    public async Task A_photo_of_one_server_is_served_by_the_other()
    {
        var ada = await _servers.SignUpAsync();
        var photo = await _servers.BrowserAt(0, ada.Id).AddPhotoAsync(TestPictures.Turned(900, 700, 6));
        var ben = _servers.BrowserAt(1, (await _servers.SignUpAsync()).Id);
        foreach (var (size, width) in new[] { ("full", 640), ("thumb", 128) })
        {
            using var response = await ben.Client.GetAsync($"/api/photos/{photo.Id}/{size}");
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content.Headers.ContentType!.ToString(), Is.EqualTo("image/webp"));
            Assert.That((response.Headers.CacheControl!.Private, response.Headers.CacheControl.NoCache), Is.EqualTo((true, true)));
            Assert.That(response.Headers.GetValues("X-Content-Type-Options"), Is.EqualTo(new[] { "nosniff" }));
            using var picture = SKBitmap.Decode(await response.Content.ReadAsByteArrayAsync());
            Assert.That(picture.Width, Is.EqualTo(width));
            using var again = new HttpRequestMessage(HttpMethod.Get, $"/api/photos/{photo.Id}/{size}") { Headers = { IfNoneMatch = { response.Headers.ETag! } } };
            Assert.That((await ben.Client.SendAsync(again)).StatusCode, Is.EqualTo(HttpStatusCode.NotModified));
        }
        Assert.That(await ben.SendAsync("GET", $"/api/photos/{photo.Id}/huge"), Is.EqualTo("400 InvalidInput"));
    }

    [Test]
    public async Task Nobody_gets_a_photo_of_a_disabled_account_even_if_the_browser_has_it()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var photo = await ada.AddPhotoAsync();
        using var before = await ben.Client.GetAsync($"/api/photos/{photo.Id}/full");
        await using (var db = _servers.Open())
            await TestAccounts.DisableAsync(db, ada.Id);
        Assert.That(await ben.SendAsync("GET", $"/api/photos/{photo.Id}/full"), Is.EqualTo("404 PhotoNotFound"));
        using var again = new HttpRequestMessage(HttpMethod.Get, $"/api/photos/{photo.Id}/full") { Headers = { IfNoneMatch = { before.Headers.ETag! } } };
        Assert.That((await ben.Client.SendAsync(again)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Another_photo_can_become_the_main_one()
    {
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        var (first, second) = (await ada.AddPhotoAsync(), await ada.AddPhotoAsync());
        Assert.That(await ada.SetMainAsync(second.Id), Is.EqualTo("204"));
        Assert.That(await ada.PhotosAsync(), Is.EqualTo(new[] { (second.Id, true), (first.Id, false) }));
        Assert.That(await ada.SetMainAsync(second.Id), Is.EqualTo("204"), "again");
        Assert.That(await ben.SetMainAsync(first.Id), Is.EqualTo("404 PhotoNotFound"));
        Assert.That(await ada.SetMainAsync(Guid.NewGuid()), Is.EqualTo("404 PhotoNotFound"));
        Assert.That(await ben.PhotosAsync(), Is.Empty);
    }

    [Test]
    public async Task When_the_main_photo_goes_the_newest_other_one_takes_its_place()
    {
        var ada = await _servers.SignUpAsync();
        var photos = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            photos.Add((await ada.AddPhotoAsync()).Id);
            _servers.Clock.Now += TimeSpan.FromSeconds(1);
        }
        Assert.That(await ada.DeletePhotoAsync(photos[0]), Is.EqualTo("204"));
        Assert.That(await ada.PhotosAsync(), Is.EqualTo(new[] { (photos[2], true), (photos[1], false) }));
        Assert.That(await ada.DeletePhotoAsync(photos[1]), Is.EqualTo("204"), "one that is not the main one");
        Assert.That(await ada.PhotosAsync(), Is.EqualTo(new[] { (photos[2], true) }));
        Assert.That(await ada.DeletePhotoAsync(photos[2]), Is.EqualTo("204"));
        var page = await ada.GetAsync<OwnMemberDTO>("/api/members/me");
        Assert.That((page.MainPhotoId, page.Photos.Count), Is.EqualTo(((Guid?)null, 0)));
        Assert.That((await ada.AddPhotoAsync()).IsMain, Is.True, "the next first one");
    }

    [Test]
    public async Task A_deleted_photo_is_gone_with_its_files()
    {
        var ada = await _servers.SignUpAsync();
        var photo = await ada.AddPhotoAsync();
        Assert.That(_files.FilesOf(ada.Id), Is.EqualTo(new[] { $"{photo.Id}/full.webp", $"{photo.Id}/thumb.webp" }));
        Assert.That(await ada.DeletePhotoAsync(photo.Id), Is.EqualTo("204"));
        Assert.That(_files.FilesOf(ada.Id), Is.Empty);
        Assert.That(await ada.SendAsync("GET", $"/api/photos/{photo.Id}/thumb"), Is.EqualTo("404 PhotoNotFound"));
        Assert.That(await ada.DeletePhotoAsync(photo.Id), Is.EqualTo("404 PhotoNotFound"));
        await using var db = _servers.Open();
        Assert.That(await db.FileCleanups.AnyAsync(c => c.Path.Contains($"{photo.Id}")), Is.False, "nothing is left to do");
    }

    [Test]
    public async Task Only_the_owner_and_a_moderator_can_delete_a_photo()
    {
        var (ada, ben, mia) = (await _servers.SignUpAsync(), await _servers.SignUpAsync(), await _servers.SignUpAsync("Mia", Permission.Moderator));
        var photo = await ada.AddPhotoAsync();
        Assert.That(await ben.DeletePhotoAsync(photo.Id), Is.EqualTo("404 PhotoNotFound"));
        Assert.That(await mia.SetMainAsync(photo.Id), Is.EqualTo("404 PhotoNotFound"));
        Assert.That(await ada.PhotosAsync(), Is.EqualTo(new[] { (photo.Id, true) }));
        Assert.That(await mia.DeletePhotoAsync(photo.Id), Is.EqualTo("204"));
        Assert.That(await ada.PhotosAsync(), Is.Empty);
    }

    [Test]
    public async Task The_thirteenth_photo_is_one_too_many()
    {
        var ada = await _servers.SignUpAsync();
        var photo = await ada.AddPhotoAsync();
        await using (var db = _servers.Open())
        {
            db.AddRange(Enumerable.Range(0, 11).Select(_ => new Photo { MemberId = ada.Id, Width = 1, Height = 1, CreatedAt = TwoServers.Start.UtcDateTime }));
            await db.SaveChangesAsync();
        }
        Assert.That(await ada.UploadAsync(new byte[2_000_000]), Is.EqualTo("409 TooManyPhotos"), "too large and no picture, but nobody has looked at it");
        Assert.That(_files.FilesOf(ada.Id), Has.Length.EqualTo(2));
        await ada.DeletePhotoAsync(photo.Id);
        Assert.That(await ada.UploadAsync(), Is.EqualTo("201"));
    }

    [Test]
    public async Task A_file_that_cannot_be_a_photo_is_refused_and_leaves_nothing()
    {
        var ada = await _servers.SignUpAsync();
        Assert.That(await ada.UploadAsync("I am a text"u8.ToArray()), Is.EqualTo("400 PhotoNotAPicture"));
        Assert.That(await ada.UploadAsync([]), Is.EqualTo("400 PhotoNotAPicture"));
        Assert.That(await ada.UploadAsync(TestPictures.OnlyHeader(10_000, 5_000)), Is.EqualTo("400 PhotoTooManyPixels"));
        Assert.That(await ada.UploadAsync(new byte[500 * 1024 + 1]), Is.EqualTo("413 PhotoTooLarge"), "one byte more");
        Assert.That(await ada.UploadAsync(new byte[500 * 1024]), Is.EqualTo("400 PhotoNotAPicture"), "the largest one");
        Assert.That(await ada.UploadAsync(new byte[2_000_000]), Is.EqualTo("413 PhotoTooLarge"));
        Assert.That(await ada.UploadAsync(null, ("cropX", 0), ("cropY", 0), ("cropSize", 301)), Is.EqualTo("400 PhotoCropInvalid"));
        Assert.That(await ada.UploadAsync(null, ("cropX", 0), ("cropY", 0)), Is.EqualTo("400 PhotoCropInvalid"), "without a size");
        Assert.That(await ada.UploadAsync(null, ("cropX", 50), ("cropY", 60), ("cropSize", 200)), Is.EqualTo("201"));
        Assert.That(_files.FilesOf(ada.Id), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task An_account_that_is_gone_gets_no_photo_and_leaves_no_file()
    {
        // Once without a row of the member, and once with it.
        var (ada, ben) = (await _servers.SignUpAsync(), await _servers.SignUpAsync());
        await ben.DeletePhotoAsync((await ben.AddPhotoAsync()).Id);
        await using (var db = _servers.Open())
        {
            await db.Set<Member>().Where(m => m.Id == ben.Id).ExecuteDeleteAsync();
            await TestAccounts.DeleteAsync(db, ada.Id);
            await TestAccounts.DeleteAsync(db, ben.Id);
        }
        foreach (var member in new[] { ada, ben })
        {
            Assert.That(await member.UploadAsync(), Is.EqualTo("401 LoginRequired"));
            Assert.That(_files.FilesOf(member.Id), Is.Empty);
        }
    }
}
