using System.IO.Compression;

namespace LetsMeet.Common.Services.OwnData;

/// <summary>What one feature adds to the file with which people download their own data. Each feature with data of members has one.</summary>
public interface IOwnDataPart
{
    /// <summary>Adds what the person has entered. Texts that others wrote stay out.</summary>
    /// <param name="zip">The file. It goes to the browser while it is written.</param>
    /// <param name="accountId">The person.</param>
    /// <param name="cancelToken">Stops the work.</param>
    Task WriteAsync(ZipArchive zip, Guid accountId, CancellationToken cancelToken);
}
