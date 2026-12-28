using LetsMeet.Database;
using LetsMeet.Services.FileStorage.Models;
using LetsMeet.Services.FileStorage.Services;
using LetsMeet.Services.Members.Models.Photos;
using LetsMeet.Services.Members.Services.Photos;
using LetsMeet.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Tests.Photos;

/// <summary>What happens to files that nobody needs when the file store is away or a server ends.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class FileCleanupTests
{
    [Test]
    public async Task What_a_request_could_not_delete_is_deleted_later()
    {
        using var folder = new TempFolder();
        var store = new StoreThatFails();
        await using var servers = await PhotoCalls.StartAsync(DbType.Sqlite, folder, store.Add);
        var ada = await servers.SignUpAsync();
        var (first, second) = (await ada.AddPhotoAsync(), await ada.AddPhotoAsync());
        store.Fails = true;
        Assert.That(await ada.DeletePhotoAsync(first.Id), Is.EqualTo("204"), "the photo is gone for everybody");
        Assert.That(await ada.DeletePhotoAsync(second.Id), Is.EqualTo("204"));
        Assert.That(await ada.SendAsync("GET", $"/api/photos/{first.Id}/full"), Is.EqualTo("404 PhotoNotFound"));
        Assert.That(folder.FilesOf(ada.Id), Has.Length.EqualTo(4));
        await cleanAsync();
        Assert.That(await pathsAsync(), Is.EquivalentTo(new[] { first, second }.Select(p => $"photos/{ada.Id}/{p.Id}")), "it stays until it works");
        store.Fails = false;
        await Task.WhenAll(cleanAsync(), cleanAsync());
        Assert.That(folder.FilesOf(ada.Id), Is.Empty);
        Assert.That(await pathsAsync(), Is.Empty);

        async Task cleanAsync()
        {
            await using var scope = ada.Server.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IFileCleaner>().DeleteAllAsync(CancellationToken.None);
        }

        async Task<string[]> pathsAsync()
        {
            await using var db = servers.Open();
            return await db.FileCleanups.Select(c => c.Path).ToArrayAsync();
        }
    }

    [Test]
    public async Task What_a_server_left_is_deleted_when_the_next_one_starts()
    {
        using var folder = new TempFolder();
        await using var servers = await PhotoCalls.StartAsync(DbType.Sqlite, folder);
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
    public async Task An_upload_that_the_store_does_not_take_leaves_no_photo()
    {
        using var folder = new TempFolder();
        var store = new StoreThatFails { Fails = true };
        await using var servers = await PhotoCalls.StartAsync(DbType.Sqlite, folder, store.Add);
        var ada = await servers.SignUpAsync();
        Assert.That(await ada.UploadAsync(), Is.EqualTo("500 Unexpected"));
        Assert.That(await ada.PhotosAsync(), Is.Empty);
        store.Fails = false;
        Assert.That((await ada.AddPhotoAsync()).IsMain, Is.True);
    }

    /// <summary>Stands before the real store and lets nothing be stored or deleted while it fails.</summary>
    private sealed class StoreThatFails
    {
        public bool Fails { get; set; }

        public void Add(IServiceCollection services)
        {
            var real = services.Last(s => s.ServiceType == typeof(IFileStore)).ImplementationFactory!;
            services.AddSingleton<IFileStore>(s => new Store(this, (IFileStore)real(s)));
        }

        private T check<T>(T store) => Fails ? throw new IOException("The store is away.") : store;

        private sealed class Store(StoreThatFails owner, IFileStore real) : IFileStore
        {
            public Task<string> SaveAsync(string folder, Stream content, CancellationToken cancelToken) =>
                owner.check(real).SaveAsync(folder, content, cancelToken);

            public Task<string> SaveAsync(string folder, string name, Stream content, CancellationToken cancelToken) =>
                owner.check(real).SaveAsync(folder, name, content, cancelToken);

            public Task<StoredFile?> OpenAsync(string key, CancellationToken cancelToken) => real.OpenAsync(key, cancelToken);

            public Task<bool> DeleteAsync(string key, CancellationToken cancelToken) => owner.check(real).DeleteAsync(key, cancelToken);

            public Task<bool> DeleteFolderAsync(string folder, CancellationToken cancelToken) => owner.check(real).DeleteFolderAsync(folder, cancelToken);

            public Task CheckAsync(CancellationToken cancelToken) => real.CheckAsync(cancelToken);
        }
    }
}
