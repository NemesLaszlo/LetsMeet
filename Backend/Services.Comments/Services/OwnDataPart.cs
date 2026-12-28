using System.IO.Compression;
using LetsMeet.Common;
using LetsMeet.Common.Services.OwnData;

namespace LetsMeet.Services.Comments.Services;

/// <summary>The comments that the person wrote. Not built yet.</summary>
internal sealed class OwnDataPart : IOwnDataPart
{
    public Task WriteAsync(ZipArchive zip, Guid accountId, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
