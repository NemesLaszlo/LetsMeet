using System.IO.Compression;
using LetsMeet.Common;
using LetsMeet.Common.Services.OwnData;

namespace LetsMeet.Services.Activities.Services;

/// <summary>Hosted and attended activities. Not built yet.</summary>
internal sealed class OwnDataPart : IOwnDataPart
{
    public Task WriteAsync(ZipArchive zip, Guid accountId, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
