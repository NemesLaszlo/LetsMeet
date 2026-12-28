using System.IO.Compression;
using LetsMeet.Common;
using LetsMeet.Common.Services.OwnData;

namespace LetsMeet.Services.Members.Services.OwnData;

/// <summary>Profile, photos and followed members. Not built yet.</summary>
internal sealed class OwnDataPart : IOwnDataPart
{
    public Task WriteAsync(ZipArchive zip, Guid accountId, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
