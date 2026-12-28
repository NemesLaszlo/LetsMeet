using LetsMeet.Common.Settings;
using LetsMeet.Services.Members.Models.Members.DTOs;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Tests.Photos;

/// <summary>What happens when a member does several things at the same moment, on two servers.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class PhotoRaceTests(InternalDbType type)
{
    // One time can go well by chance.
    private const int Times = 8;

    private readonly TempFolder _files = new();
    private TwoServers _servers = null!;

    [OneTimeSetUp]
    public async Task Start() => _servers = await PhotoCalls.StartAsync(type, _files, null, ("PhotoSettings:MaxPhotosPerMember", "3"));

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (_servers != null) // null when this engine is left out
            await _servers.DisposeAsync();
        _files.Dispose();
    }

    [Test]
    public async Task Of_several_first_photos_one_becomes_the_main_one()
    {
        for (var time = 0; time < Times; time++)
        {
            var (one, other) = await twoBrowsersAsync();
            var photos = await Task.WhenAll(one.AddPhotoAsync(), other.AddPhotoAsync(), one.AddPhotoAsync());
            Assert.That(photos.Count(p => p.IsMain), Is.EqualTo(1));
            Assert.That((await one.PhotosAsync())[0], Is.EqualTo((photos.Single(p => p.IsMain).Id, true)));
        }
    }

    [Test]
    public async Task There_are_never_more_photos_than_allowed()
    {
        for (var time = 0; time < Times; time++)
        {
            var (one, other) = await twoBrowsersAsync();
            await one.AddPhotoAsync();
            var answers = await Task.WhenAll(one.UploadAsync(), other.UploadAsync(), one.UploadAsync(), other.UploadAsync());
            Assert.That(answers, Is.EquivalentTo(new[] { "201", "201", "409 TooManyPhotos", "409 TooManyPhotos" }));
            Assert.That(await one.PhotosAsync(), Has.Length.EqualTo(3));
            Assert.That(_files.FilesOf(one.Id), Has.Length.EqualTo(6), "those that were refused leave no files");
        }
    }

    [Test]
    public async Task A_main_photo_is_never_one_that_is_gone()
    {
        for (var time = 0; time < Times; time++)
        {
            var (one, other) = await twoBrowsersAsync();
            var (first, second) = (await one.AddPhotoAsync(), await one.AddPhotoAsync());
            // The new main photo is deleted while it becomes the main one, twice, and another one comes meanwhile.
            var (chosen, deletes, added) = (one.SetMainAsync(second.Id), new[] { other.DeletePhotoAsync(second.Id), one.DeletePhotoAsync(second.Id) }, other.AddPhotoAsync());
            Assert.That(await chosen, Is.EqualTo("204").Or.EqualTo("404 PhotoNotFound"));
            Assert.That(await Task.WhenAll(deletes), Is.EquivalentTo(new[] { "204", "404 PhotoNotFound" }));
            var third = await added;
            var photos = await one.PhotosAsync();
            Assert.That(photos.Select(p => p.Id), Is.EquivalentTo(new[] { first.Id, third.Id }));
            Assert.That(photos.Count(p => p.IsMain), Is.EqualTo(1));
            Assert.That((await one.GetAsync<OwnMemberDTO>("/api/members/me")).MainPhotoId, Is.EqualTo(photos[0].Id));
            Assert.That(_files.FilesOf(one.Id), Has.Length.EqualTo(4));
        }
        await using var db = _servers.Open();
        Assert.That(await db.FileCleanups.CountAsync(), Is.Zero);
    }

    private async Task<(Browser One, Browser Other)> twoBrowsersAsync()
    {
        var id = (await _servers.SignUpAsync()).Id;
        return (_servers.BrowserAt(0, id), _servers.BrowserAt(1, id));
    }
}
