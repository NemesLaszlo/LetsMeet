using System.Collections.Concurrent;
using LetsMeet.Common;
using LetsMeet.Common.Settings;
using LetsMeet.Services.FileStorage.Models;
using LetsMeet.Services.FileStorage.Services;
using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Services.Members.Services.Photos;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsMeet.Tests.Photos;

/// <summary>What happens to files that nobody needs when the file store is away or a server ends.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class FileCleanupTests
{
    [Test]
    public async Task What_a_request_could_not_delete_is_deleted_later()
    {
        using var folder = new TempFolder();
        await using var servers = await PhotoCalls.StartAsync(InternalDbType.Sqlite, folder);
        var ada = await servers.SignUpAsync();
        var (first, second) = (await ada.AddPhotoAsync(), await ada.AddPhotoAsync());
        using (new AwayStore(folder))
        {
            Assert.That(await ada.DeletePhotoAsync(first.Id), Is.EqualTo("204"), "the photo is gone for everybody");
            Assert.That(await ada.DeletePhotoAsync(second.Id), Is.EqualTo("204"));
            Assert.That(await ada.SendAsync("GET", $"/api/photos/{first.Id}/full"), Is.EqualTo("404 PhotoNotFound"));
            await cleanAsync(ada);
            Assert.That(await pathsAsync(servers), Is.EquivalentTo(new[] { first, second }.Select(p => $"photos/{ada.Id}/{p.Id}")), "it stays until it works");
        }
        Assert.That(folder.FilesOf(ada.Id), Has.Length.EqualTo(4));
        await Task.WhenAll(cleanAsync(ada), cleanAsync(ada));
        Assert.That(folder.FilesOf(ada.Id), Is.Empty);
        Assert.That(await pathsAsync(servers), Is.Empty);
    }

    [Test]
    public async Task What_a_server_left_is_deleted_when_the_next_one_starts()
    {
        using var folder = new TempFolder();
        await using var servers = await PhotoCalls.StartAsync(InternalDbType.Sqlite, folder);
        var (member, photo) = (Guid.NewGuid(), Guid.NewGuid());
        Directory.CreateDirectory(folder.PathOf($"photos/{member}/{photo}"));
        await File.WriteAllTextAsync(folder.PathOf($"photos/{member}/{photo}/full.webp"), "left");
        await using var db = servers.Open();
        db.AddRange(cleanup($"photos/{member}/{photo}"), cleanup($"photos/{member}/never-stored"));
        await db.SaveChangesAsync();
        // Nobody asks for anything. The servers only start.
        await servers.SignUpAsync(2);
        for (var i = 0; i < 1000 && await db.FileCleanups.AnyAsync(); i++)
            await Task.Delay(20);
        Assert.That(await db.FileCleanups.AnyAsync(), Is.False);
        Assert.That(folder.FilesOf(member), Is.Empty);

        static FileCleanup cleanup(string path) => new() { Path = path, CreatedAt = TwoServers.Start.UtcDateTime };
    }

    [Test]
    public async Task Without_the_file_store_everything_else_goes_on()
    {
        using var folder = new TempFolder();
        var log = new ConcurrentQueue<string>();
        await using var servers = await PhotoCalls.StartAsync(InternalDbType.Sqlite, folder, s => s.AddSingleton<ILoggerFactory>(new ListLoggerFactory(log)));
        var ada = await servers.SignUpAsync();
        var photo = await ada.AddPhotoAsync();
        using (new AwayStore(folder))
        {
            for (var i = 0; i < 5; i++)
                Assert.That(await ada.SendAsync("GET", $"/api/photos/{photo.Id}/thumb"), Is.EqualTo("503 FileStoreUnavailable"));
            Assert.That(await ada.UploadAsync(), Is.EqualTo("503 FileStoreUnavailable"));
            Assert.That(await ada.PhotosAsync(), Is.EqualTo(new[] { (photo.Id, true) }), "the page is there, with the photo it had");
            Assert.That(Directory.Exists(folder.Path), Is.False, "nothing was written where the store belongs");
            Assert.That(log.Count(m => m.StartsWith("The file store does not answer", StringComparison.Ordinal)), Is.EqualTo(1));
        }
        Assert.That(await ada.SendAsync("GET", $"/api/photos/{photo.Id}/thumb"), Is.EqualTo("200"));
        Assert.That((await ada.AddPhotoAsync()).IsMain, Is.False);
        Assert.That(folder.FilesOf(ada.Id), Has.Length.EqualTo(4));
    }

    [Test]
    public async Task What_a_broken_upload_left_is_deleted_later()
    {
        using var folder = new TempFolder();
        var store = new StoreThatBreaks();
        await using var servers = await PhotoCalls.StartAsync(InternalDbType.Sqlite, folder, store.Add);
        var ada = await servers.SignUpAsync();
        store.IsBroken = true;
        Assert.That(await ada.UploadAsync(), Is.EqualTo("503 FileStoreUnavailable"));
        Assert.That(await ada.PhotosAsync(), Is.Empty);
        Assert.That(folder.FilesOf(ada.Id), Has.Length.EqualTo(1), "the large picture, which could not be deleted");
        store.IsBroken = false;
        await cleanAsync(ada);
        Assert.That(folder.FilesOf(ada.Id), Is.Empty);
        Assert.That(await pathsAsync(servers), Is.Empty);
        Assert.That((await ada.AddPhotoAsync()).IsMain, Is.True);
    }

    private static async Task cleanAsync(Browser browser)
    {
        await using var scope = browser.Server.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IFileCleaner>().DeleteAllAsync(CancellationToken.None);
    }

    private static async Task<string[]> pathsAsync(TwoServers servers)
    {
        await using var db = servers.Open();
        return await db.FileCleanups.Select(c => c.Path).ToArrayAsync();
    }

    /// <summary>Takes the folder of the store away, as when a network share is not mounted. The files come back with it.</summary>
    private sealed class AwayStore : IDisposable
    {
        private readonly string _folder;

        public AwayStore(TempFolder folder)
        {
            _folder = folder.Path;
            Directory.Move(_folder, $"{_folder}-away");
        }

        public void Dispose() => Directory.Move($"{_folder}-away", _folder);
    }

    /// <summary>Stands before the real store. While it is broken it takes the large picture of a photo, but not the small one, and deletes nothing.</summary>
    private sealed class StoreThatBreaks
    {
        public bool IsBroken { get; set; }

        public void Add(IServiceCollection services)
        {
            var real = services.Last(s => s.ServiceType == typeof(IFileStore)).ImplementationFactory!;
            services.AddSingleton<IFileStore>(s => new Store(this, (IFileStore)real(s)));
        }

        private T check<T>(T store) => IsBroken ? throw Errors.FileStoreUnavailable() : store;

        private sealed class Store(StoreThatBreaks owner, IFileStore real) : IFileStore
        {
            public Task<string> SaveAsync(string folder, Stream content, CancellationToken cancelToken) =>
                owner.check(real).SaveAsync(folder, content, cancelToken);

            public Task<string> SaveAsync(string folder, string name, Stream content, CancellationToken cancelToken) =>
                (name == "full.webp" ? real : owner.check(real)).SaveAsync(folder, name, content, cancelToken);

            public Task<StoredFile?> OpenAsync(string key, CancellationToken cancelToken) => real.OpenAsync(key, cancelToken);

            public Task<bool> DeleteAsync(string key, CancellationToken cancelToken) => owner.check(real).DeleteAsync(key, cancelToken);

            public Task<bool> DeleteFolderAsync(string folder, CancellationToken cancelToken) => owner.check(real).DeleteFolderAsync(folder, cancelToken);

            public Task CheckAsync(CancellationToken cancelToken) => real.CheckAsync(cancelToken);
        }
    }
}
