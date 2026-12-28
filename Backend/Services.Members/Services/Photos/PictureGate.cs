using LetsMeet.Common;
using LetsMeet.Common.Settings;

namespace LetsMeet.Services.Members.Services.Photos;

/// <summary>
/// Lets only a few pictures be open at once on this server. An open one takes a lot of memory and a processor, and everything else has to go
/// on meanwhile.
/// </summary>
internal sealed class PictureGate : IDisposable
{
    private readonly SemaphoreSlim _places = new(PhotoLimits.AtOnce);
    private int _inside;

    public TimeSpan LongestWait { get; init; } = PhotoLimits.MaxWait;

    /// <summary>Does the work as soon as there is a place.</summary>
    /// <exception cref="CommonLibraries.AppException"><see cref="ErrorCode.ServerBusy"/>: too many are waiting, or it took too long.</exception>
    public async Task<T> RunAsync<T>(Func<T> work, CancellationToken cancelToken)
    {
        try
        {
            if (Interlocked.Increment(ref _inside) > PhotoLimits.AtOnce + PhotoLimits.Waiting || !await _places.WaitAsync(LongestWait, cancelToken))
                throw Errors.ServerBusy();
            try
            {
                return await Task.Run(work, cancelToken);
            }
            finally
            {
                _places.Release();
            }
        }
        finally
        {
            Interlocked.Decrement(ref _inside);
        }
    }

    public void Dispose() => _places.Dispose();
}
